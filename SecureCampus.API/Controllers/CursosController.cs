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
    public class CursosController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Inicializa el contexto
        public CursosController(SecureCampusContext context)
        {
            _context = context;
        }

        /// Configura la peticion GET
        /// Cualquier usuario autenticado puede consultar el catalogo de cursos.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Curso>>> GetCursos()
        {
            // Retorna el registro de la base de datos
            return await _context.Cursos.ToListAsync();
        }

        /// Configura la peticion POST
        [Authorize(Roles = RolAdministrador)]
        [HttpPost]
        public async Task<ActionResult<Curso>> PostCurso(Curso curso)
        {
            // El identificador lo asigna la base de datos.
            curso.Id = 0;

            // Verifica que el titular asignado sea un profesor.
            bool esProfesor = await _context.Usuarios.AnyAsync(u =>
                u.Id == curso.ProfesorId &&
                u.Rol == RolUsuario.Profesor);

            if (!esProfesor)
            {
                return BadRequest(new { mensaje = "El usuario asignado no es un profesor." });
            }

            // Agrega la entidad al contexto
            _context.Cursos.Add(curso);
            // Aplica la transaccion en la base de datos
            await _context.SaveChangesAsync();

            // Retorna el estado de creacion
            return CreatedAtAction(nameof(GetCursos), new { id = curso.Id }, curso);
        }

        /// Configura la peticion GET para obtener los cursos asignados a un profesor especifico.
        [Authorize(Roles = RolProfesor + "," + RolAdministrador)]
        [HttpGet("profesor/{profesorId}")]
        public async Task<ActionResult<IEnumerable<Curso>>> GetCursosPorProfesor(int profesorId)
        {
            if (EsRol(RolUsuario.Profesor) && !EsUsuarioActual(profesorId))
            {
                return Prohibido("Solo puedes consultar tus propios grupos.");
            }

            return await _context.Cursos
                .Where(c => c.ProfesorId == profesorId)
                .ToListAsync();
        }
    }
}