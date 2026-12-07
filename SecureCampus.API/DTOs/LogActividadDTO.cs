
using SecureCampus.API.Models;

namespace SecureCampus.API.DTOs
{
    // Datos que se mostraran en el historial de actividades.
    public class LogActividadDTO
    {
        // Identificador del registro.
        public int Id { get; set; }

        // Fecha y hora de la actividad (UTC).
        public DateTime Fecha { get; set; }

        // Categoria del evento.
        public string Categoria { get; set; } = string.Empty;

        // Accion realizada.
        public string Accion { get; set; } = string.Empty;

        // Descripcion de la actividad.
        public string Descripcion { get; set; } = string.Empty;

        // Usuario responsable de la accion.
        public int? UsuarioId { get; set; }

        // Nombre y rol del responsable.
        public string? UsuarioNombre { get; set; }
        public string? UsuarioNumeroControl { get; set; }
        public RolUsuario? UsuarioRol { get; set; }

        // Usuario afectado por la accion.
        public int? UsuarioAfectadoId { get; set; }

        // Nombre del usuario afectado.
        public string? UsuarioAfectadoNombre { get; set; }
        public string? UsuarioAfectadoNumeroControl { get; set; }

        // IP desde la que se realizo la accion.
        public string? DireccionIp { get; set; }
    }

    // Pagina de resultados del historial.
    public class PaginaLogsDTO
    {
        public int Total { get; set; }
        public int Pagina { get; set; }
        public int Tamano { get; set; }
        public List<LogActividadDTO> Registros { get; set; } = new();
    }
}
