using System.ComponentModel.DataAnnotations;
using SecureCampus.API.Models;

namespace SecureCampus.API.DTOs
{
    // Peticion publica de recuperacion de acceso (desde el login).
    public class RecuperarAccesoDTO
    {
        [Required(ErrorMessage = "Escribe tu numero de control o tu correo.")]
        [StringLength(100, ErrorMessage = "El dato no puede exceder los 100 caracteres.")]
        public string Identificador { get; set; } = string.Empty;
    }

    // Cambio de contraseña del usuario autenticado.
    public class CambiarPasswordDTO
    {
        [Required(ErrorMessage = "Escribe tu contrasena actual.")]
        public string PasswordActual { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escribe la nueva contrasena.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "La nueva contrasena debe tener entre 8 y 128 caracteres.")]
        public string PasswordNueva { get; set; } = string.Empty;
    }

    // Operacion condicionada del administrador: exige volver a escribir
    // su contraseña y explicar el motivo, que queda en auditoria.
    public class OperacionCondicionadaDTO
    {
        [Required(ErrorMessage = "Confirma con tu contrasena.")]
        public string PasswordAdmin { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escribe el motivo de la operacion.")]
        [StringLength(300, MinimumLength = 10, ErrorMessage = "El motivo debe tener entre 10 y 300 caracteres.")]
        public string Motivo { get; set; } = string.Empty;
    }

    // Descartar una solicitud de recuperacion (por ejemplo, si no la hizo el titular).
    public class DescartarRecuperacionDTO
    {
        [Required(ErrorMessage = "Escribe el motivo.")]
        [StringLength(300, MinimumLength = 5, ErrorMessage = "El motivo debe tener entre 5 y 300 caracteres.")]
        public string Motivo { get; set; } = string.Empty;
    }

    // Solicitud de recuperacion tal como la ve el administrador.
    public class RecuperacionDTO
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string? NumeroControl { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public RolUsuario Rol { get; set; }
        public bool UsuarioActivo { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public EstadoRecuperacion Estado { get; set; }
        public string? AtendidaPorNombre { get; set; }
        public DateTime? FechaAtencion { get; set; }
        public string? Comentario { get; set; }
    }
}
