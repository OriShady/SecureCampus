using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Perfiles de los jefes de carrera (el unico tipo de jefe del sistema).
    // El administrador asigna la carrera que coordina cada jefe.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class PerfilesJefesController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;

        public PerfilesJefesController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // GET: api/PerfilesJefes
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PerfilJefe>>> GetPerfiles()
        {
            return await _context.PerfilesJefes.AsNoTracking().ToListAsync();
        }

        // PUT: api/PerfilesJefes/usuario/5/carrera
        // Asigna (o quita, con null) la carrera que coordina un jefe.
        // Si la cuenta aun no tiene perfil de jefe, se crea.
        [HttpPut("usuario/{usuarioId}/carrera")]
        public async Task<IActionResult> AsignarCarrera(int usuarioId, [FromBody] int? carreraId)
        {
            var usuario = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == usuarioId && u.Rol == RolUsuario.JefeCarrera);

            if (usuario == null)
            {
                return BadRequest(new { mensaje = "La cuenta seleccionada no tiene el rol de jefe de carrera." });
            }

            var perfil = await _context.PerfilesJefes.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (carreraId != null)
            {
                if (!await _context.Carreras.AnyAsync(c => c.Id == carreraId))
                {
                    return BadRequest(new { mensaje = "La carrera seleccionada no existe." });
                }

                bool ocupada = await _context.PerfilesJefes.AnyAsync(p =>
                    p.CarreraId == carreraId && p.UsuarioId != usuarioId);

                if (ocupada)
                {
                    return Conflict(new { mensaje = "Esa carrera ya tiene un jefe asignado." });
                }
            }

            if (perfil == null)
            {
                perfil = new PerfilJefe
                {
                    UsuarioId = usuarioId,
                    NumeroEmpleado = usuario.NumeroControl ?? $"JEF-{usuarioId:D5}",
                    FechaNombramiento = DateTime.UtcNow
                };
                _context.PerfilesJefes.Add(perfil);
            }

            var anterior = perfil.CarreraId;
            perfil.CarreraId = carreraId;

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "CarreraJefeAsignada",
                $"Carrera del jefe: {anterior?.ToString() ?? "ninguna"} -> {carreraId?.ToString() ?? "ninguna"}.",
                usuarioAfectadoId: usuarioId);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Carrera asignada correctamente.", perfil.Id, perfil.UsuarioId, perfil.CarreraId });
        }
    }
}
