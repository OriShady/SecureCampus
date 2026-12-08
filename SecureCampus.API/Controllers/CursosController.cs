using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Materias (grupos). Cada una pertenece a una carrera.
    // El jefe de carrera las crea, edita y elimina; el administrador solo consulta.
    [Route("api/[controller]")]
    [ApiController]
    public class CursosController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;

        public CursosController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // GET: api/Cursos
        // Cada rol ve solo lo que le corresponde:
        //   Administrador: todas (consulta) · Jefe: las de su carrera
        //   Profesor: las que imparte · Estudiante: en las que esta inscrito.
        [HttpGet]
        public async Task<ActionResult<List<CursoDTO>>> GetCursos()
        {
            var consulta = _context.Cursos.AsQueryable();
            int usuarioId = UsuarioActualId;

            if (EsRol(RolUsuario.JefeCarrera))
            {
                int? carreraId = await CarreraDelJefeAsync(_context);
                if (carreraId == null) return SinCarreraAsignada();

                consulta = consulta.Where(c => c.CarreraId == carreraId);
            }
            else if (EsRol(RolUsuario.Profesor))
            {
                consulta = consulta.Where(c => c.ProfesorId == usuarioId);
            }
            else if (EsRol(RolUsuario.Estudiante))
            {
                // Solo las materias que cursa este semestre; las anteriores estan en su historial.
                consulta = consulta.Where(c =>
                    _context.Inscripciones.Vigentes(_context).Any(i => i.CursoId == c.Id && i.EstudianteId == usuarioId));
            }

            return await ProyectarAsync(consulta);
        }

        // POST: api/Cursos
        // El jefe crea una materia de su carrera y le asigna un profesor activo.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpPost]
        public async Task<ActionResult<CursoDTO>> PostCurso(CursoGuardarDTO datos)
        {
            int? carreraId = await CarreraDelJefeAsync(_context);
            if (carreraId == null) return SinCarreraAsignada();

            var errorProfesor = await ValidarProfesorAsync(datos.ProfesorId);
            if (errorProfesor != null) return errorProfesor;

            var curso = new Curso
            {
                Nombre = datos.Nombre.Trim(),
                Clave = NormalizarClave(datos.Clave),
                Creditos = datos.Creditos,
                CantidadParciales = datos.CantidadParciales,
                ProfesorId = datos.ProfesorId,
                CarreraId = carreraId.Value
            };

            _context.Cursos.Add(curso);
            await _context.SaveChangesAsync();

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Curso,
                "CursoCreado",
                $"Se creo la materia {curso.Id} \"{curso.Nombre}\" ({curso.Clave}, {curso.Creditos} creditos) con {curso.CantidadParciales} parciales.",
                usuarioAfectadoId: curso.ProfesorId);

            return StatusCode(201, (await ProyectarAsync(_context.Cursos.Where(c => c.Id == curso.Id))).Single());
        }

        // PUT: api/Cursos/5
        // Cambia el nombre, la clave, los creditos, el profesor o los parciales
        // de una materia de su carrera.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpPut("{id}")]
        public async Task<ActionResult<CursoDTO>> PutCurso(int id, CursoGuardarDTO datos)
        {
            var (curso, error) = await ObtenerDeMiCarreraAsync(id);
            if (error != null) return error;

            if (curso!.ProfesorId != datos.ProfesorId)
            {
                var errorProfesor = await ValidarProfesorAsync(datos.ProfesorId);
                if (errorProfesor != null) return errorProfesor;
            }

            // Los parciales no cambian si ya se capturaron calificaciones.
            if (curso.CantidadParciales != datos.CantidadParciales &&
                await _context.Calificaciones.AnyAsync(c => c.CursoId == id))
            {
                return Conflict(new
                {
                    mensaje = "La materia ya tiene calificaciones; no se puede cambiar el numero de parciales."
                });
            }

            var cambios = new List<string>();
            var nombre = datos.Nombre.Trim();
            var clave = NormalizarClave(datos.Clave);

            if (curso.Nombre != nombre) cambios.Add($"nombre \"{curso.Nombre}\" -> \"{nombre}\"");
            if (curso.Clave != clave) cambios.Add($"clave {curso.Clave ?? "(sin clave)"} -> {clave}");
            if (curso.Creditos != datos.Creditos) cambios.Add($"creditos {curso.Creditos?.ToString() ?? "(sin creditos)"} -> {datos.Creditos}");
            if (curso.ProfesorId != datos.ProfesorId) cambios.Add($"profesor {curso.ProfesorId} -> {datos.ProfesorId}");
            if (curso.CantidadParciales != datos.CantidadParciales) cambios.Add($"parciales {curso.CantidadParciales} -> {datos.CantidadParciales}");

            curso.Nombre = nombre;
            curso.Clave = clave;
            curso.Creditos = datos.Creditos;
            curso.ProfesorId = datos.ProfesorId;
            curso.CantidadParciales = datos.CantidadParciales;

            if (cambios.Count > 0)
            {
                _auditoria.Registrar(
                    CategoriaLog.Curso,
                    "CursoActualizado",
                    $"Materia {curso.Id}: {string.Join(", ", cambios)}.",
                    usuarioAfectadoId: curso.ProfesorId);

                await _context.SaveChangesAsync();
            }

            return (await ProyectarAsync(_context.Cursos.Where(c => c.Id == id))).Single();
        }

        // DELETE: api/Cursos/5
        // Solo se elimina una materia sin alumnos inscritos.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCurso(int id)
        {
            var (curso, error) = await ObtenerDeMiCarreraAsync(id);
            if (error != null) return error;

            if (await _context.Inscripciones.AnyAsync(i => i.CursoId == id))
            {
                return Conflict(new { mensaje = "La materia tiene alumnos inscritos; dalos de baja antes de eliminarla." });
            }

            _context.Cursos.Remove(curso!);

            _auditoria.Registrar(
                CategoriaLog.Curso,
                "CursoEliminado",
                $"Se elimino la materia {curso!.Id} \"{curso.Nombre}\".",
                usuarioAfectadoId: curso.ProfesorId);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Materia eliminada." });
        }

        // GET: api/Cursos/profesor/5
        // Materias que imparte un profesor.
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

        // El titular debe ser un profesor con la cuenta activa.
        private async Task<ActionResult?> ValidarProfesorAsync(int profesorId)
        {
            var profesor = await _context.Usuarios
                .AsNoTracking()
                .Where(u => u.Id == profesorId && u.Rol == RolUsuario.Profesor)
                .Select(u => new { u.Activo })
                .FirstOrDefaultAsync();

            if (profesor == null)
            {
                return BadRequest(new { mensaje = "El usuario asignado no es un profesor." });
            }

            if (!profesor.Activo)
            {
                return Conflict(new { mensaje = "El profesor esta dado de baja; reactivalo o elige otro." });
            }

            return null;
        }

        // La materia debe existir y ser de la carrera del jefe autenticado.
        private async Task<(Curso? Curso, ActionResult? Error)> ObtenerDeMiCarreraAsync(int id)
        {
            int? carreraId = await CarreraDelJefeAsync(_context);
            if (carreraId == null) return (null, SinCarreraAsignada());

            var curso = await _context.Cursos.FindAsync(id);

            if (curso == null)
            {
                return (null, NotFound(new { mensaje = "La materia no existe." }));
            }

            if (curso.CarreraId != carreraId)
            {
                return (null, Prohibido("Solo puedes modificar materias de tu carrera."));
            }

            return (curso, null);
        }

        // Proyecta las materias con su carrera, su profesor y sus inscritos.
        private static string NormalizarClave(string clave) => clave.Trim().ToUpperInvariant();

        private async Task<List<CursoDTO>> ProyectarAsync(IQueryable<Curso> consulta)
        {
            var cursos = await consulta
                .AsNoTracking()
                .OrderBy(c => c.Nombre)
                .Select(c => new CursoDTO
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    Clave = c.Clave,
                    Creditos = c.Creditos,
                    CantidadParciales = c.CantidadParciales,
                    ProfesorId = c.ProfesorId,
                    ProfesorNumeroControl = c.Profesor!.NumeroControl,
                    Profesor = c.Profesor.Nombre + " " + c.Profesor.ApellidoPaterno,
                    CarreraId = c.CarreraId,
                    Carrera = _context.Carreras.Where(r => r.Id == c.CarreraId).Select(r => r.Nombre).FirstOrDefault() ?? string.Empty,
                    CarreraClave = _context.Carreras.Where(r => r.Id == c.CarreraId).Select(r => r.Clave).FirstOrDefault(),
                    Inscritos = _context.Inscripciones.Vigentes(_context).Count(i => i.CursoId == c.Id)
                })
                .ToListAsync();

            return cursos;
        }
    }
}
