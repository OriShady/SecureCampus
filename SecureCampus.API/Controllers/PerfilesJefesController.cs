using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class PerfilesJefesController : ApiBaseController
    {
        // Permite acceder a la base de datos
        private readonly SecureCampusContext _context;

        // Recibe la conexión a la base de datos
        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        public PerfilesJefesController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // GET: api/PerfilesJefes
        // Obtiene todos los perfiles de jefes
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PerfilJefe>>> GetPerfiles()
        {
            return await _context.PerfilesJefes.ToListAsync();
        }

        // POST: api/PerfilesJefes
        // Registra un nuevo perfil de jefe
        [HttpPost]
        public async Task<ActionResult<PerfilJefe>> PostPerfil(PerfilJefe perfil)
        {
            var jefeValido = await _context.Usuarios
                .AnyAsync(u => u.Id == perfil.UsuarioId && u.Rol == RolUsuario.JefeCarrera);
            if (!jefeValido)
            {
                return BadRequest(new { mensaje = "La cuenta seleccionada no tiene el rol de jefe de carrera." });
            }

            if (!await _context.Departamentos.AnyAsync(d => d.Id == perfil.DepartamentoId))
            {
                return BadRequest(new { mensaje = "El departamento seleccionado no existe." });
            }

            if (await _context.PerfilesJefes.AnyAsync(p => p.UsuarioId == perfil.UsuarioId))
            {
                return BadRequest(new { mensaje = "El jefe de carrera ya tiene un perfil departamental asignado." });
            }

            // El numero de empleado es el mismo identificador del usuario.
            var numeroControl = await _context.Usuarios
                .Where(u => u.Id == perfil.UsuarioId)
                .Select(u => u.NumeroControl)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(numeroControl))
            {
                perfil.NumeroEmpleado = numeroControl;
            }

            _context.PerfilesJefes.Add(perfil);

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "PerfilJefeCreado",
                $"Se asigno el departamento {perfil.DepartamentoId} al jefe de carrera.",
                usuarioAfectadoId: perfil.UsuarioId);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetPerfiles),
                new { id = perfil.Id },
                perfil
            );
        }
    }
}