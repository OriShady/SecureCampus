using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Listas en PDF de los grupos del profesor:
    // conformidad, asistencia, calificaciones y diagnostico.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolProfesor)]
    public class ListasController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;

        // Nombre en la URL de cada lista.
        private static readonly Dictionary<string, TipoLista> Tipos = new(StringComparer.OrdinalIgnoreCase)
        {
            ["conformidad"] = TipoLista.Conformidad,
            ["asistencia"] = TipoLista.Asistencia,
            ["calificaciones"] = TipoLista.Calificaciones,
            ["diagnostico"] = TipoLista.Diagnostico,
        };

        public ListasController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // GET: api/Listas/curso/5/calificaciones
        // Solo el profesor que imparte la materia puede descargar sus listas.
        [HttpGet("curso/{cursoId}/{tipo}")]
        public async Task<IActionResult> Descargar(int cursoId, string tipo)
        {
            if (!Tipos.TryGetValue(tipo, out var tipoLista))
            {
                return NotFound(new { mensaje = "La lista solicitada no existe." });
            }

            var curso = await _context.Cursos
                .AsNoTracking()
                .Include(c => c.Profesor)
                .FirstOrDefaultAsync(c => c.Id == cursoId);

            if (curso == null)
            {
                return NotFound(new { mensaje = "La materia no existe." });
            }

            if (curso.ProfesorId != UsuarioActualId)
            {
                return Prohibido("Solo puedes descargar las listas de tus propios grupos.");
            }

            var alumnos = await (
                from i in _context.Inscripciones.Vigentes(_context)
                join u in _context.Usuarios on i.EstudianteId equals u.Id
                where i.CursoId == cursoId
                select new
                {
                    u.Id,
                    u.NumeroControl,
                    u.Nombre,
                    u.ApellidoPaterno,
                    u.ApellidoMaterno,
                    Estado = _context.PerfilesEstudiantes
                        .Where(p => p.UsuarioId == u.Id)
                        .Select(p => (EstadoAcademico?)p.EstadoAcademico)
                        .FirstOrDefault()
                })
                .AsNoTracking()
                .ToListAsync();

            if (alumnos.Count == 0)
            {
                return Conflict(new { mensaje = "El grupo no tiene alumnos inscritos." });
            }

            var calificaciones = await _context.Calificaciones
                .AsNoTracking()
                .Where(c => c.CursoId == cursoId)
                .ToListAsync();

            var carrera = await _context.Carreras
                .Where(c => c.Id == curso.CarreraId)
                .Select(c => c.Nombre)
                .FirstOrDefaultAsync();

            // Orden alfabetico por apellidos, respetando acentos.
            var comparador = StringComparer.Create(new CultureInfo("es-MX"), ignoreCase: true);

            var datos = new ListaGrupoDTO
            {
                Materia = curso.Nombre,
                Carrera = carrera ?? string.Empty,
                Profesor = $"{curso.Profesor!.Nombre} {curso.Profesor.ApellidoPaterno} {curso.Profesor.ApellidoMaterno}".Trim(),
                ProfesorNumeroControl = curso.Profesor.NumeroControl,
                CantidadParciales = curso.CantidadParciales,
                FechaEmision = DateTime.Now,
                Alumnos = alumnos
                    .Select(a =>
                    {
                        var parciales = Enumerable.Range(1, curso.CantidadParciales)
                            .Select(n => calificaciones
                                .Where(c => c.EstudianteId == a.Id && c.NumeroParcial == n)
                                .Select(c => (int?)c.Valor)
                                .FirstOrDefault())
                            .ToList();

                        return new AlumnoListaDTO
                        {
                            NumeroControl = a.NumeroControl ?? string.Empty,
                            Nombre = $"{a.ApellidoPaterno} {a.ApellidoMaterno} {a.Nombre}".Replace("  ", " ").Trim(),
                            Baja = a.Estado == EstadoAcademico.Baja,
                            Parciales = parciales,
                            // Mismo criterio que el kardex: promedio redondeado con todos los parciales.
                            Final = parciales.All(p => p.HasValue)
                                ? (int)Math.Round(parciales.Average(p => p!.Value), 0, MidpointRounding.AwayFromZero)
                                : null
                        };
                    })
                    .OrderBy(a => a.Nombre, comparador)
                    .ToList()
            };

            byte[] pdf = new ListasPdfService().Generar(tipoLista, datos);

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Documento,
                "ListaDescargada",
                $"Lista de {tipoLista} del grupo {curso.Id} \"{curso.Nombre}\" ({alumnos.Count} alumnos).");

            return File(pdf, "application/pdf", $"Lista_{tipoLista}_{NombreArchivo(curso.Nombre)}.pdf");
        }

        // Deja solo letras, numeros y guiones para el nombre del archivo.
        private static string NombreArchivo(string texto)
        {
            var limpio = Regex.Replace(texto.Normalize(System.Text.NormalizationForm.FormD), @"\p{Mn}", "");
            limpio = Regex.Replace(limpio, @"[^A-Za-z0-9-]+", "_").Trim('_');
            return limpio.Length > 60 ? limpio[..60] : limpio;
        }
    }
}
