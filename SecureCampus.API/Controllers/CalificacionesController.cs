using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    /// Define la ruta de acceso al controlador
    [Route("api/[controller]")]
    [ApiController]
    public class CalificacionesController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Bitacora de movimientos
        private readonly AuditoriaService _auditoria;

        /// Inicializa el contexto
        public CalificacionesController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        /// Configura la peticion GET
        /// Lista todas las calificaciones; solo para el administrador.
        [Authorize(Roles = RolAdministrador)]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Calificacion>>> GetCalificaciones()
        {
            // Retorna el registro de la base de datos
            return await _context.Calificaciones.ToListAsync();
        }

        /// Configura la peticion POST
        /// Solo el profesor titular del curso puede capturar calificaciones.
        [Authorize(Roles = RolProfesor)]
        [HttpPost]
        public async Task<ActionResult<Calificacion>> PostCalificacion(Calificacion calificacion)
        {
            // El identificador lo asigna la base de datos.
            calificacion.Id = 0;

            // Busca el curso al que pertenece la calificacion.
            var curso = await _context.Cursos.FindAsync(calificacion.CursoId);

            // Verifica que el curso exista.
            if (curso == null)
            {
                return NotFound(new { mensaje = "El curso no existe." });
            }

            // Verifica que el curso pertenezca al profesor autenticado.
            if (curso.ProfesorId != UsuarioActualId)
            {
                return Prohibido("Solo puedes registrar calificaciones en tus propios grupos.");
            }

            // Comprueba que el parcial corresponda a los configurados.
            if (calificacion.NumeroParcial < 1 ||
                calificacion.NumeroParcial > curso.CantidadParciales)
            {
                return BadRequest(new
                {
                    mensaje = $"El curso permite parciales del 1 al {curso.CantidadParciales}."
                });
            }

            // Evita registrar dos calificaciones para el mismo parcial.
            bool existeCalificacion = await _context.Calificaciones.AnyAsync(c =>
                c.EstudianteId == calificacion.EstudianteId &&
                c.CursoId == calificacion.CursoId &&
                c.NumeroParcial == calificacion.NumeroParcial);

            if (existeCalificacion)
            {
                return Conflict(new
                {
                    mensaje = "Este estudiante ya tiene una calificacion registrada para ese parcial."
                });
            }
            
            // Comprueba que el estudiante curse la materia este semestre;
            // las de semestres anteriores ya estan cerradas.
            bool estaInscrito = await _context.Inscripciones.Vigentes(_context).AnyAsync(i =>
                i.EstudianteId == calificacion.EstudianteId &&
                i.CursoId == calificacion.CursoId);

            if (!estaInscrito)
            {
                return BadRequest(new
                {
                    mensaje = "El estudiante no esta cursando esta materia en el semestre actual."
                });
            }

            // Guarda la calificacion parcial junto con su registro de auditoria.
            calificacion.FechaActualizacion = DateTime.UtcNow;
            _context.Calificaciones.Add(calificacion);

            _auditoria.Registrar(
                CategoriaLog.Calificacion,
                "CalificacionRegistrada",
                $"Parcial {calificacion.NumeroParcial} de \"{curso.Nombre}\": {calificacion.Valor}.",
                usuarioAfectadoId: calificacion.EstudianteId);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCalificaciones),
                new { id = calificacion.Id },
                calificacion);
        }

        
        // Permite corregir el valor de una calificacion parcial.
        // Solo el profesor titular del curso puede corregirla.
        [Authorize(Roles = RolProfesor)]
        [HttpPut("{id}")]
        public async Task<IActionResult> PutCalificacion(
            int id, [FromBody] int nuevoValor)
        {
            // Busca la calificacion registrada.
            var calificacion = await _context.Calificaciones.FindAsync(id);

            if (calificacion == null)
            {
                return NotFound(new
                {
                    mensaje = "La calificacion no existe."
                });
            }

            // Verifica que el curso pertenezca al profesor autenticado.
            bool esTitular = await _context.Cursos.AnyAsync(c =>
                c.Id == calificacion.CursoId &&
                c.ProfesorId == UsuarioActualId);

            if (!esTitular)
            {
                return Prohibido("Solo puedes corregir calificaciones de tus propios grupos.");
            }

            // Las calificaciones de semestres anteriores ya estan cerradas.
            bool vigente = await _context.Inscripciones.Vigentes(_context).AnyAsync(i =>
                i.EstudianteId == calificacion.EstudianteId &&
                i.CursoId == calificacion.CursoId);

            if (!vigente)
            {
                return Conflict(new
                {
                    mensaje = "La calificacion pertenece a un semestre cerrado; ya no se puede corregir."
                });
            }

            // Valida que la nueva calificacion este entre 1 y 100.
            if (nuevoValor < 1 || nuevoValor > 100)
            {
                return BadRequest(new
                {
                    mensaje = "La calificacion debe estar entre 1 y 100."
                });
            }

            // Actualiza solamente el valor y conserva el anterior en la bitacora.
            int valorAnterior = calificacion.Valor;
            calificacion.Valor = nuevoValor;
            calificacion.FechaActualizacion = DateTime.UtcNow;

            _auditoria.Registrar(
                CategoriaLog.Calificacion,
                "CalificacionCorregida",
                $"Parcial {calificacion.NumeroParcial} del curso {calificacion.CursoId}: " +
                $"{valorAnterior} -> {nuevoValor}.",
                usuarioAfectadoId: calificacion.EstudianteId);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Calificacion actualizada correctamente.",
                calificacion.Id,
                calificacion.EstudianteId,
                calificacion.CursoId,
                calificacion.NumeroParcial,
                calificacion.Valor
            });
        }

        /// Recupera el historial de calificaciones asociado a un estudiante especifico.
        /// El estudiante solo ve las suyas; el profesor solo las de sus grupos.
        [Authorize(Roles = RolEstudiante + "," + RolProfesor + "," + RolAdministrador)]
        [HttpGet("estudiante/{estudianteId}")]
        public async Task<ActionResult<IEnumerable<Calificacion>>> GetCalificacionesPorEstudiante(int estudianteId)
        {
            if (EsRol(RolUsuario.Estudiante) && !EsUsuarioActual(estudianteId))
            {
                return Prohibido("Solo puedes consultar tus propias calificaciones.");
            }

            var consulta = _context.Calificaciones
                .Where(c => c.EstudianteId == estudianteId);

            // El profesor solo ve las calificaciones de los cursos que imparte.
            if (EsRol(RolUsuario.Profesor))
            {
                int profesorId = UsuarioActualId;
                consulta = consulta.Where(c =>
                    _context.Cursos.Any(curso =>
                        curso.Id == c.CursoId &&
                        curso.ProfesorId == profesorId));
            }

            return await consulta.ToListAsync();
        }

        
        // Calcula la calificacion final de un estudiante en un curso.
        [Authorize(Roles = RolEstudiante + "," + RolProfesor + "," + RolAdministrador)]
        [HttpGet("promedio/estudiante/{estudianteId}/curso/{cursoId}")]
        public async Task<IActionResult> GetPromedioCurso(int estudianteId, int cursoId)
        {
            if (EsRol(RolUsuario.Estudiante) && !EsUsuarioActual(estudianteId))
            {
                return Prohibido("Solo puedes consultar tus propias calificaciones.");
            }

            // Busca el curso.
            var curso = await _context.Cursos.FindAsync(cursoId);

            if (curso == null)
            {
                return NotFound(new { mensaje = "El curso no existe." });
            }

            if (EsRol(RolUsuario.Profesor) && curso.ProfesorId != UsuarioActualId)
            {
                return Prohibido("Solo puedes consultar promedios de tus propios grupos.");
            }

            // Obtiene las calificaciones parciales del estudiante.
            var calificaciones = await _context.Calificaciones
                .Where(c => c.EstudianteId == estudianteId &&
                            c.CursoId == cursoId)
                .ToListAsync();

            // Comprueba que todos los parciales esten registrados.
            if (calificaciones.Count != curso.CantidadParciales)
            {
                return Ok(new
                {
                    mensaje = "Aun faltan parciales por registrar.",
                    parcialesRegistrados = calificaciones.Count,
                    totalParciales = curso.CantidadParciales,
                    promedioFinal = (int?)null
                });
            }

            // Calcula y redondea el promedio al entero mas cercano.
            decimal promedio = calificaciones.Average(c => (decimal)c.Valor);
            int promedioFinal = (int)Math.Round(
                promedio, 0, MidpointRounding.AwayFromZero);

            return Ok(new
            {
                estudianteId,
                cursoId,
                parcialesRegistrados = calificaciones.Count,
                totalParciales = curso.CantidadParciales,
                promedioFinal
            });
        }

    
        // Calcula el promedio general de un estudiante.
        [Authorize(Roles = RolEstudiante + "," + RolAdministrador)]
        [HttpGet("promedio-general/estudiante/{estudianteId}")]
        public async Task<IActionResult> GetPromedioGeneral(int estudianteId)
        {
            if (EsRol(RolUsuario.Estudiante) && !EsUsuarioActual(estudianteId))
            {
                return Prohibido("Solo puedes consultar tu propio promedio.");
            }

            // Obtiene las calificaciones y la cantidad de parciales
            // configurada para cada curso.
            var calificaciones = await (
                from c in _context.Calificaciones
                join curso in _context.Cursos on c.CursoId equals curso.Id
                where c.EstudianteId == estudianteId
                select new
                {
                    c.CursoId,
                    curso.CantidadParciales,
                    c.Valor
                }
            ).ToListAsync();

            // Agrupa las calificaciones por curso.
            var promediosCursos = calificaciones
                .GroupBy(c => c.CursoId)
                .Where(grupo =>
                    grupo.Count() == grupo.First().CantidadParciales)
                .Select(grupo =>
                    (int)Math.Round(
                        grupo.Average(c => (decimal)c.Valor),
                        0,
                        MidpointRounding.AwayFromZero))
                .ToList();

            // Comprueba que exista al menos un curso terminado.
            if (!promediosCursos.Any())
            {
                return Ok(new
                {
                    mensaje = "El estudiante aun no tiene cursos con todos sus parciales registrados.",
                    promedioGeneral = (decimal?)null
                });
            }

            // Calcula el promedio general con dos decimales.
            decimal promedioGeneral = Math.Round(
                promediosCursos.Average(c => (decimal)c),
                2,
                MidpointRounding.AwayFromZero);

            return Ok(new
            {
                estudianteId,
                cursosCompletados = promediosCursos.Count,
                promedioGeneral
            });
        }

        /// Calificaciones de las materias de la carrera del jefe autenticado.
        [Authorize(Roles = RolJefeCarrera)]
        [HttpGet("carrera")]
        public async Task<ActionResult<IEnumerable<ReporteCalificacionDTO>>> GetCalificacionesDeMiCarrera()
        {
            int? carreraId = await CarreraDelJefeAsync(_context);
            if (carreraId == null) return SinCarreraAsignada();

            var reporte = await (
                from calificacion in _context.Calificaciones
                join curso in _context.Cursos on calificacion.CursoId equals curso.Id
                join estudiante in _context.Usuarios on calificacion.EstudianteId equals estudiante.Id
                where curso.CarreraId == carreraId
                orderby curso.Nombre, estudiante.ApellidoPaterno, estudiante.ApellidoMaterno, estudiante.Nombre, calificacion.NumeroParcial
                select new ReporteCalificacionDTO
                {
                    CalificacionId = calificacion.Id,
                    CursoId = curso.Id,
                    Curso = curso.Nombre,
                    NumeroParcial = calificacion.NumeroParcial,
                    EstudianteId = estudiante.Id,
                    NumeroControl = estudiante.NumeroControl,
                    Estudiante = estudiante.Nombre + " " + estudiante.ApellidoPaterno + " " + estudiante.ApellidoMaterno,
                    Valor = calificacion.Valor
                })
                .ToListAsync();

            return Ok(reporte);
        }
    }
}