using System.ComponentModel.DataAnnotations;
using SecureCampus.API.Models;

namespace SecureCampus.API.DTOs
{
    public enum EstadoMateria
    {
        EnCurso = 0,
        Aprobada = 1,
        NoAprobada = 2
    }

    // Perfil academico del estudiante: datos generales, indicadores e historial.
    public class PerfilAcademicoDTO
    {
        public string Nombre { get; set; } = string.Empty;
        public string? NumeroControl { get; set; }
        public string Correo { get; set; } = string.Empty;
        public string Carrera { get; set; } = string.Empty;
        public int Semestre { get; set; }
        public EstadoAcademico EstadoAcademico { get; set; }

        // Promedio de las materias con todos sus parciales (igual que el kardex).
        public decimal? PromedioGeneral { get; set; }

        // Creditos de las materias aprobadas.
        public int CreditosAcumulados { get; set; }

        // Total de creditos del plan de la carrera (null si no se ha registrado).
        public int? CreditosPlan { get; set; }

        public int MateriasAprobadas { get; set; }

        // Ultima captura o correccion de sus calificaciones (null si no tiene).
        public DateTime? UltimaActualizacion { get; set; }

        public List<MateriaHistorialDTO> Historial { get; set; } = new();
    }

    public class MateriaHistorialDTO
    {
        public int CursoId { get; set; }
        public string? Clave { get; set; }
        public string Materia { get; set; } = string.Empty;
        public string Profesor { get; set; } = string.Empty;
        public int? Creditos { get; set; }

        // Solo cuando estan capturados todos los parciales.
        public int? CalificacionFinal { get; set; }

        // Semestre en que la curso (el actual si esta en curso).
        public int Semestre { get; set; }

        public EstadoMateria Estado { get; set; }
    }

    // Total de creditos del plan de estudios de una carrera.
    public class CreditosPlanDTO
    {
        [Range(1, 999, ErrorMessage = "Los creditos del plan deben estar entre 1 y 999.")]
        public int CreditosPlan { get; set; }
    }
}
