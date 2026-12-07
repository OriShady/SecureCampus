using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;

namespace SecureCampus.API.Controllers
{
    // Clase base para los controladores protegidos.
    // Obtiene la identidad del usuario desde su token JWT,
    // nunca desde datos enviados en la URL o en el cuerpo.
    public abstract class ApiBaseController : ControllerBase
    {
        // Combinaciones de roles usadas en los atributos [Authorize].
        protected const string RolAdministrador = nameof(RolUsuario.Administrador);
        protected const string RolProfesor = nameof(RolUsuario.Profesor);
        protected const string RolEstudiante = nameof(RolUsuario.Estudiante);
        protected const string RolJefeCarrera = nameof(RolUsuario.JefeCarrera);

        // Identificador del usuario autenticado.
        protected int UsuarioActualId
        {
            get
            {
                var valor = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(valor, out int id))
                {
                    throw new UnauthorizedAccessException(
                        "No se pudo identificar al usuario.");
                }

                return id;
            }
        }

        // Indica si el usuario autenticado tiene el rol indicado.
        protected bool EsRol(RolUsuario rol)
        {
            return User.IsInRole(rol.ToString());
        }

        // Indica si el usuario autenticado es el mismo que el solicitado.
        protected bool EsUsuarioActual(int usuarioId)
        {
            return UsuarioActualId == usuarioId;
        }

        // Respuesta 403 con un mensaje que el frontend puede mostrar.
        protected ObjectResult Prohibido(string mensaje)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { mensaje });
        }

        // Carrera que coordina el jefe autenticado (null si aun no tiene).
        protected async Task<int?> CarreraDelJefeAsync(SecureCampusContext context)
        {
            int jefeId = UsuarioActualId;

            return await context.PerfilesJefes
                .Where(p => p.UsuarioId == jefeId)
                .Select(p => p.CarreraId)
                .FirstOrDefaultAsync();
        }

        // Respuesta para un jefe que aun no tiene carrera asignada.
        protected ObjectResult SinCarreraAsignada()
        {
            return Conflict(new
            {
                mensaje = "No tienes una carrera asignada. Pide al administrador que te asigne una."
            });
        }
    }
}
