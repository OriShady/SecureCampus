
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Gestiona las operaciones relacionadas con los usuarios.
    // Solo el administrador puede consultar o registrar usuarios.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class UsuariosController : ApiBaseController
    {
        // Contexto de la base de datos.
        private readonly SecureCampusContext _context;

        // Registro de cuentas con su perfil.
        private readonly RegistroUsuarioService _registro;

        // Inicializa el controlador.
        public UsuariosController(
            SecureCampusContext context,
            RegistroUsuarioService registro)
        {
            _context = context;
            _registro = registro;
        }

        // Obtiene todos los usuarios registrados.
        // Nunca devuelve la contraseña ni los datos de bloqueo.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UsuarioResumenDTO>>> GetUsuarios()
        {
            return await _context.Usuarios
                .AsNoTracking()
                .OrderBy(u => u.NumeroControl)
                .Select(u => new UsuarioResumenDTO
                {
                    Id = u.Id,
                    NumeroControl = u.NumeroControl,
                    Nombre = u.Nombre,
                    ApellidoPaterno = u.ApellidoPaterno,
                    ApellidoMaterno = u.ApellidoMaterno,
                    Correo = u.Correo,
                    Telefono = u.Telefono,
                    Rol = u.Rol,
                    Activo = u.Activo
                })
                .ToListAsync();
        }

        // Registra un nuevo usuario de cualquier rol.
        // El numero de control y el correo los genera el sistema y
        // se crea el perfil que corresponde al rol.
        [HttpPost]
        public async Task<IActionResult> PostUsuario(RegistroUsuarioDTO datos)
        {
            try
            {
                var usuario = await _registro.RegistrarAsync(datos);
                return StatusCode(201, RegistroUsuarioService.Respuesta(usuario));
            }
            catch (RegistroUsuarioException ex)
            {
                return StatusCode(ex.StatusCode, new { mensaje = ex.Message });
            }
        }
    }
}
