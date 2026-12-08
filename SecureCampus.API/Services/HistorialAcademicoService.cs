using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    // Resumen academico de un estudiante.
    public record ResumenAcademico(
        List<MateriaHistorialDTO> Historial,
        decimal? PromedioGeneral,
        int CreditosAcumulados,
        int MateriasAprobadas,
        DateTime? UltimaActualizacion);

    // Calcula el historial, el promedio general y los creditos de un estudiante.
    // Lo usan el perfil academico y la constancia de estudios con promedio,
    // con la misma regla del kardex: la final es el promedio redondeado de los
    // parciales y solo existe cuando estan capturados todos.
    public class HistorialAcademicoService
    {
        private static readonly StringComparer OrdenAlfabetico =
            StringComparer.Create(new CultureInfo("es-MX"), true);

        private readonly SecureCampusContext _context;

        public HistorialAcademicoService(SecureCampusContext context)
        {
            _context = context;
        }

        public async Task<ResumenAcademico> CalcularAsync(int estudianteId)
        {
            var materias = await _context.Inscripciones
                .AsNoTracking()
                .Where(i => i.EstudianteId == estudianteId)
                .Select(i => new
                {
                    i.Semestre,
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
                .Where(c => c.EstudianteId == estudianteId)
                .Select(c => new { c.CursoId, c.NumeroParcial, c.Valor, c.FechaActualizacion })
                .ToListAsync();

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
                        Semestre = m.Semestre,
                        Estado = estado
                    };
                })
                // Primero el semestre en curso y despues los anteriores.
                .OrderByDescending(m => m.Semestre)
                .ThenBy(m => m.Materia, OrdenAlfabetico)
                .ToList();

            var finales = historial
                .Where(m => m.CalificacionFinal.HasValue)
                .Select(m => m.CalificacionFinal!.Value)
                .ToList();

            var aprobadas = historial.Where(m => m.Estado == EstadoMateria.Aprobada).ToList();

            // Ultima captura o correccion de sus calificaciones.
            DateTime? ultima = calificaciones.Max(c => c.FechaActualizacion);

            return new ResumenAcademico(
                historial,
                finales.Count > 0
                    ? Math.Round(finales.Average(n => (decimal)n), 2, MidpointRounding.AwayFromZero)
                    : null,
                aprobadas.Sum(m => m.Creditos ?? 0),
                aprobadas.Count,
                ultima.HasValue ? DateTime.SpecifyKind(ultima.Value, DateTimeKind.Utc) : null);
        }
    }
}
