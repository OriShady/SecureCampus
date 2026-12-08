using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    /// Define la ruta de acceso al controlador
    [Route("api/[controller]")]
    
    [ApiController]
    public class PerfilesEstudiantesController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Inicializa el contexto
        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        // Genera numeros de control y correos institucionales.
        private readonly IdentificadorService _identificadores;

        public PerfilesEstudiantesController(
            SecureCampusContext context,
            AuditoriaService auditoria,
            IdentificadorService identificadores)
        {
            _context = context;
            _auditoria = auditoria;
            _identificadores = identificadores;
        }

        /// Configura la peticion GET
        [Authorize(Roles = RolAdministrador)]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PerfilEstudiante>>> GetPerfilesEstudiantes()
        {
            // Retorna el registro de la base de datos
            return await _context.PerfilesEstudiantes.ToListAsync();
        }

        // Devuelve el perfil academico del estudiante autenticado.
        [Authorize(Roles = RolEstudiante)]
        [HttpGet("mio")]
        public async Task<ActionResult<PerfilEstudiante>> GetMiPerfil()
        {
            int usuarioId = UsuarioActualId;

            var perfil = await _context.PerfilesEstudiantes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
            {
                return NotFound(new
                {
                    mensaje = "No tienes un perfil academico registrado."
                });
            }

            return perfil;
        }

        // GET: api/PerfilesEstudiantes/mio/academico
        // Perfil del estudiante autenticado: carrera, semestre, promedio general,
        // creditos, materias aprobadas e historial con calificacion final y profesor.
        [Authorize(Roles = RolEstudiante)]
        [HttpGet("mio/academico")]
        public async Task<ActionResult<PerfilAcademicoDTO>> GetMiPerfilAcademico()
        {
            int usuarioId = UsuarioActualId;

            var datos = await _context.PerfilesEstudiantes
                .AsNoTracking()
                .Where(p => p.UsuarioId == usuarioId)
                .Select(p => new
                {
                    p.SemestreActual,
                    p.EstadoAcademico,
                    Usuario = _context.Usuarios.First(u => u.Id == p.UsuarioId),
                    Carrera = _context.Carreras.FirstOrDefault(c => c.Id == p.CarreraId)
                })
                .FirstOrDefaultAsync();

            if (datos == null)
            {
                return NotFound(new { mensaje = "No tienes un perfil academico registrado." });
            }

            var materias = await _context.Inscripciones
                .AsNoTracking()
                .Where(i => i.EstudianteId == usuarioId)
                .Select(i => new
                {
                    i.Curso!.Id,
                    i.Curso.Clave,
                    i.Curso.Nombre,
                    i.Curso.Creditos,
                    i.Curso.CantidadParciales,
                    Profesor = i.Curso.Profesor!.Nombre + " " + i.Curso.Profesor.ApellidoPaterno + " " + i.Curso.Profesor.ApellidoMaterno
                })
                .ToListAsync();

            var calificaciones = await _context.Calificaciones
                .AsNoTracking()
                .Where(c => c.EstudianteId == usuarioId)
                .Select(c => new { c.CursoId, c.NumeroParcial, c.Valor })
                .ToListAsync();

            // Misma regla que el kardex: la final es el promedio redondeado
            // y solo existe cuando estan capturados todos los parciales.
            var historial = materias
                .Select(m =>
                {
                    var parciales = Enumerable.Range(1, m.CantidadParciales)
                        .Select(n => calificaciones
                            .Where(c => c.CursoId == m.Id && c.NumeroParcial == n)
                            .Select(c => (int?)c.Valor)
                            .FirstOrDefault())
                        .ToList();

                    int? final = parciales.All(v => v.HasValue)
                        ? (int)Math.Round(parciales.Average(v => v!.Value), 0, MidpointRounding.AwayFromZero)
                        : null;

                    var estado = final == null
                        ? EstadoMateria.EnCurso
                        : final >= ListasPdfService.CalificacionMinimaAprobatoria
                            ? EstadoMateria.Aprobada
                            : EstadoMateria.NoAprobada;

                    return new MateriaHistorialDTO
                    {
                        CursoId = m.Id,
                        Clave = m.Clave,
                        Materia = m.Nombre,
                        Profesor = m.Profesor.Trim(),
                        Creditos = m.Creditos,
                        CalificacionFinal = final,
                        Estado = estado
                    };
                })
                .OrderBy(m => m.Materia, StringComparer.Create(new System.Globalization.CultureInfo("es-MX"), true))
                .ToList();

            var finales = historial.Where(m => m.CalificacionFinal.HasValue).Select(m => m.CalificacionFinal!.Value).ToList();
            var aprobadas = historial.Where(m => m.Estado == EstadoMateria.Aprobada).ToList();
            var usuario = datos.Usuario;

            return new PerfilAcademicoDTO
            {
                Nombre = $"{usuario.Nombre} {usuario.ApellidoPaterno} {usuario.ApellidoMaterno}".Trim(),
                NumeroControl = usuario.NumeroControl,
                Correo = usuario.Correo,
                Carrera = datos.Carrera?.Nombre ?? string.Empty,
                Semestre = datos.SemestreActual,
                EstadoAcademico = datos.EstadoAcademico,
                PromedioGeneral = finales.Count > 0
                    ? Math.Round(finales.Average(n => (decimal)n), 2, MidpointRounding.AwayFromZero)
                    : null,
                CreditosAcumulados = aprobadas.Sum(m => m.Creditos ?? 0),
                CreditosPlan = datos.Carrera?.CreditosPlan,
                MateriasAprobadas = aprobadas.Count,
                Historial = historial
            };
        }

        /// Configura la peticion POST
        [Authorize(Roles = RolAdministrador)]
        [HttpPost]
        public async Task<ActionResult<PerfilEstudiante>> PostPerfilEstudiante(PerfilEstudiante perfilEstudiante)
        {
            // El identificador lo asigna la base de datos.
            perfilEstudiante.Id = 0;

            var usuario = await _context.Usuarios.FindAsync(perfilEstudiante.UsuarioId);

            if (usuario == null || usuario.Rol != RolUsuario.Estudiante)
            {
                return BadRequest(new { mensaje = "La cuenta seleccionada no tiene el rol de estudiante." });
            }

            if (await _context.PerfilesEstudiantes.AnyAsync(p => p.UsuarioId == usuario.Id))
            {
                return BadRequest(new { mensaje = "El estudiante ya tiene un perfil academico." });
            }

            var claveCarrera = await _context.Carreras
                .Where(c => c.Id == perfilEstudiante.CarreraId)
                .Select(c => c.Clave)
                .FirstOrDefaultAsync();

            if (claveCarrera == null)
            {
                return BadRequest(new { mensaje = "La carrera seleccionada no existe." });
            }

            // Si la cuenta aun no tiene numero de control, se genera con su carrera.
            if (string.IsNullOrEmpty(usuario.NumeroControl))
            {
                try
                {
                    usuario.NumeroControl = await _identificadores.GenerarAsync(
                        RolUsuario.Estudiante, claveCarrera);
                }
                catch (IdentificadorException ex)
                {
                    return Conflict(new { mensaje = ex.Message });
                }

                usuario.Correo = IdentificadorService.CorreoPara(usuario.NumeroControl);
            }

            // El perfil usa el mismo identificador que la cuenta.
            perfilEstudiante.NumeroControl = usuario.NumeroControl;

            // Agrega la entidad al contexto
            _context.PerfilesEstudiantes.Add(perfilEstudiante);

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "PerfilEstudianteCreado",
                $"Se creo el perfil academico con numero de control {perfilEstudiante.NumeroControl}.",
                usuarioAfectadoId: perfilEstudiante.UsuarioId);

            // Aplica la transaccion en la base de datos
            await _context.SaveChangesAsync();

            // Retorna el estado de creacion
            return CreatedAtAction(nameof(GetPerfilesEstudiantes), new { id = perfilEstudiante.Id }, perfilEstudiante);
        }

        
        // El estado academico lo cambia el jefe de carrera (ver AlumnosController).
    }
}