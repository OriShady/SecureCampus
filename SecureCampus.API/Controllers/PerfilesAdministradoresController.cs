using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class PerfilesAdministradoresController : ApiBaseController
    {
        // Permite acceder a la base de datos.
        private readonly SecureCampusContext _context;

        // Recibe la conexión a la base de datos.
        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        public PerfilesAdministradoresController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // GET: api/PerfilesAdministradores
        // Obtiene todos los perfiles de administradores.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PerfilAdministrador>>> GetPerfiles()
        {
            return await _context.PerfilesAdministradores.ToListAsync();
        }

        // POST: api/PerfilesAdministradores
        // Registra un nuevo perfil de administrador.
        [HttpPost]
        public async Task<ActionResult<PerfilAdministrador>> PostPerfil(
            PerfilAdministrador perfil)
        {
            // El numero de empleado es el mismo identificador del usuario.
            var numeroControl = await _context.Usuarios
                .Where(u => u.Id == perfil.UsuarioId)
                .Select(u => u.NumeroControl)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(numeroControl))
            {
                perfil.NumeroEmpleado = numeroControl;
            }

            _context.PerfilesAdministradores.Add(perfil);

            _auditoria.Registrar(
                CategoriaLog.Perfil,
                "PerfilAdministradorCreado",
                $"Se creo el perfil de administrador con numero de empleado {perfil.NumeroEmpleado}.",
                usuarioAfectadoId: perfil.UsuarioId);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetPerfiles),
                new { id = perfil.Id },
                perfil
            );
        }
    }
}