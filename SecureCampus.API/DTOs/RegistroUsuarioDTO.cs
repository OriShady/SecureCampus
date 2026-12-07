using System.ComponentModel.DataAnnotations;
using SecureCampus.API.Models;

namespace SecureCampus.API.DTOs
{
    /// Define la estructura de datos recibida desde el cliente para registrar un usuario completo.
    /// Solo expone los campos que el cliente puede capturar; los campos internos
    /// (intentos fallidos, bloqueo, hash de contraseña) no se aceptan desde la peticion.
    /// El numero de control y el correo los genera el sistema.
    public class RegistroUsuarioDTO
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(50, ErrorMessage = "El nombre no puede exceder los 50 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
        [StringLength(50, ErrorMessage = "El apellido paterno no puede exceder los 50 caracteres.")]
        public string ApellidoPaterno { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "El apellido materno no puede exceder los 50 caracteres.")]
        public string ApellidoMaterno { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contrasena es obligatoria.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "La contrasena debe tener entre 8 y 128 caracteres.")]
        public string Password { get; set; } = string.Empty;

        [StringLength(15, ErrorMessage = "El telefono no puede exceder los 15 caracteres.")]
        public string Telefono { get; set; } = string.Empty;

        /// Define el nivel de privilegios asignado utilizando el enumerador.
        [EnumDataType(typeof(RolUsuario), ErrorMessage = "El rol no es valido.")]
        public RolUsuario Rol { get; set; }

        /// Estudiante: su carrera (obligatoria; define el prefijo de su numero de control).
        /// Jefe de carrera: la carrera que coordina (opcional; autoriza constancias).
        public int? CarreraId { get; set; }

        /// Departamento de profesores y jefes de carrera; si se indica, se crea su perfil departamental.
        public int? DepartamentoId { get; set; }
    }
}
