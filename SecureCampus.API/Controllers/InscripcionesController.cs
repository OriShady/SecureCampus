using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    /// Gestiona las operaciones de red para la entidad Inscripcion.
    [Route("api/[controller]")]
    [ApiController]
    public class InscripcionesController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;

        /// Inicializa el controlador asignando el contexto de la base de datos.
        /// Contexto inyectado por el framework.
        public InscripcionesController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        /// Inserta un nuevo registro de inscripcion validando que no existan duplicados.
        /// Entidad de inscripcion a registrar.
        /// Confirmacion de la creacion o error de validacion.
        
    // El jefe inscribe alumnos activos de su carrera en materias de su carrera.
    [Authorize(Roles = RolJefeCarrera)]
    [HttpPost]
    public async Task<ActionResult<Inscripcion>> PostInscripcion(
        Inscripcion inscripcion)
    {
        // El identificador lo asigna la base de datos.
        inscripcion.Id = 0;
        inscripcion.Estudiante = null;
        inscripcion.Curso = null;

        int? carreraId = await CarreraDelJefeAsync(_context);
        if (carreraId == null) return SinCarreraAsignada();

        // Verifica que el curso exista y sea de su carrera.
        var cursoCarreraId = await _context.Cursos
            .Where(c => c.Id == inscripcion.CursoId)
            .Select(c => (int?)c.CarreraId)
            .FirstOrDefaultAsync();

        if (cursoCarreraId == null)
        {
            return NotFound(new { mensaje = "La materia no existe." });
        }

        if (cursoCarreraId != carreraId)
        {
            return Prohibido("Solo puedes inscribir alumnos en materias de tu carrera.");
        }

        // Verifica que sea un alumno de su carrera, con la cuenta activa y academicamente activo.
        var alumno = await (
            from u in _context.Usuarios
            join p in _context.PerfilesEstudiantes on u.Id equals p.UsuarioId
            where u.Id == inscripcion.EstudianteId && u.Rol == RolUsuario.Estudiante
            select new { u.Activo, p.CarreraId, p.EstadoAcademico, p.SemestreActual })
            .FirstOrDefaultAsync();

        if (alumno == null)
        {
            return BadRequest(new { mensaje = "El usuario seleccionado no es un estudiante con perfil academico." });
        }

        if (alumno.CarreraId != carreraId)
        {
            return Prohibido("Solo puedes inscribir alumnos de tu carrera.");
        }

        if (!alumno.Activo || alumno.EstadoAcademico != EstadoAcademico.Activo)
        {
            return Conflict(new { mensaje = "Solo se pueden inscribir alumnos activos." });
        }

        // Verificar que el estudiante no esté inscrito.
        var inscripcionDuplicada = await _context.Inscripciones
            .AnyAsync(i =>
                i.CursoId == inscripcion.CursoId &&
                i.EstudianteId == inscripcion.EstudianteId);

        if (inscripcionDuplicada)
        {
            return BadRequest(new
            {
                mensaje = "El estudiante ya esta matriculado en este curso."
            });
        }

        // Iniciar una transaccion.
        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        // Registrar la inscripcion en el semestre que cursa el alumno.
        inscripcion.Semestre = alumno.SemestreActual;
        _context.Inscripciones.Add(inscripcion);
        await _context.SaveChangesAsync();

        // Registrar la actividad en el historial.
        _auditoria.Registrar(
            CategoriaLog.Inscripcion,
            "InscripcionRegistrada",
            $"Se inscribio al estudiante {inscripcion.EstudianteId} " +
            $"en el curso {inscripcion.CursoId}.",
            usuarioAfectadoId: inscripcion.EstudianteId);

        await _context.SaveChangesAsync();

        // Confirmar la inscripcion y su log.
        await transaccion.CommitAsync();

        return Ok(inscripcion);
    }


        /// Recupera el listado de inscripciones asociadas a un curso especifico.
        /// Identificador del curso.
        /// Coleccion de objetos tipo Inscripcion.
        /// El profesor solo consulta los cursos que imparte y el jefe los de su carrera;
        /// el administrador consulta todos.
        [Authorize(Roles = RolAdministrador + "," + RolProfesor + "," + RolJefeCarrera)]
        [HttpGet("curso/{cursoId}")]
        public async Task<ActionResult<IEnumerable<InscripcionListaDTO>>> GetInscripcionesPorCurso(int cursoId)
        {
            if (EsRol(RolUsuario.JefeCarrera))
            {
                int? carreraId = await CarreraDelJefeAsync(_context);
                if (carreraId == null) return SinCarreraAsignada();

                if (!await _context.Cursos.AnyAsync(c => c.Id == cursoId && c.CarreraId == carreraId))
                {
                    return Prohibido("Solo puedes consultar las materias de tu carrera.");
                }
            }

            if (EsRol(RolUsuario.Profesor))
            {
                int profesorId = UsuarioActualId;
                bool esTitular = await _context.Cursos
                    .AnyAsync(c => c.Id == cursoId && c.ProfesorId == profesorId);

                if (!esTitular)
                {
                    return Prohibido("Solo puedes consultar los alumnos de tus propios grupos.");
                }
            }

            // Solo los alumnos que la cursan este semestre; los anteriores son historial.
            return await _context.Inscripciones
                .Where(i => i.CursoId == cursoId)
                .Vigentes(_context)
                .OrderBy(i => i.Estudiante!.NumeroControl)
                .Select(i => new InscripcionListaDTO
                {
                    Id = i.Id,
                    EstudianteId = i.EstudianteId,
                    CursoId = i.CursoId,
                    Estudiante = i.Estudiante == null ? null : new EstudianteListaDTO
                    {
                        Id = i.Estudiante.Id,
                        NumeroControl = i.Estudiante.NumeroControl,
                        Nombre = i.Estudiante.Nombre,
                        ApellidoPaterno = i.Estudiante.ApellidoPaterno,
                        ApellidoMaterno = i.Estudiante.ApellidoMaterno
                    }
                })
                .ToListAsync();
        }

        /// Recupera las inscripciones de una materia solo si pertenece al profesor indicado.
        [Authorize(Roles = RolProfesor + "," + RolAdministrador)]
        [HttpGet("profesor/{profesorId}/curso/{cursoId}")]
        public async Task<ActionResult<IEnumerable<InscripcionListaDTO>>> GetInscripcionesPorProfesorYCurso(int profesorId, int cursoId)
        {
            if (EsRol(RolUsuario.Profesor) && !EsUsuarioActual(profesorId))
            {
                return Prohibido("Solo puedes consultar tus propios grupos.");
            }

            var cursoAsignado = await _context.Cursos
                .AnyAsync(c => c.Id == cursoId && c.ProfesorId == profesorId);

            if (!cursoAsignado)
            {
                return NotFound(new { mensaje = "La materia no pertenece al profesor indicado." });
            }

            return await _context.Inscripciones
                .Where(i => i.CursoId == cursoId)
                .Vigentes(_context)
                .OrderBy(i => i.Estudiante!.ApellidoPaterno)
                .ThenBy(i => i.Estudiante!.ApellidoMaterno)
                .ThenBy(i => i.Estudiante!.Nombre)
                .Select(i => new InscripcionListaDTO
                {
                    Id = i.Id,
                    EstudianteId = i.EstudianteId,
                    CursoId = i.CursoId,
                    Estudiante = i.Estudiante == null ? null : new EstudianteListaDTO
                    {
                        Id = i.Estudiante.Id,
                        NumeroControl = i.Estudiante.NumeroControl,
                        Nombre = i.Estudiante.Nombre,
                        ApellidoPaterno = i.Estudiante.ApellidoPaterno,
                        ApellidoMaterno = i.Estudiante.ApellidoMaterno
                    }
                })
                .ToListAsync();
        }

        /// Elimina un registro de inscripcion existente mediante su identificador.
        /// Identificador de la inscripcion a eliminar.
        /// Estado de la operacion.
        
    // El jefe da de baja a un alumno de una materia de su carrera.
    [Authorize(Roles = RolJefeCarrera)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteInscripcion(int id)
    {
        // Buscar la inscripcion que se desea eliminar.
        var inscripcion = await _context.Inscripciones.FindAsync(id);

        if (inscripcion == null)
        {
            return NotFound(new
            {
                mensaje = "El registro de inscripcion no existe."
            });
        }

        int? carreraId = await CarreraDelJefeAsync(_context);
        if (carreraId == null) return SinCarreraAsignada();

        if (!await _context.Cursos.AnyAsync(c => c.Id == inscripcion.CursoId && c.CarreraId == carreraId))
        {
            return Prohibido("Solo puedes modificar las materias de tu carrera.");
        }

        // No se borra el historial: con calificaciones capturadas ya no se da de baja.
        if (await _context.Calificaciones.AnyAsync(c =>
                c.CursoId == inscripcion.CursoId &&
                c.EstudianteId == inscripcion.EstudianteId))
        {
            return Conflict(new
            {
                mensaje = "El alumno ya tiene calificaciones en esta materia; no se puede dar de baja."
            });
        }

        // Guardar los identificadores antes de eliminar.
        int estudianteId = inscripcion.EstudianteId;
        int cursoId = inscripcion.CursoId;

        // Iniciar una transaccion.
        await using var transaccion =
            await _context.Database.BeginTransactionAsync();

        // Eliminar la inscripcion y la materia del horario del alumno.
        _context.Inscripciones.Remove(inscripcion);
        _context.BloquesHorario.RemoveRange(
            _context.BloquesHorario.Where(b => b.EstudianteId == estudianteId && b.CursoId == cursoId));

        // Registrar la actividad de cancelacion.
        _auditoria.Registrar(
            CategoriaLog.Inscripcion,
            "InscripcionCancelada",
            $"Se dio de baja al estudiante {estudianteId} del curso {cursoId}.",
            usuarioAfectadoId: estudianteId);

        // Guardar ambos cambios en SQLite.
        await _context.SaveChangesAsync();

        // Confirmar la transaccion.
        await transaccion.CommitAsync();

        return Ok(new
        {
            mensaje = "El alumno ha sido dado de baja de la materia exitosamente."
        });
    }

    }
}