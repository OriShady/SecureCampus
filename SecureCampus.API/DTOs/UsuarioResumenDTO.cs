using SecureCampus.API.Models;

namespace SecureCampus.API.DTOs
{
    public class UsuarioResumenDTO
    {
        public int Id { get; set; }
        public string? NumeroControl { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string ApellidoPaterno { get; set; } = string.Empty;
        public string ApellidoMaterno { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public RolUsuario Rol { get; set; }
        public bool Activo { get; set; }
        public bool Bloqueado { get; set; }
        public DateTime? BloqueadoHasta { get; set; }
        public int IntentosFallidos { get; set; }
        public bool DebeCambiarPassword { get; set; }
    }
}
