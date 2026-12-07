using System.ComponentModel.DataAnnotations;
using SecureCampus.API.Models;

namespace SecureCampus.API.DTOs
{
    // Datos que envia el estudiante al crear una solicitud.
    public class CrearSolicitudDTO
    {
        [EnumDataType(typeof(TipoSolicitud), ErrorMessage = "El tipo de solicitud no es valido.")]
        public TipoSolicitud Tipo { get; set; } = TipoSolicitud.ConstanciaInscripcion;

        [StringLength(300, ErrorMessage = "El motivo no puede exceder los 300 caracteres.")]
        public string? Motivo { get; set; }
    }

    // Datos que envia el jefe de carrera al revisar una solicitud.
    public class RevisionSolicitudDTO
    {
        [StringLength(300, ErrorMessage = "El comentario no puede exceder los 300 caracteres.")]
        public string? Comentario { get; set; }
    }

    // Informacion que se muestra de cada solicitud.
    public class SolicitudDTO
    {
        public int Id { get; set; }
        public string Folio { get; set; } = string.Empty;
        public TipoSolicitud Tipo { get; set; }
        public EstadoSolicitud Estado { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public string? Motivo { get; set; }

        public int EstudianteId { get; set; }
        public string? EstudianteNumeroControl { get; set; }
        public string EstudianteNombre { get; set; } = string.Empty;

        public int CarreraId { get; set; }
        public string Carrera { get; set; } = string.Empty;

        public string? RevisadoPorNombre { get; set; }
        public string? RevisadoPorNumeroControl { get; set; }
        public DateTime? FechaRevision { get; set; }
        public string? Comentario { get; set; }
    }
}
