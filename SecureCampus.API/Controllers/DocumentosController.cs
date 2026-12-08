
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;
using SecureCampus.API.Services;
using System.Security.Claims;

namespace SecureCampus.API.Controllers
{
    // Documentos del estudiante: kardex y documentos registrados anteriormente.
    // El estudiante ya no puede cargar documentos; solo consulta y descarga
    // los que existen. La constancia de inscripcion va por SolicitudesController.
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentosController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly AuditoriaService _auditoria;

        public DocumentosController(
            SecureCampusContext context,
            IWebHostEnvironment environment,
            AuditoriaService auditoria)
        {
            _context = context;
            _environment = environment;
            _auditoria = auditoria;
        }

        // Obtiene todos los documentos registrados.
        [Authorize(Roles = RolAdministrador)]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DocumentoResumenDTO>>> GetDocumentos()
        {
            return await _context.Documentos
                .OrderByDescending(d => d.FechaCarga)
                .Select(d => new DocumentoResumenDTO
                {
                    Id = d.Id,
                    NombreArchivo = d.NombreArchivo,
                    FechaCarga = d.FechaCarga,
                    EstudianteId = d.EstudianteId
                })
                .ToListAsync();
        }

        // Obtiene los documentos de un estudiante.
        [Authorize(Roles = RolEstudiante + "," + RolAdministrador)]
        [HttpGet("estudiante/{estudianteId}")]
        public async Task<ActionResult<IEnumerable<DocumentoResumenDTO>>> GetDocumentosPorEstudiante(
            int estudianteId)
        {
            if (EsRol(RolUsuario.Estudiante) && !EsUsuarioActual(estudianteId))
            {
                return Prohibido("Solo puedes consultar tus propios documentos.");
            }

            return await _context.Documentos
                .Where(d => d.EstudianteId == estudianteId)
                .OrderByDescending(d => d.FechaCarga)
                .Select(d => new DocumentoResumenDTO
                {
                    Id = d.Id,
                    NombreArchivo = d.NombreArchivo,
                    FechaCarga = d.FechaCarga,
                    EstudianteId = d.EstudianteId
                })
                .ToListAsync();
        }

        // Descarga un documento previamente almacenado.
        [Authorize(Roles = RolEstudiante + "," + RolAdministrador)]
        [HttpGet("estudiante/{estudianteId}/{documentoId}/descargar")]
        public async Task<IActionResult> DescargarDocumento(
            int estudianteId,
            int documentoId)
        {
            if (EsRol(RolUsuario.Estudiante) && !EsUsuarioActual(estudianteId))
            {
                return Prohibido("Solo puedes descargar tus propios documentos.");
            }

            var documento = await _context.Documentos
                .SingleOrDefaultAsync(d =>
                    d.Id == documentoId &&
                    d.EstudianteId == estudianteId);

            if (documento == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontro el documento solicitado."
                });
            }

            var directorioRaiz = Path.GetFullPath(
                Path.Combine(
                    _environment.ContentRootPath,
                    "App_Data",
                    "documentos",
                    estudianteId.ToString()
                )
            );

            var rutaCompleta = Path.GetFullPath(
                Path.Combine(
                    _environment.ContentRootPath,
                    documento.RutaFisica
                )
            );

            // Comprueba que el archivo exista dentro de su carpeta.
            if (!rutaCompleta.StartsWith(
                    directorioRaiz + Path.DirectorySeparatorChar,
                    StringComparison.Ordinal) ||
                !System.IO.File.Exists(rutaCompleta))
            {
                return NotFound(new
                {
                    mensaje = "El archivo no esta disponible."
                });
            }

            var contentTypeProvider =
                new FileExtensionContentTypeProvider();

            if (!contentTypeProvider.TryGetContentType(
                    documento.NombreArchivo,
                    out var contentType))
            {
                contentType = "application/octet-stream";
            }

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Documento,
                "DocumentoDescargado",
                $"Se descargo el documento {documento.Id} \"{documento.NombreArchivo}\".",
                usuarioAfectadoId: estudianteId);

            var stream = System.IO.File.OpenRead(rutaCompleta);

            return File(
                stream,
                contentType,
                documento.NombreArchivo
            );
        }

        // Permite descargar el kardex del estudiante autenticado.
        [Authorize(Roles = nameof(RolUsuario.Estudiante))]
        [HttpGet("estudiante/{estudianteId}/kardex")]
        public async Task<IActionResult> DescargarKardex(int estudianteId)
        {
            // Obtiene el ID del usuario desde su token JWT.
            var idToken = User.FindFirstValue(
                ClaimTypes.NameIdentifier
            );

            if (!int.TryParse(idToken, out int usuarioId))
            {
                return Unauthorized(new
                {
                    mensaje = "No se pudo identificar al usuario."
                });
            }

            // Impide descargar el kardex de otro estudiante.
            if (usuarioId != estudianteId)
            {
                return Forbid();
            }

            // Comprueba que exista el perfil academico.
            var perfil = await _context.PerfilesEstudiantes
                .FirstOrDefaultAsync(p =>
                    p.UsuarioId == estudianteId);

            if (perfil == null)
            {
                return NotFound(new
                {
                    mensaje = "El estudiante no tiene un perfil academico."
                });
            }

            
            // Consulta los datos reales del estudiante.
            var estudiante = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Id == estudianteId);

            if (estudiante == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontro al estudiante."
                });
            }

            
            // Consulta la carrera registrada en el perfil academico.
            var carrera = await _context.Carreras
                .FirstOrDefaultAsync(c => c.Id == perfil.CarreraId);

            if (carrera == null)
            {
                return NotFound(new
                {
                    mensaje = "No se encontro la carrera del estudiante."
                });
            }


            // Prepara los datos para generar el kardex.
            var datos = new KardexDTO
            {
                NombreEstudiante =
                    $"{estudiante.Nombre} {estudiante.ApellidoPaterno} {estudiante.ApellidoMaterno}".Trim(),

                Correo = estudiante.Correo,

                // Estos datos se completaran en el siguiente paso.
                
                NumeroControl = perfil.NumeroControl,
                Carrera = carrera.Nombre,
                Semestre = perfil.SemestreActual

            };
            
            // Consulta las materias en las que esta inscrito el estudiante.
            var inscripciones = await _context.Inscripciones
                .Include(i => i.Curso)
                .Where(i => i.EstudianteId == estudianteId)
                .OrderBy(i => i.Semestre)
                .ThenBy(i => i.Curso!.Nombre)
                .ToListAsync();

            
            // Consulta las calificaciones parciales del estudiante.
            var calificaciones = await _context.Calificaciones
                .Where(c => c.EstudianteId == estudianteId)
                .ToListAsync();


            
            // Relaciona cada materia con sus calificaciones parciales.
            datos.Materias = inscripciones
                .Where(i => i.Curso != null)
                .Select(i =>
                {
                    var curso = i.Curso!;

                    // Obtiene las calificaciones de esta materia.
                    var parciales = calificaciones
                        .Where(c => c.CursoId == curso.Id)
                        .ToList();

                    // Organiza las calificaciones por numero de parcial.
                    var valores = Enumerable
                        .Range(1, curso.CantidadParciales)
                        .Select(numero => parciales
                            .Where(c => c.NumeroParcial == numero)
                            .Select(c => (int?)c.Valor)
                            .FirstOrDefault())
                        .ToList();

                    // Calcula la final solo si estan todos los parciales.
                    int? calificacionFinal = null;

                    if (valores.All(v => v.HasValue))
                    {
                        calificacionFinal = (int)Math.Round(
                            valores.Average(v => v!.Value),
                            0,
                            MidpointRounding.AwayFromZero
                        );
                    }

                    return new MateriaKardexDTO
                    {
                        NombreMateria = curso.Nombre,
                        Parciales = valores,
                        CalificacionFinal = calificacionFinal
                    };
                })
                .ToList();

            
            // Obtiene las calificaciones finales de materias completas.
            var finales = datos.Materias
                .Where(m => m.CalificacionFinal.HasValue)
                .Select(m => m.CalificacionFinal!.Value)
                .ToList();

            // Calcula el promedio general si existen materias completas.
            datos.PromedioGeneral = finales.Count > 0
                ? Math.Round(
                    finales.Average(n => (decimal)n),
                    2,
                    MidpointRounding.AwayFromZero
                )
                : null;


            // Genera el kardex utilizando QuestPDF.
            var servicio =
                new SecureCampus.API.Services.KardexPdfService();

            byte[] pdf = servicio.GenerarKardex(datos);

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Documento,
                "KardexDescargado",
                "El estudiante descargo su kardex.",
                usuarioAfectadoId: estudianteId);

            // Devuelve el PDF como archivo descargable.
            return File(
                pdf,
                "application/pdf",
                $"Kardex_{estudianteId}.pdf"
            );
        }

        
        // La constancia de inscripcion ya no se descarga aqui: requiere una
        // solicitud aprobada por el jefe de carrera (ver SolicitudesController).
    }

    // Datos basicos que se muestran al consultar documentos.
    public class DocumentoResumenDTO
    {
        public int Id { get; set; }
        public string NombreArchivo { get; set; } = string.Empty;
        public DateTime FechaCarga { get; set; }
        public int EstudianteId { get; set; }
    }
}
