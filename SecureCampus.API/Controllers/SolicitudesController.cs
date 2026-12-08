using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Solicitudes de documentos que requieren autorizacion.
    //
    // Flujo de la constancia de inscripcion:
    //   1. El estudiante (activo) la solicita.
    //   2. El jefe de SU carrera la aprueba o la rechaza con un comentario.
    //   3. Si se aprobo, el estudiante la descarga cuantas veces quiera
    //      mientras siga activo. Cada descarga queda en auditoria.
    //   El administrador solo consulta; no autoriza.
    [Route("api/[controller]")]
    [ApiController]
    public class SolicitudesController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;
        private readonly HistorialAcademicoService _historial;

        public SolicitudesController(
            SecureCampusContext context,
            AuditoriaService auditoria,
            HistorialAcademicoService historial)
        {
            _context = context;
            _auditoria = auditoria;
            _historial = historial;
        }

        // Folio visible para el alumno y en el PDF.
        private static string Folio(int id) => $"SOL-{id:D5}";

        // POST: api/Solicitudes
        // El estudiante crea una solicitud.
        [Authorize(Roles = RolEstudiante)]
        [HttpPost]
        public async Task<ActionResult<SolicitudDTO>> Crear(CrearSolicitudDTO datos)
        {
            int estudianteId = UsuarioActualId;

            var perfil = await _context.PerfilesEstudiantes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == estudianteId);

            if (perfil == null)
            {
                return BadRequest(new { mensaje = "No tienes un perfil academico registrado." });
            }

            if (perfil.EstadoAcademico != EstadoAcademico.Activo)
            {
                return Prohibido("Solo los estudiantes activos pueden solicitar una constancia.");
            }

            // Evita solicitudes duplicadas mientras una sigue en revision.
            bool pendiente = await _context.Solicitudes.AnyAsync(s =>
                s.EstudianteId == estudianteId &&
                s.Tipo == datos.Tipo &&
                s.Estado == EstadoSolicitud.Pendiente);

            if (pendiente)
            {
                return Conflict(new { mensaje = $"Ya tienes una solicitud de {TiposSolicitud.Nombre(datos.Tipo)} pendiente de revision." });
            }

            var solicitud = new Solicitud
            {
                Tipo = datos.Tipo,
                Estado = EstadoSolicitud.Pendiente,
                EstudianteId = estudianteId,
                CarreraId = perfil.CarreraId,
                Motivo = string.IsNullOrWhiteSpace(datos.Motivo) ? null : datos.Motivo.Trim(),
                FechaSolicitud = DateTime.UtcNow
            };

            _context.Solicitudes.Add(solicitud);
            await _context.SaveChangesAsync();

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Solicitud,
                "SolicitudCreada",
                $"Solicitud {Folio(solicitud.Id)} de {TiposSolicitud.Nombre(solicitud.Tipo)}.",
                usuarioAfectadoId: estudianteId);

            return StatusCode(201, (await ConsultarAsync(_context.Solicitudes.Where(s => s.Id == solicitud.Id))).Single());
        }

        // GET: api/Solicitudes/mias
        // Historial de solicitudes del estudiante autenticado.
        [Authorize(Roles = RolEstudiante)]
        [HttpGet("mias")]
        public async Task<ActionResult<List<SolicitudDTO>>> Mias()
        {
            int estudianteId = UsuarioActualId;
            return await ConsultarAsync(_context.Solicitudes.Where(s => s.EstudianteId == estudianteId));
        }

        // GET: api/Solicitudes?estado=0
        // Jefe de carrera: solicitudes de los alumnos de su carrera.
        // Administrador: todas (solo consulta).
        [Authorize(Roles = RolJefeCarrera + "," + RolAdministrador)]
        [HttpGet]
        public async Task<ActionResult<List<SolicitudDTO>>> Listar([FromQuery] EstadoSolicitud? estado)
        {
            var consulta = _context.Solicitudes.AsQueryable();

            if (EsRol(RolUsuario.JefeCarrera))
            {
                int? carreraId = await CarreraDelJefeAsync(_context);

                if (carreraId == null)
                {
                    return SinCarreraAsignada();
                }

                consulta = consulta.Where(s => s.CarreraId == carreraId);
            }

            if (estado.HasValue)
            {
                consulta = consulta.Where(s => s.Estado == estado);
            }

            return await ConsultarAsync(consulta);
        }

        // PUT: api/Solicitudes/5/aprobar
        // Solo el jefe de la carrera del alumno puede aprobar.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpPut("{id}/aprobar")]
        public async Task<IActionResult> Aprobar(
            int id,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RevisionSolicitudDTO? datos)
        {
            var (solicitud, error) = await ObtenerParaRevisionAsync(id);
            if (error != null) return error;

            // No se autoriza una constancia a quien ya no esta activo.
            bool activo = await _context.PerfilesEstudiantes.AnyAsync(p =>
                p.UsuarioId == solicitud!.EstudianteId &&
                p.EstadoAcademico == EstadoAcademico.Activo);

            if (!activo)
            {
                return Conflict(new
                {
                    mensaje = "El alumno ya no esta activo; no se puede autorizar la constancia. Rechaza la solicitud."
                });
            }

            // La constancia con promedio conserva los datos del momento de la aprobacion.
            if (solicitud!.Tipo == TipoSolicitud.ConstanciaEstudiosConPromedio)
            {
                var resumen = await _historial.CalcularAsync(solicitud.EstudianteId);
                solicitud.PromedioGeneral = resumen.PromedioGeneral;
                solicitud.CreditosAcumulados = resumen.CreditosAcumulados;
                solicitud.MateriasAprobadas = resumen.MateriasAprobadas;
                solicitud.CreditosPlan = await _context.Carreras
                    .Where(c => c.Id == solicitud.CarreraId)
                    .Select(c => c.CreditosPlan)
                    .FirstOrDefaultAsync();
            }

            solicitud.Estado = EstadoSolicitud.Aprobada;
            solicitud.RevisadoPorId = UsuarioActualId;
            solicitud.FechaRevision = DateTime.UtcNow;
            solicitud.Comentario = string.IsNullOrWhiteSpace(datos?.Comentario) ? null : datos!.Comentario!.Trim();

            _auditoria.Registrar(
                CategoriaLog.Solicitud,
                "SolicitudAprobada",
                $"Se aprobo la solicitud {Folio(solicitud.Id)}.",
                usuarioAfectadoId: solicitud.EstudianteId);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Solicitud aprobada." });
        }

        // PUT: api/Solicitudes/5/rechazar
        // Rechazar exige un comentario para que el alumno sepa el motivo.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpPut("{id}/rechazar")]
        public async Task<IActionResult> Rechazar(int id, RevisionSolicitudDTO datos)
        {
            var comentario = datos.Comentario?.Trim();

            if (string.IsNullOrEmpty(comentario) || comentario.Length < 5)
            {
                return BadRequest(new { mensaje = "Escribe el motivo del rechazo (minimo 5 caracteres)." });
            }

            var (solicitud, error) = await ObtenerParaRevisionAsync(id);
            if (error != null) return error;

            solicitud!.Estado = EstadoSolicitud.Rechazada;
            solicitud.RevisadoPorId = UsuarioActualId;
            solicitud.FechaRevision = DateTime.UtcNow;
            solicitud.Comentario = comentario;

            _auditoria.Registrar(
                CategoriaLog.Solicitud,
                "SolicitudRechazada",
                $"Se rechazo la solicitud {Folio(solicitud.Id)}: {comentario}",
                usuarioAfectadoId: solicitud.EstudianteId);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Solicitud rechazada." });
        }

        // GET: api/Solicitudes/5/constancia
        // Descarga la constancia de una solicitud aprobada (sin limite de descargas).
        [Authorize(Roles = RolEstudiante)]
        [HttpGet("{id}/constancia")]
        public async Task<IActionResult> DescargarConstancia(int id)
        {
            var solicitud = await _context.Solicitudes
                .AsNoTracking()
                .Include(s => s.RevisadoPor)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (solicitud == null)
            {
                return NotFound(new { mensaje = "La solicitud no existe." });
            }

            if (!EsUsuarioActual(solicitud.EstudianteId))
            {
                return Prohibido("Solo puedes descargar tus propias constancias.");
            }

            if (solicitud.Estado != EstadoSolicitud.Aprobada)
            {
                return Prohibido("La constancia solo se descarga cuando tu jefe de carrera aprueba la solicitud.");
            }

            var perfil = await _context.PerfilesEstudiantes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == solicitud.EstudianteId);

            // Una constancia no puede emitirse si el alumno ya no esta inscrito.
            if (perfil == null || perfil.EstadoAcademico != EstadoAcademico.Activo)
            {
                return Prohibido("Solo los estudiantes activos pueden descargar constancias.");
            }

            var estudiante = await _context.Usuarios
                .AsNoTracking()
                .FirstAsync(u => u.Id == solicitud.EstudianteId);

            var carrera = await _context.Carreras
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == perfil.CarreraId);

            var jefe = solicitud.RevisadoPor;

            var datos = new ConstanciaDTO
            {
                Tipo = solicitud.Tipo,
                PromedioGeneral = solicitud.PromedioGeneral,
                CreditosAcumulados = solicitud.CreditosAcumulados ?? 0,
                CreditosPlan = solicitud.CreditosPlan,
                MateriasAprobadas = solicitud.MateriasAprobadas ?? 0,
                NombreEstudiante =
                    $"{estudiante.Nombre} {estudiante.ApellidoPaterno} {estudiante.ApellidoMaterno}".Trim(),
                NumeroControl = estudiante.NumeroControl ?? perfil.NumeroControl,
                Carrera = carrera?.Nombre ?? string.Empty,
                Semestre = perfil.SemestreActual,
                FechaExpedicion = (solicitud.FechaRevision ?? DateTime.UtcNow).ToLocalTime(),
                Folio = Folio(solicitud.Id),
                AutorizadoPor = jefe == null
                    ? "Jefatura de carrera"
                    : $"{jefe.Nombre} {jefe.ApellidoPaterno} ({jefe.NumeroControl})".Trim()
            };

            byte[] pdf = new ConstanciaPdfService().GenerarConstancia(datos);

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Documento,
                "ConstanciaDescargada",
                $"El estudiante descargo la {TiposSolicitud.Nombre(solicitud.Tipo)} {Folio(solicitud.Id)}.",
                usuarioAfectadoId: solicitud.EstudianteId);

            return File(pdf, "application/pdf", $"Constancia_{datos.NumeroControl}_{Folio(solicitud.Id)}.pdf");
        }

        // Valida que la solicitud exista, siga pendiente y sea de la carrera del jefe.
        private async Task<(Solicitud? Solicitud, IActionResult? Error)> ObtenerParaRevisionAsync(int id)
        {
            var solicitud = await _context.Solicitudes.FindAsync(id);

            if (solicitud == null)
            {
                return (null, NotFound(new { mensaje = "La solicitud no existe." }));
            }

            int? carreraId = await CarreraDelJefeAsync(_context);

            if (carreraId == null || solicitud.CarreraId != carreraId)
            {
                return (null, Prohibido("Solo puedes revisar solicitudes de alumnos de tu carrera."));
            }

            if (solicitud.Estado != EstadoSolicitud.Pendiente)
            {
                return (null, Conflict(new { mensaje = "La solicitud ya fue revisada." }));
            }

            return (solicitud, null);
        }

        // Proyecta las solicitudes con los datos del alumno, la carrera y el revisor.
        // Primero las pendientes y despues las mas recientes.
        private async Task<List<SolicitudDTO>> ConsultarAsync(IQueryable<Solicitud> consulta)
        {
            var resultado = await consulta
                .AsNoTracking()
                .OrderBy(s => s.Estado == EstadoSolicitud.Pendiente ? 0 : 1)
                .ThenByDescending(s => s.FechaSolicitud)
                .Select(s => new SolicitudDTO
                {
                    Id = s.Id,
                    Tipo = s.Tipo,
                    Estado = s.Estado,
                    FechaSolicitud = s.FechaSolicitud,
                    Motivo = s.Motivo,
                    EstudianteId = s.EstudianteId,
                    EstudianteNumeroControl = s.Estudiante!.NumeroControl,
                    EstudianteNombre = s.Estudiante.Nombre + " " + s.Estudiante.ApellidoPaterno + " " + s.Estudiante.ApellidoMaterno,
                    CarreraId = s.CarreraId,
                    Carrera = _context.Carreras
                        .Where(c => c.Id == s.CarreraId)
                        .Select(c => c.Nombre)
                        .FirstOrDefault() ?? string.Empty,
                    RevisadoPorNombre = s.RevisadoPor == null
                        ? null
                        : s.RevisadoPor.Nombre + " " + s.RevisadoPor.ApellidoPaterno,
                    RevisadoPorNumeroControl = s.RevisadoPor == null ? null : s.RevisadoPor.NumeroControl,
                    FechaRevision = s.FechaRevision,
                    Comentario = s.Comentario
                })
                .ToListAsync();

            foreach (var solicitud in resultado)
            {
                solicitud.Folio = Folio(solicitud.Id);
                solicitud.EstudianteNombre = solicitud.EstudianteNombre.Trim();

                // Se marcan como UTC para que el navegador las muestre en hora local.
                solicitud.FechaSolicitud = DateTime.SpecifyKind(solicitud.FechaSolicitud, DateTimeKind.Utc);
                if (solicitud.FechaRevision.HasValue)
                {
                    solicitud.FechaRevision = DateTime.SpecifyKind(solicitud.FechaRevision.Value, DateTimeKind.Utc);
                }
            }

            return resultado;
        }
    }
}
