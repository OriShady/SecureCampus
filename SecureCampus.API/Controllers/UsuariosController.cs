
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

        // Servicio para generar el hash de contraseñas.
        private readonly PasswordService _passwordService;

        // Inicializa el controlador.
        public UsuariosController(
            SecureCampusContext context,
            PasswordService passwordService)
        {
            _context = context;
            _passwordService = passwordService;
        }

        // Obtiene todos los usuarios registrados.
        // Nunca devuelve la contraseña ni los datos de bloqueo.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UsuarioResumenDTO>>> GetUsuarios()
        {
            return await _context.Usuarios
                .AsNoTracking()
                .Select(u => new UsuarioResumenDTO
                {
                    Id = u.Id,
                    Nombre = u.Nombre,
                    ApellidoPaterno = u.ApellidoPaterno,
                    ApellidoMaterno = u.ApellidoMaterno,
                    Correo = u.Correo,
                    Telefono = u.Telefono,
                    Rol = u.Rol
                })
                .ToListAsync();
        }

        // Registra un nuevo usuario y guarda la actividad.
        [HttpPost]
        public async Task<IActionResult> PostUsuario(
            RegistroUsuarioDTO datos)
        {
            var correo = datos.Correo.Trim();

            // Evita cuentas duplicadas con el mismo correo.
            bool correoExistente = await _context.Usuarios
                .AnyAsync(u => u.Correo.ToLower() == correo.ToLower());

            if (correoExistente)
            {
                return Conflict(new
                {
                    mensaje = "Ya existe un usuario con ese correo."
                });
            }

            var usuario = new Usuario
            {
                Nombre = datos.Nombre.Trim(),
                ApellidoPaterno = datos.ApellidoPaterno.Trim(),
                ApellidoMaterno = datos.ApellidoMaterno.Trim(),
                Correo = correo,
                Telefono = datos.Telefono.Trim(),
                Rol = datos.Rol
            };

            // Guarda solo el hash de la contraseña.
            usuario.Password = _passwordService.GenerarHash(
                usuario, datos.Password);

            // Inicia una transaccion para guardar ambos registros.
            await using var transaccion =
                await _context.Database.BeginTransactionAsync();

            // Registra el nuevo usuario.
            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            // Crea un log con el ID del usuario registrado.
            var log = new LogActividad
            {
                Fecha = DateTime.UtcNow,
                Categoria = "Usuario",
                Accion = "UsuarioRegistrado",
                Descripcion = $"Se registro un nuevo usuario con rol {usuario.Rol}.",
                UsuarioId = UsuarioActualId,
                UsuarioAfectadoId = usuario.Id
            };

            // Guarda la actividad en SQLite.
            _context.LogsActividad.Add(log);
            await _context.SaveChangesAsync();

            // Confirma ambos registros.
            await transaccion.CommitAsync();

            // Devuelve el resultado del registro sin contraseña.
            return StatusCode(201, new
            {
                mensaje = "Usuario registrado correctamente.",
                usuario.Id,
                usuario.Nombre,
                usuario.Correo,
                usuario.Rol
            });
        }

    }
}
