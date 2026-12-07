
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;

namespace SecureCampus.API.Controllers
{
    // Consulta de la bitacora de auditoria.
    // Solo pueden acceder administradores autenticados.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = nameof(RolUsuario.Administrador))]
    public class LogsActividadController : ControllerBase
    {
        private const int TamanoPorDefecto = 50;
        private const int TamanoMaximo = 200;

        private readonly SecureCampusContext _context;

        public LogsActividadController(SecureCampusContext context)
        {
            _context = context;
        }

        // GET: api/LogsActividad
        // Consulta el historial con filtros opcionales y paginacion.
        // Las fechas se reciben con zona horaria (ISO 8601) y se comparan en UTC.
        [HttpGet]
        public async Task<ActionResult<PaginaLogsDTO>> GetLogs(
            [FromQuery] string? categoria,
            [FromQuery] string? accion,
            [FromQuery] int? usuarioId,
            [FromQuery] int? usuarioAfectadoId,
            [FromQuery] RolUsuario? rol,
            [FromQuery] DateTimeOffset? desde,
            [FromQuery] DateTimeOffset? hasta,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = TamanoPorDefecto)
        {
            pagina = Math.Max(pagina, 1);
            tamano = Math.Clamp(tamano, 1, TamanoMaximo);

            var consulta = _context.LogsActividad.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(categoria))
            {
                consulta = consulta.Where(l => l.Categoria == categoria);
            }

            if (!string.IsNullOrWhiteSpace(accion))
            {
                consulta = consulta.Where(l => l.Accion == accion);
            }

            // Movimientos realizados por un actor especifico.
            if (usuarioId.HasValue)
            {
                consulta = consulta.Where(l => l.UsuarioId == usuarioId);
            }

            // Movimientos que afectaron a un usuario especifico.
            if (usuarioAfectadoId.HasValue)
            {
                consulta = consulta.Where(l => l.UsuarioAfectadoId == usuarioAfectadoId);
            }

            // Movimientos realizados por actores de un rol.
            if (rol.HasValue)
            {
                consulta = consulta.Where(l =>
                    _context.Usuarios.Any(u => u.Id == l.UsuarioId && u.Rol == rol));
            }

            if (desde.HasValue)
            {
                var desdeUtc = desde.Value.UtcDateTime;
                consulta = consulta.Where(l => l.Fecha >= desdeUtc);
            }

            if (hasta.HasValue)
            {
                var hastaUtc = hasta.Value.UtcDateTime;
                consulta = consulta.Where(l => l.Fecha <= hastaUtc);
            }

            int total = await consulta.CountAsync();

            var registros = await consulta
                .OrderByDescending(l => l.Fecha)
                .ThenByDescending(l => l.Id)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(l => new LogActividadDTO
                {
                    Id = l.Id,
                    Fecha = l.Fecha,
                    Categoria = l.Categoria,
                    Accion = l.Accion,
                    Descripcion = l.Descripcion,
                    UsuarioId = l.UsuarioId,
                    UsuarioNombre = _context.Usuarios
                        .Where(u => u.Id == l.UsuarioId)
                        .Select(u => u.Nombre + " " + u.ApellidoPaterno)
                        .FirstOrDefault(),
                    UsuarioNumeroControl = _context.Usuarios
                        .Where(u => u.Id == l.UsuarioId)
                        .Select(u => u.NumeroControl)
                        .FirstOrDefault(),
                    UsuarioRol = _context.Usuarios
                        .Where(u => u.Id == l.UsuarioId)
                        .Select(u => (RolUsuario?)u.Rol)
                        .FirstOrDefault(),
                    UsuarioAfectadoId = l.UsuarioAfectadoId,
                    UsuarioAfectadoNombre = _context.Usuarios
                        .Where(u => u.Id == l.UsuarioAfectadoId)
                        .Select(u => u.Nombre + " " + u.ApellidoPaterno)
                        .FirstOrDefault(),
                    UsuarioAfectadoNumeroControl = _context.Usuarios
                        .Where(u => u.Id == l.UsuarioAfectadoId)
                        .Select(u => u.NumeroControl)
                        .FirstOrDefault(),
                    DireccionIp = l.DireccionIp
                })
                .ToListAsync();

            // Las fechas se guardan en UTC; se marcan asi para que el
            // navegador las convierta a la hora local al mostrarlas.
            foreach (var registro in registros)
            {
                registro.Fecha = DateTime.SpecifyKind(registro.Fecha, DateTimeKind.Utc);
            }

            return Ok(new PaginaLogsDTO
            {
                Total = total,
                Pagina = pagina,
                Tamano = tamano,
                Registros = registros
            });
        }
    }
}
