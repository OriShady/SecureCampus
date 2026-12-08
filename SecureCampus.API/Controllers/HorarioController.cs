using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;

namespace SecureCampus.API.Controllers
{
    // Horario de clases que arma el propio estudiante con sus materias inscritas.
    // Es una herramienta personal: no se registra en auditoria.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolEstudiante)]
    public class HorarioController : ApiBaseController
    {
        // Bloques de una hora de lunes a viernes: de 07:00 a 15:00.
        public const int PrimeraHora = 7;
        public const int UltimaHora = 14;

        private readonly SecureCampusContext _context;

        public HorarioController(SecureCampusContext context)
        {
            _context = context;
        }

        // GET: api/Horario
        // Solo devuelve bloques de materias en las que sigue inscrito.
        [HttpGet]
        public async Task<ActionResult<HorarioDTO>> GetHorario()
        {
            int estudianteId = UsuarioActualId;

            var bloques = await _context.BloquesHorario
                .AsNoTracking()
                .Where(b => b.EstudianteId == estudianteId &&
                    _context.Inscripciones.Vigentes(_context).Any(i => i.EstudianteId == estudianteId && i.CursoId == b.CursoId))
                .OrderBy(b => b.Dia).ThenBy(b => b.Hora)
                .Select(b => new BloqueHorarioDTO { Dia = b.Dia, Hora = b.Hora, CursoId = b.CursoId })
                .ToListAsync();

            return new HorarioDTO
            {
                PrimeraHora = PrimeraHora,
                UltimaHora = UltimaHora,
                Bloques = bloques
            };
        }

        // PUT: api/Horario
        // Asigna una materia a un bloque, o lo libera si no se envia materia.
        [HttpPut]
        public async Task<IActionResult> AsignarBloque(AsignarBloqueDTO datos)
        {
            if (datos.Hora < PrimeraHora || datos.Hora > UltimaHora)
            {
                return BadRequest(new { mensaje = $"El horario va de las {PrimeraHora:00}:00 a las {UltimaHora + 1:00}:00." });
            }

            int estudianteId = UsuarioActualId;

            var bloque = await _context.BloquesHorario.FirstOrDefaultAsync(b =>
                b.EstudianteId == estudianteId && b.Dia == datos.Dia && b.Hora == datos.Hora);

            if (datos.CursoId == null)
            {
                if (bloque != null)
                {
                    _context.BloquesHorario.Remove(bloque);
                    await _context.SaveChangesAsync();
                }

                return Ok(new { mensaje = "Bloque liberado." });
            }

            bool inscrito = await _context.Inscripciones.Vigentes(_context).AnyAsync(i =>
                i.EstudianteId == estudianteId && i.CursoId == datos.CursoId);

            if (!inscrito)
            {
                return BadRequest(new { mensaje = "Solo puedes asignar materias en las que estas inscrito." });
            }

            if (bloque == null)
            {
                bloque = new BloqueHorario { EstudianteId = estudianteId, Dia = datos.Dia, Hora = datos.Hora };
                _context.BloquesHorario.Add(bloque);
            }

            bloque.CursoId = datos.CursoId.Value;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Dos clics simultaneos sobre el mismo bloque.
                return Conflict(new { mensaje = "El bloque cambio al mismo tiempo; recarga la pagina." });
            }

            return Ok(new BloqueHorarioDTO { Dia = bloque.Dia, Hora = bloque.Hora, CursoId = bloque.CursoId });
        }
    }
}
