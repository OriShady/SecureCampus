
namespace SecureCampus.API.Models
{
    // Contiene la informacion necesaria para generar
    // la constancia de estudios del estudiante.
    public class ConstanciaDTO
    {
        public TipoSolicitud Tipo { get; set; }

        public string NombreEstudiante { get; set; } = string.Empty;

        public string NumeroControl { get; set; } = string.Empty;

        public string Carrera { get; set; } = string.Empty;

        public int Semestre { get; set; }

        public DateTime FechaExpedicion { get; set; }

        // Datos de la autorizacion del jefe de carrera.
        public string Folio { get; set; } = string.Empty;
        public string AutorizadoPor { get; set; } = string.Empty;

        // Solo en la constancia de estudios con promedio.
        public decimal? PromedioGeneral { get; set; }
        public int CreditosAcumulados { get; set; }
        public int? CreditosPlan { get; set; }
        public int MateriasAprobadas { get; set; }
    }
}
