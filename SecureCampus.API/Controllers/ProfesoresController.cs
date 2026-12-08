using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Alta y baja de profesores.
    // Los profesores pertenecen a un departamento (no a una carrera) y
    // cualquier jefe puede asignarlos a materias de su carrera.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolJefeCarrera + "," + RolAdministrador)]
    public class ProfesoresController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;
        private readonly RegistroUsuarioService _registro;

        public ProfesoresController(
            SecureCampusContext context,
            AuditoriaService auditoria,
            RegistroUsuarioService registro)
        {
            _context = context;
            _auditoria = auditoria;
            _registro = registro;
        }

        // GET: api/Profesores
        // Todos los profesores con su departamento, estado y materias.
        [HttpGet]
        public async Task<ActionResult<List<ProfesorDTO>>> GetProfesores()
        {
            int? carreraId = null;

            if (EsRol(RolUsuario.JefeCarrera))
            {
                carreraId = await CarreraDelJefeAsync(_context);
                if (carreraId == null) return SinCarreraAsignada();
            }

            return await _context.Usuarios
                .AsNoTracking()
                .Where(u => u.Rol == RolUsuario.Profesor)
                .OrderBy(u => u.NumeroControl)
                .Select(u => new ProfesorDTO
                {
                    Id = u.Id,
                    NumeroControl = u.NumeroControl,
                    Nombre = u.Nombre + " " + u.ApellidoPaterno + " " + u.ApellidoMaterno,
                    Correo = u.Correo,
                    Telefono = u.Telefono,
                    Activo = u.Activo,
                    DepartamentoId = _context.PerfilesProfesores
                        .Where(p => p.UsuarioId == u.Id)
                        .Select(p => (int?)p.DepartamentoId)
                        .FirstOrDefault(),
                    Departamento = (
                        from p in _context.PerfilesProfesores
                        join d in _context.Departamentos on p.DepartamentoId equals d.Id
                        where p.UsuarioId == u.Id
                        select d.Nombre).FirstOrDefault(),
                    MateriasTotal = _context.Cursos.Count(c => c.ProfesorId == u.Id),
                    MateriasEnMiCarrera = carreraId == null
                        ? 0
                        : _context.Cursos.Count(c => c.ProfesorId == u.Id && c.CarreraId == carreraId)
                })
                .ToListAsync();
        }

        // POST: api/Profesores
        // Da de alta a un profesor: crea su cuenta, numero de control y perfil.
        [HttpPost]
        public async Task<IActionResult> PostProfesor(RegistroUsuarioDTO datos)
        {
            if (EsRol(RolUsuario.JefeCarrera) && await CarreraDelJefeAsync(_context) == null)
            {
                return SinCarreraAsignada();
            }

            datos.Rol = RolUsuario.Profesor;
            datos.CarreraId = null;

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

        // PUT: api/Profesores/5/baja
        // Desactiva la cuenta del profesor: ya no puede iniciar sesion.
        // Solo si no tiene materias asignadas en ninguna carrera.
        // El administrador usa la operacion condicionada de UsuariosController.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpPut("{id}/baja")]
        public async Task<IActionResult> DarDeBaja(int id)
        {
            var (profesor, error) = await ObtenerProfesorAsync(id);
            if (error != null) return error;

            if (!profesor!.Activo)
            {
                return Conflict(new { mensaje = "El profesor ya esta dado de baja." });
            }

            int materias = await _context.Cursos.CountAsync(c => c.ProfesorId == id);

            if (materias > 0)
            {
                return Conflict(new
                {
                    mensaje = $"El profesor tiene {materias} materia(s) asignada(s). Reasignalas a otro profesor antes de darlo de baja."
                });
            }

            profesor.Activo = false;

            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "ProfesorDadoDeBaja",
                $"Se dio de baja al profesor {profesor.NumeroControl}.",
                usuarioAfectadoId: profesor.Id);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Profesor dado de baja." });
        }

        // PUT: api/Profesores/5/reactivar
        [Authorize(Roles = RolJefeCarrera)]
        [HttpPut("{id}/reactivar")]
        public async Task<IActionResult> Reactivar(int id)
        {
            var (profesor, error) = await ObtenerProfesorAsync(id);
            if (error != null) return error;

            if (profesor!.Activo)
            {
                return Conflict(new { mensaje = "El profesor ya esta activo." });
            }

            profesor.Activo = true;

            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "ProfesorReactivado",
                $"Se reactivo al profesor {profesor.NumeroControl}.",
                usuarioAfectadoId: profesor.Id);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Profesor reactivado." });
        }

        private async Task<(Usuario? Profesor, ActionResult? Error)> ObtenerProfesorAsync(int id)
        {
            if (EsRol(RolUsuario.JefeCarrera) && await CarreraDelJefeAsync(_context) == null)
            {
                return (null, SinCarreraAsignada());
            }

            var profesor = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Id == id && u.Rol == RolUsuario.Profesor);

            if (profesor == null)
            {
                return (null, NotFound(new { mensaje = "El profesor no existe." }));
            }

            return (profesor, null);
        }
    }
}
