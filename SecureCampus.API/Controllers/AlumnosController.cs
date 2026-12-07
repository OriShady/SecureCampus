using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Alumnos de cada carrera.
    // El jefe registra a los alumnos de su carrera y cambia su estado academico;
    // el administrador consulta y registra en cualquier carrera.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolJefeCarrera + "," + RolAdministrador)]
    public class AlumnosController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;
        private readonly RegistroUsuarioService _registro;

        public AlumnosController(
            SecureCampusContext context,
            AuditoriaService auditoria,
            RegistroUsuarioService registro)
        {
            _context = context;
            _auditoria = auditoria;
            _registro = registro;
        }

        // GET: api/Alumnos
        // Jefe: los alumnos de su carrera. Administrador: todos.
        [HttpGet]
        public async Task<ActionResult<List<AlumnoDTO>>> GetAlumnos()
        {
            var perfiles = _context.PerfilesEstudiantes.AsQueryable();

            if (EsRol(RolUsuario.JefeCarrera))
            {
                int? carreraId = await CarreraDelJefeAsync(_context);
                if (carreraId == null) return SinCarreraAsignada();

                perfiles = perfiles.Where(p => p.CarreraId == carreraId);
            }

            return await (
                from p in perfiles
                join u in _context.Usuarios on p.UsuarioId equals u.Id
                orderby u.NumeroControl
                select new AlumnoDTO
                {
                    Id = u.Id,
                    NumeroControl = u.NumeroControl,
                    Nombre = u.Nombre + " " + u.ApellidoPaterno + " " + u.ApellidoMaterno,
                    Correo = u.Correo,
                    CarreraId = p.CarreraId,
                    Carrera = _context.Carreras
                        .Where(c => c.Id == p.CarreraId)
                        .Select(c => c.Nombre)
                        .FirstOrDefault() ?? string.Empty,
                    SemestreActual = p.SemestreActual,
                    EstadoAcademico = p.EstadoAcademico,
                    Activo = u.Activo
                })
                .AsNoTracking()
                .ToListAsync();
        }

        // POST: api/Alumnos
        // Registra a un alumno. El jefe solo puede registrarlo en su carrera.
        [HttpPost]
        public async Task<IActionResult> PostAlumno(RegistroUsuarioDTO datos)
        {
            if (EsRol(RolUsuario.JefeCarrera))
            {
                int? carreraId = await CarreraDelJefeAsync(_context);
                if (carreraId == null) return SinCarreraAsignada();

                datos.CarreraId = carreraId;
            }

            datos.Rol = RolUsuario.Estudiante;
            datos.DepartamentoId = null;

            try
            {
                var usuario = await _registro.RegistrarAsync(datos);
                return StatusCode(201, RegistroUsuarioService.Respuesta(usuario));
            }
            catch (RegistroUsuarioException ex)
            {
                return StatusCode(ex.StatusCode, new { mensaje = ex.Message });
            }
        }

        // PUT: api/Alumnos/5/estado
        // Cambia el estado academico (Activo, Baja, Egresado) de un alumno de su carrera.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpPut("{usuarioId}/estado")]
        public async Task<IActionResult> CambiarEstado(int usuarioId, [FromBody] EstadoAcademico nuevoEstado)
        {
            if (!Enum.IsDefined(nuevoEstado))
            {
                return BadRequest(new { mensaje = "El estado academico no es valido." });
            }

            int? carreraId = await CarreraDelJefeAsync(_context);
            if (carreraId == null) return SinCarreraAsignada();

            var perfil = await _context.PerfilesEstudiantes.FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
            {
                return NotFound(new { mensaje = "El alumno no tiene perfil academico." });
            }

            if (perfil.CarreraId != carreraId)
            {
                return Prohibido("Solo puedes modificar alumnos de tu carrera.");
            }

            if (perfil.EstadoAcademico == nuevoEstado)
            {
                return Ok(new { mensaje = "Sin cambios.", estadoAcademico = perfil.EstadoAcademico });
            }

            var anterior = perfil.EstadoAcademico;
            perfil.EstadoAcademico = nuevoEstado;

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "EstadoAcademicoActualizado",
                $"Estado academico: {anterior} -> {nuevoEstado}.",
                usuarioAfectadoId: usuarioId);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Estado academico actualizado.", estadoAcademico = perfil.EstadoAcademico });
        }
    }
}
