using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    /// Define la ruta de acceso al controlador
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class PerfilesProfesoresController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Inicializa el contexto
        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        public PerfilesProfesoresController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        /// Configura la peticion GET
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PerfilProfesor>>> GetPerfilesProfesores()
        {
            // Retorna el registro de la base de datos
            return await _context.PerfilesProfesores.ToListAsync();
        }

        /// Configura la peticion POST
        [HttpPost]
        public async Task<ActionResult<PerfilProfesor>> PostPerfilProfesor(PerfilProfesor perfilProfesor)
        {
            var profesorValido = await _context.Usuarios
                .AnyAsync(u => u.Id == perfilProfesor.UsuarioId && u.Rol == RolUsuario.Profesor);
            if (!profesorValido)
            {
                return BadRequest(new { mensaje = "La cuenta seleccionada no tiene el rol de profesor." });
            }

            if (!await _context.Departamentos.AnyAsync(d => d.Id == perfilProfesor.DepartamentoId))
            {
                return BadRequest(new { mensaje = "El departamento seleccionado no existe." });
            }

            if (await _context.PerfilesProfesores.AnyAsync(p => p.UsuarioId == perfilProfesor.UsuarioId))
            {
                return BadRequest(new { mensaje = "El profesor ya tiene un perfil departamental asignado." });
            }


            // El numero de empleado es el mismo identificador del usuario.
            var numeroControl = await _context.Usuarios
                .Where(u => u.Id == perfilProfesor.UsuarioId)
                .Select(u => u.NumeroControl)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(numeroControl))
            {
                perfilProfesor.NumeroEmpleado = numeroControl;
            }

            // Agrega la entidad al contexto
            _context.PerfilesProfesores.Add(perfilProfesor);

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "PerfilProfesorCreado",
                $"Se asigno el departamento {perfilProfesor.DepartamentoId} al profesor.",
                usuarioAfectadoId: perfilProfesor.UsuarioId);

            // Aplica la transaccion en la base de datos
            await _context.SaveChangesAsync();

            // Retorna el estado de creacion
            return CreatedAtAction(nameof(GetPerfilesProfesores), new { id = perfilProfesor.Id }, perfilProfesor);
        }
    }
}