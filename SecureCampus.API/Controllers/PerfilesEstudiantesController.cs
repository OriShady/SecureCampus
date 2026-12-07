using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;

namespace SecureCampus.API.Controllers
{
    /// Define la ruta de acceso al controlador
    [Route("api/[controller]")]
    
    [ApiController]
    public class PerfilesEstudiantesController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Inicializa el contexto
        public PerfilesEstudiantesController(SecureCampusContext context)
        {
            _context = context;
        }

        /// Configura la peticion GET
        [Authorize(Roles = RolAdministrador)]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PerfilEstudiante>>> GetPerfilesEstudiantes()
        {
            // Retorna el registro de la base de datos
            return await _context.PerfilesEstudiantes.ToListAsync();
        }

        // Devuelve el perfil academico del estudiante autenticado.
        [Authorize(Roles = RolEstudiante)]
        [HttpGet("mio")]
        public async Task<ActionResult<PerfilEstudiante>> GetMiPerfil()
        {
            int usuarioId = UsuarioActualId;

            var perfil = await _context.PerfilesEstudiantes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
            {
                return NotFound(new
                {
                    mensaje = "No tienes un perfil academico registrado."
                });
            }

            return perfil;
        }

        /// Configura la peticion POST
        [Authorize(Roles = RolAdministrador)]
        [HttpPost]
        public async Task<ActionResult<PerfilEstudiante>> PostPerfilEstudiante(PerfilEstudiante perfilEstudiante)
        {
            // Agrega la entidad al contexto
            _context.PerfilesEstudiantes.Add(perfilEstudiante);
            // Aplica la transaccion en la base de datos
            await _context.SaveChangesAsync();

            // Retorna el estado de creacion
            return CreatedAtAction(nameof(GetPerfilesEstudiantes), new { id = perfilEstudiante.Id }, perfilEstudiante);
        }

        
        // Actualiza el estado academico de un estudiante.
        [Authorize(Roles = RolAdministrador)]
        [HttpPut("{id}/estado")]
        public async Task<IActionResult> ActualizarEstadoAcademico(
            int id, [FromBody] EstadoAcademico nuevoEstado)
        {
            // Busca el perfil academico.
            var perfil = await _context.PerfilesEstudiantes.FindAsync(id);

            if (perfil == null)
            {
                return NotFound(new
                {
                    mensaje = "El perfil del estudiante no existe."
                });
            }

            // Comprueba que el estado recibido sea valido.
            if (!Enum.IsDefined(typeof(EstadoAcademico), nuevoEstado))
            {
                return BadRequest(new
                {
                    mensaje = "El estado academico no es valido."
                });
            }

            // Actualiza solamente el estado academico.
            perfil.EstadoAcademico = nuevoEstado;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Estado academico actualizado correctamente.",
                perfil.Id,
                perfil.UsuarioId,
                estadoAcademico = perfil.EstadoAcademico.ToString()
            });
        }


    }
}