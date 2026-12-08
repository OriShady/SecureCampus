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
    // Indica el comportamiento de la clase
    [ApiController] 
    public class CarrerasController : ApiBaseController
    {
        /// Almacena la referencia al contexto
        private readonly SecureCampusContext _context;

        /// Inicializa el contexto
        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        public CarrerasController(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        /// Configura la peticion GET
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Carrera>>> GetCarreras()
        {
            // Retorna el registro de la base de datos
            return await _context.Carreras.ToListAsync();
        }

        /// Configura la peticion POST
        [Authorize(Roles = RolAdministrador)]
        [HttpPost]
        public async Task<ActionResult<Carrera>> PostCarrera(Carrera carrera)
        {
            // El identificador lo asigna la base de datos.
            carrera.Id = 0;
            carrera.Nombre = carrera.Nombre.Trim();

            // La clave forma el numero de control de sus alumnos; no se puede repetir.
            if (await _context.Carreras.AnyAsync(c => c.Clave == carrera.Clave))
            {
                return Conflict(new { mensaje = $"Ya existe una carrera con la clave {carrera.Clave}." });
            }

            // Agrega la entidad al contexto
            _context.Carreras.Add(carrera);
            // Aplica la transaccion en la base de datos
            await _context.SaveChangesAsync();

            await _auditoria.RegistrarYGuardarAsync(
                CategoriaLog.Catalogo,
                "CarreraCreada",
                $"Se creo la carrera {carrera.Id} \"{carrera.Nombre}\".");

            // Retorna el estado de creacion
            return CreatedAtAction(nameof(GetCarreras), new { id = carrera.Id }, carrera);
        }

        // PUT: api/Carreras/5/creditos-plan
        // Registra o corrige el total de creditos del plan de estudios.
        [Authorize(Roles = RolAdministrador)]
        [HttpPut("{id}/creditos-plan")]
        public async Task<ActionResult<Carrera>> PutCreditosPlan(int id, CreditosPlanDTO datos)
        {
            var carrera = await _context.Carreras.FindAsync(id);

            if (carrera == null)
            {
                return NotFound(new { mensaje = "La carrera no existe." });
            }

            if (carrera.CreditosPlan != datos.CreditosPlan)
            {
                _auditoria.Registrar(
                    CategoriaLog.Catalogo,
                    "CreditosPlanActualizados",
                    $"Carrera {carrera.Clave}: creditos del plan {carrera.CreditosPlan?.ToString() ?? "(sin registrar)"} -> {datos.CreditosPlan}.");

                carrera.CreditosPlan = datos.CreditosPlan;
                await _context.SaveChangesAsync();
            }

            return carrera;
        }
    }
}