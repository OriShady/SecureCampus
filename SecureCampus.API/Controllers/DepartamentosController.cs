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
    public class DepartamentosController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Inicializa el contexto
        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        public DepartamentosController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        /// Configura la peticion GET
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Departamento>>> GetDepartamentos()
        {
            return await _context.Departamentos
                .OrderBy(d => d.Nombre)
                .ToListAsync();
        }

        /// Configura la peticion POST
        [Authorize(Roles = RolAdministrador)]
        [HttpPost]
        public async Task<ActionResult<Departamento>> PostDepartamento(Departamento departamento)
        {
            // El identificador lo asigna la base de datos.
            departamento.Id = 0;
            departamento.Nombre = departamento.Nombre.Trim();

            var departamentoExistente = await _context.Departamentos
                .AnyAsync(d => d.Nombre.ToLower() == departamento.Nombre.ToLower());
            if (departamentoExistente)
            {
                return Conflict(new { mensaje = "Ya existe un departamento con ese nombre." });
            }

            _context.Departamentos.Add(departamento);
            await _context.SaveChangesAsync();

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Catalogo,
                "DepartamentoCreado",
                $"Se creo el departamento {departamento.Id} \"{departamento.Nombre}\".");

            return CreatedAtAction(nameof(GetDepartamentos), new { id = departamento.Id }, departamento);
        }
    }
}