using System.ComponentModel.DataAnnotations;

namespace SecureCampus.API.Models
{
    public enum EstadoRecuperacion
    {
        Pendiente = 0,
        Atendida = 1,
        Descartada = 2
    }

    // Solicitud de recuperacion de acceso hecha desde el login.
    // El administrador la atiende generando una contraseña temporal.
    public class RecuperacionAcceso
    {
        [Key]
        public int Id { get; set; }

        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }

        public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;

        public EstadoRecuperacion Estado { get; set; } = EstadoRecuperacion.Pendiente;

        public int? AtendidaPorId { get; set; }
        public Usuario? AtendidaPor { get; set; }

        public DateTime? FechaAtencion { get; set; }

        [StringLength(300)]
        public string? Comentario { get; set; }
    }
}
