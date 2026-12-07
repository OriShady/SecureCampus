
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Gestiona las operaciones relacionadas con los usuarios.
    // Solo el administrador puede consultar o registrar usuarios.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class UsuariosController : ApiBaseController
    {
        // Contexto de la base de datos.
        private readonly SecureCampusContext _context;

        // Servicio para generar el hash de contraseñas.
        private readonly PasswordService _passwordService;

        // Bitacora de movimientos.
        private readonly AuditoriaService _auditoria;

        // Genera numeros de control y correos institucionales.
        private readonly IdentificadorService _identificadores;

        // Inicializa el controlador.
        public UsuariosController(
            SecureCampusContext context,
            PasswordService passwordService,
            AuditoriaService auditoria,
            IdentificadorService identificadores)
        {
            _context = context;
            _passwordService = passwordService;
            _auditoria = auditoria;
            _identificadores = identificadores;
        }

        // Obtiene todos los usuarios registrados.
        // Nunca devuelve la contraseña ni los datos de bloqueo.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UsuarioResumenDTO>>> GetUsuarios()
        {
            return await _context.Usuarios
                .AsNoTracking()
                .OrderBy(u => u.NumeroControl)
                .Select(u => new UsuarioResumenDTO
                {
                    Id = u.Id,
                    NumeroControl = u.NumeroControl,
                    Nombre = u.Nombre,
                    ApellidoPaterno = u.ApellidoPaterno,
                    ApellidoMaterno = u.ApellidoMaterno,
                    Correo = u.Correo,
                    Telefono = u.Telefono,
                    Rol = u.Rol
                })
                .ToListAsync();
        }

        // Registra un nuevo usuario y guarda la actividad.
        // El numero de control y el correo los genera el sistema; para
        // estudiantes, profesores y jefes tambien se crea su perfil.
        [HttpPost]
        public async Task<IActionResult> PostUsuario(
            RegistroUsuarioDTO datos)
        {
            // Datos requeridos segun el rol.
            string? claveCarrera = null;

            if (datos.Rol == RolUsuario.Estudiante)
            {
                if (datos.CarreraId == null)
                {
                    return BadRequest(new { mensaje = "Selecciona la carrera del estudiante." });
                }

                claveCarrera = await _context.Carreras
                    .Where(c => c.Id == datos.CarreraId)
                    .Select(c => c.Clave)
                    .FirstOrDefaultAsync();

                if (claveCarrera == null)
                {
                    return BadRequest(new { mensaje = "La carrera seleccionada no existe." });
                }
            }

            if ((datos.Rol == RolUsuario.Profesor || datos.Rol == RolUsuario.JefeCarrera) &&
                datos.DepartamentoId != null &&
                !await _context.Departamentos.AnyAsync(d => d.Id == datos.DepartamentoId))
            {
                return BadRequest(new { mensaje = "El departamento seleccionado no existe." });
            }

            // Jefe de carrera: la carrera que coordina (opcional) debe existir y estar libre.
            if (datos.Rol == RolUsuario.JefeCarrera && datos.CarreraId != null)
            {
                if (datos.DepartamentoId == null)
                {
                    return BadRequest(new { mensaje = "Selecciona el departamento del jefe de carrera." });
                }

                if (!await _context.Carreras.AnyAsync(c => c.Id == datos.CarreraId))
                {
                    return BadRequest(new { mensaje = "La carrera seleccionada no existe." });
                }

                if (await _context.PerfilesJefes.AnyAsync(p => p.CarreraId == datos.CarreraId))
                {
                    return Conflict(new { mensaje = "Esa carrera ya tiene un jefe asignado." });
                }
            }

            // Genera el identificador y el correo institucional.
            string numeroControl;

            try
            {
                numeroControl = await _identificadores.GenerarAsync(datos.Rol, claveCarrera);
            }
            catch (IdentificadorException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }

            var usuario = new Usuario
            {
                NumeroControl = numeroControl,
                Nombre = datos.Nombre.Trim(),
                ApellidoPaterno = datos.ApellidoPaterno.Trim(),
                ApellidoMaterno = datos.ApellidoMaterno.Trim(),
                Correo = IdentificadorService.CorreoPara(numeroControl),
                Telefono = datos.Telefono.Trim(),
                Rol = datos.Rol
            };

            // Guarda solo el hash de la contraseña.
            usuario.Password = _passwordService.GenerarHash(
                usuario, datos.Password);

            // Inicia una transaccion para guardar usuario, perfil y log.
            await using var transaccion =
                await _context.Database.BeginTransactionAsync();

            // Registra el nuevo usuario.
            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            // Crea el perfil correspondiente al rol.
            switch (datos.Rol)
            {
                case RolUsuario.Estudiante:
                    _context.PerfilesEstudiantes.Add(new PerfilEstudiante
                    {
                        NumeroControl = numeroControl,
                        SemestreActual = 1,
                        EstadoAcademico = EstadoAcademico.Activo,
                        CarreraId = datos.CarreraId!.Value,
                        UsuarioId = usuario.Id
                    });
                    break;

                case RolUsuario.Profesor when datos.DepartamentoId != null:
                    _context.PerfilesProfesores.Add(new PerfilProfesor
                    {
                        NumeroEmpleado = numeroControl,
                        DepartamentoId = datos.DepartamentoId.Value,
                        UsuarioId = usuario.Id
                    });
                    break;

                case RolUsuario.JefeCarrera when datos.DepartamentoId != null:
                    _context.PerfilesJefes.Add(new PerfilJefe
                    {
                        NumeroEmpleado = numeroControl,
                        FechaNombramiento = DateTime.UtcNow,
                        DepartamentoId = datos.DepartamentoId.Value,
                        CarreraId = datos.CarreraId,
                        UsuarioId = usuario.Id
                    });
                    break;

                case RolUsuario.Administrador:
                    _context.PerfilesAdministradores.Add(new PerfilAdministrador
                    {
                        NumeroEmpleado = numeroControl,
                        NivelAcceso = "Completo",
                        UsuarioId = usuario.Id
                    });
                    break;
            }

            // Registra el movimiento con el ID del usuario creado.
            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "UsuarioRegistrado",
                $"Se registro a {numeroControl} ({usuario.Correo}) con rol {usuario.Rol}.",
                usuarioAfectadoId: usuario.Id);

            await _context.SaveChangesAsync();

            // Confirma todos los registros.
            await transaccion.CommitAsync();

            // Devuelve el resultado del registro sin contraseña.
            return StatusCode(201, new
            {
                mensaje = "Usuario registrado correctamente.",
                usuario.Id,
                usuario.NumeroControl,
                usuario.Nombre,
                usuario.Correo,
                usuario.Rol
            });
        }

    }
}
