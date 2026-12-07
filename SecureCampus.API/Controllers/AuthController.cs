
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;


using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        
    private readonly SecureCampusContext _context;
    private readonly JwtService _jwtService;
    private readonly PasswordService _passwordService;
    private readonly AuditoriaService _auditoria;

    // Recibe el contexto, el servicio JWT, el de contraseñas y el de auditoria.
    public AuthController(
        SecureCampusContext context,
        JwtService jwtService,
        PasswordService passwordService,
        AuditoriaService auditoria)
    {
        _context = context;
        _jwtService = jwtService;
        _passwordService = passwordService;
        _auditoria = auditoria;
    }


        
        // Registra las actividades de acceso en la base de datos.
        // Durante el login aun no hay token, por eso el actor se indica explicitamente.
        private void RegistrarLog(
            string accion,
            string descripcion,
            int? usuarioId = null)
        {
            _auditoria.Registrar(
                CategoriaLog.Acceso,
                accion,
                descripcion,
                usuarioAfectadoId: usuarioId,
                usuarioId: usuarioId);
        }


        // Inicio de sesion con bloqueo temporal.
        // Es el unico endpoint que no requiere token.
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] LoginDTO request)
        {
            // Buscar usuario por correo, sin comprobar
            // todavia la contraseña.
            // El correo institucional no distingue mayusculas.
            var correo = (request.Correo ?? string.Empty).Trim().ToLowerInvariant();

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.Correo.ToLower() == correo);

            if (usuario == null)
            {
                // Registrar el intento con un correo que no existe.
                RegistrarLog(
                    "LoginFallido",
                    $"Intento de inicio de sesion con un correo no registrado: {request.Correo}"
                );

                await _context.SaveChangesAsync();

                return Unauthorized(new
                {
                    mensaje = "Credenciales invalidas."
                });
            }

            var ahora = DateTime.UtcNow;

            
            // Comprobar si la cuenta sigue bloqueada.
            if (usuario.BloqueadoHasta > ahora)
            {
                // Registrar el intento de acceso durante el bloqueo.
                RegistrarLog(
                    "AccesoDenegado",
                    "Intento de acceso a una cuenta bloqueada.",
                    usuario.Id
                );

                // Guardar el registro de actividad en SQLite.
                await _context.SaveChangesAsync();

                return StatusCode(423, new
                {
                    mensaje = "Cuenta bloqueada temporalmente. Intenta mas tarde."
                });
            }


            
            // Reiniciar contador si el bloqueo ya termino.
            if (usuario.BloqueadoHasta != null &&
                usuario.BloqueadoHasta <= ahora)
            {   
                // Registrar que el bloqueo de 15 minutos termino.
                RegistrarLog(
                    "CuentaDesbloqueada",
                    "La cuenta quedo disponible despues de 15 minutos de bloqueo.",
                    usuario.Id
                );

                // Reiniciar los intentos fallidos.
                usuario.IntentosFallidos = 0;
                usuario.BloqueadoHasta = null;

                // Guardar el desbloqueo en SQLite.
                await _context.SaveChangesAsync();
            }


            // Compara la contraseña contra el hash guardado.
            var (passwordValida, requiereRehash) =
                _passwordService.Verificar(usuario, request.Password);

            if (!passwordValida)
            {
                usuario.IntentosFallidos++;
                usuario.UltimoIntentoFallido = ahora;
                
                // Registrar el intento fallido.
                RegistrarLog(
                    "LoginFallido",
                    "Intento de inicio de sesion con contraseña incorrecta.",
                    usuario.Id
                );


                // Bloquear al llegar a tres intentos.
                
                if (usuario.IntentosFallidos >= 3)
                {
                    // Bloquear la cuenta durante 15 minutos.
                    usuario.BloqueadoHasta =
                        ahora.AddMinutes(15);

                    // Registrar el bloqueo en el historial.
                    RegistrarLog(
                        "CuentaBloqueada",
                        "Cuenta bloqueada por 3 intentos fallidos durante 15 minutos.",
                        usuario.Id
                    );

                    // Guardar el bloqueo y los logs en SQLite.
                    await _context.SaveChangesAsync();

                    return StatusCode(423, new
                    {
                        mensaje = "Cuenta bloqueada durante 15 minutos."
                    });
                }


                await _context.SaveChangesAsync();

                return Unauthorized(new
                {
                    mensaje = "Credenciales invalidas."
                });
            }

            // Una cuenta dada de baja no puede entrar aunque la contraseña sea correcta.
            if (!usuario.Activo)
            {
                RegistrarLog(
                    "AccesoDenegado",
                    "Intento de acceso de una cuenta dada de baja.",
                    usuario.Id
                );

                await _context.SaveChangesAsync();

                return StatusCode(403, new
                {
                    mensaje = "Tu cuenta esta dada de baja. Contacta a tu jefe de carrera o al administrador."
                });
            }

            // Actualiza el hash si el algoritmo cambio de parametros.
            if (requiereRehash)
            {
                usuario.Password = _passwordService.GenerarHash(
                    usuario, request.Password);
            }

            // Reiniciar contador si el acceso es correcto.
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;

            // Registrar el inicio de sesion exitoso.
            RegistrarLog(
                "LoginExitoso",
                "El usuario inicio sesion correctamente.",
                usuario.Id
            );

            // Guardar los cambios y el registro de actividad.
            await _context.SaveChangesAsync();


           
        // Generar un token JWT para el usuario autenticado.
        var token = _jwtService.GenerarToken(usuario);

        // Responder con los datos del usuario y su token.
        // La contraseña no se incluye en la respuesta.
        return Ok(new
        {
            mensaje = "Inicio de sesion correcto.",
            usuario.Id,
            usuario.NumeroControl,
            usuario.Nombre,
            usuario.Correo,
            usuario.Rol,
            token
        });

        }

        // Registra el cierre de sesion del usuario autenticado.
        // El token JWT sigue siendo valido hasta su expiracion;
        // el frontend lo elimina del navegador.
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Acceso,
                "CierreSesion",
                "El usuario cerro su sesion.");

            return Ok(new { mensaje = "Sesion cerrada." });
        }
    }
}
