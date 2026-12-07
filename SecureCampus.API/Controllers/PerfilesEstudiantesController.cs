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
    public class PerfilesEstudiantesController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Inicializa el contexto
        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        // Genera numeros de control y correos institucionales.
        private readonly IdentificadorService _identificadores;

        public PerfilesEstudiantesController(
            SecureCampusContext context,
            AuditoriaService auditoria,
            IdentificadorService identificadores)
        {
            _context = context;
            _auditoria = auditoria;
            _identificadores = identificadores;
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
            // El identificador lo asigna la base de datos.
            perfilEstudiante.Id = 0;

            var usuario = await _context.Usuarios.FindAsync(perfilEstudiante.UsuarioId);

            if (usuario == null || usuario.Rol != RolUsuario.Estudiante)
            {
                return BadRequest(new { mensaje = "La cuenta seleccionada no tiene el rol de estudiante." });
            }

            if (await _context.PerfilesEstudiantes.AnyAsync(p => p.UsuarioId == usuario.Id))
            {
                return BadRequest(new { mensaje = "El estudiante ya tiene un perfil academico." });
            }

            var claveCarrera = await _context.Carreras
                .Where(c => c.Id == perfilEstudiante.CarreraId)
                .Select(c => c.Clave)
                .FirstOrDefaultAsync();

            if (claveCarrera == null)
            {
                return BadRequest(new { mensaje = "La carrera seleccionada no existe." });
            }

            // Si la cuenta aun no tiene numero de control, se genera con su carrera.
            if (string.IsNullOrEmpty(usuario.NumeroControl))
            {
                try
                {
                    usuario.NumeroControl = await _identificadores.GenerarAsync(
                        RolUsuario.Estudiante, claveCarrera);
                }
                catch (IdentificadorException ex)
                {
                    return Conflict(new { mensaje = ex.Message });
                }

                usuario.Correo = IdentificadorService.CorreoPara(usuario.NumeroControl);
            }

            // El perfil usa el mismo identificador que la cuenta.
            perfilEstudiante.NumeroControl = usuario.NumeroControl;

            // Agrega la entidad al contexto
            _context.PerfilesEstudiantes.Add(perfilEstudiante);

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "PerfilEstudianteCreado",
                $"Se creo el perfil academico con numero de control {perfilEstudiante.NumeroControl}.",
                usuarioAfectadoId: perfilEstudiante.UsuarioId);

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
            var estadoAnterior = perfil.EstadoAcademico;
            perfil.EstadoAcademico = nuevoEstado;

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "EstadoAcademicoActualizado",
                $"Estado academico: {estadoAnterior} -> {nuevoEstado}.",
                usuarioAfectadoId: perfil.UsuarioId);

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