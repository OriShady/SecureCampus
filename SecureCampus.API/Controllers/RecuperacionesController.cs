using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Solicitudes de recuperacion de acceso que el administrador atiende.
    // Se atienden restableciendo la contraseña (UsuariosController) o se descartan.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class RecuperacionesController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;

        public RecuperacionesController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // GET: api/Recuperaciones?estado=0
        // Primero las pendientes y despues las mas recientes.
        [HttpGet]
        public async Task<ActionResult<List<RecuperacionDTO>>> Listar([FromQuery] EstadoRecuperacion? estado)
        {
            var consulta = _context.RecuperacionesAcceso.AsNoTracking();

            if (estado.HasValue)
            {
                consulta = consulta.Where(r => r.Estado == estado);
            }

            var lista = await consulta
                .OrderBy(r => r.Estado == EstadoRecuperacion.Pendiente ? 0 : 1)
                .ThenByDescending(r => r.FechaSolicitud)
                .Take(200)
                .Select(r => new RecuperacionDTO
                {
                    Id = r.Id,
                    UsuarioId = r.UsuarioId,
                    NumeroControl = r.Usuario!.NumeroControl,
                    Nombre = r.Usuario.Nombre + " " + r.Usuario.ApellidoPaterno + " " + r.Usuario.ApellidoMaterno,
                    Rol = r.Usuario.Rol,
                    UsuarioActivo = r.Usuario.Activo,
                    FechaSolicitud = r.FechaSolicitud,
                    Estado = r.Estado,
                    AtendidaPorNombre = r.AtendidaPor == null ? null : r.AtendidaPor.Nombre + " " + r.AtendidaPor.ApellidoPaterno,
                    FechaAtencion = r.FechaAtencion,
                    Comentario = r.Comentario
                })
                .ToListAsync();

            foreach (var r in lista)
            {
                r.Nombre = r.Nombre.Trim();
                r.FechaSolicitud = DateTime.SpecifyKind(r.FechaSolicitud, DateTimeKind.Utc);
                if (r.FechaAtencion.HasValue)
                {
                    r.FechaAtencion = DateTime.SpecifyKind(r.FechaAtencion.Value, DateTimeKind.Utc);
                }
            }

            return lista;
        }

        // PUT: api/Recuperaciones/5/descartar
        // Por ejemplo, si el titular no reconoce la solicitud.
        [HttpPut("{id}/descartar")]
        public async Task<IActionResult> Descartar(int id, DescartarRecuperacionDTO datos)
        {
            var recuperacion = await _context.RecuperacionesAcceso.FindAsync(id);

            if (recuperacion == null)
            {
                return NotFound(new { mensaje = "La solicitud no existe." });
            }

            if (recuperacion.Estado != EstadoRecuperacion.Pendiente)
            {
                return Conflict(new { mensaje = "La solicitud ya fue atendida." });
            }

            var motivo = datos.Motivo.Trim();
            recuperacion.Estado = EstadoRecuperacion.Descartada;
            recuperacion.AtendidaPorId = UsuarioActualId;
            recuperacion.FechaAtencion = DateTime.UtcNow;
            recuperacion.Comentario = motivo;

            _auditoria.Registrar(
                CategoriaLog.Acceso,
                "RecuperacionDescartada",
                $"Se descarto la solicitud de recuperacion {id}. Motivo: {motivo}",
                usuarioAfectadoId: recuperacion.UsuarioId);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Solicitud descartada." });
        }
    }
}
