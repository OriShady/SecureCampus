using System.ComponentModel.DataAnnotations;

namespace SecureCampus.API.Models
{
    // Tipos de documentos que requieren solicitud y autorizacion.
    // El kardex no esta aqui porque se descarga sin autorizacion.
    public enum TipoSolicitud
    {
        ConstanciaInscripcion = 0,
        ConstanciaEstudiosConPromedio = 1
    }

    public static class TiposSolicitud
    {
        public static string Nombre(TipoSolicitud tipo) => tipo switch
        {
            TipoSolicitud.ConstanciaEstudiosConPromedio => "constancia de estudios con promedio",
            _ => "constancia de inscripcion"
        };
    }

    // Ciclo de vida de una solicitud.
    public enum EstadoSolicitud
    {
        Pendiente = 0,
        Aprobada = 1,
        Rechazada = 2
    }

    // Solicitud de un estudiante que autoriza el jefe de su carrera.
    public class Solicitud
    {
        [Key]
        public int Id { get; set; }

        public TipoSolicitud Tipo { get; set; } = TipoSolicitud.ConstanciaInscripcion;

        public EstadoSolicitud Estado { get; set; } = EstadoSolicitud.Pendiente;

        // Estudiante que solicita.
        public int EstudianteId { get; set; }
        public Usuario? Estudiante { get; set; }

        // Carrera del estudiante al momento de solicitar.
        // Determina que jefe de carrera puede autorizarla.
        public int CarreraId { get; set; }

        // Datos academicos al momento de aprobar (solo la constancia con promedio).
        // Se guardan para que el documento con folio no cambie en cada descarga.
        public decimal? PromedioGeneral { get; set; }
        public int? CreditosAcumulados { get; set; }
        public int? CreditosPlan { get; set; }
        public int? MateriasAprobadas { get; set; }

        // Para que necesita el documento (opcional).
        [StringLength(300, ErrorMessage = "El motivo no puede exceder los 300 caracteres.")]
        public string? Motivo { get; set; }

        public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;

        // Jefe de carrera que aprobo o rechazo.
        public int? RevisadoPorId { get; set; }
        public Usuario? RevisadoPor { get; set; }

        public DateTime? FechaRevision { get; set; }

        // Comentario del jefe (obligatorio al rechazar).
        [StringLength(300, ErrorMessage = "El comentario no puede exceder los 300 caracteres.")]
        public string? Comentario { get; set; }
    }
}
