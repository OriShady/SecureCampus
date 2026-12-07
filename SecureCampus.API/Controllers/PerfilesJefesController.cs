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

            // El identificador lo asigna la base de datos.
            perfil.Id = 0;

            // La carrera es opcional al crear el perfil, pero debe existir y estar libre.
            var errorCarrera = await ValidarCarreraAsync(perfil.CarreraId, null);
            if (errorCarrera != null) return errorCarrera;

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

        // PUT: api/PerfilesJefes/5/carrera
        // Asigna (o quita, con null) la carrera que coordina el jefe.
        // El jefe de esa carrera es quien autoriza las constancias de sus alumnos.
        [HttpPut("{id}/carrera")]
        public async Task<IActionResult> AsignarCarrera(int id, [FromBody] int? carreraId)
        {
            var perfil = await _context.PerfilesJefes.FindAsync(id);

            if (perfil == null)
            {
                return NotFound(new { mensaje = "El perfil del jefe de carrera no existe." });
            }

            var errorCarrera = await ValidarCarreraAsync(carreraId, perfil.Id);
            if (errorCarrera != null) return errorCarrera;

            var anterior = perfil.CarreraId;
            perfil.CarreraId = carreraId;

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "CarreraJefeAsignada",
                $"Carrera del jefe: {anterior?.ToString() ?? "ninguna"} -> {carreraId?.ToString() ?? "ninguna"}.",
                usuarioAfectadoId: perfil.UsuarioId);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Carrera asignada correctamente.", perfil.Id, perfil.CarreraId });
        }

        // Verifica que la carrera exista y no tenga ya otro jefe.
        private async Task<ActionResult?> ValidarCarreraAsync(int? carreraId, int? perfilActualId)
        {
            if (carreraId == null)
            {
                return null;
            }

            if (!await _context.Carreras.AnyAsync(c => c.Id == carreraId))
            {
                return BadRequest(new { mensaje = "La carrera seleccionada no existe." });
            }

            bool ocupada = await _context.PerfilesJefes.AnyAsync(p =>
                p.CarreraId == carreraId && p.Id != perfilActualId);

            if (ocupada)
            {
                return Conflict(new { mensaje = "Esa carrera ya tiene un jefe asignado." });
            }

            return null;
        }
    }
}