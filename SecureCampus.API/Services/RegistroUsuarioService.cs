using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    // Error de negocio al registrar un usuario; el controlador lo
    // convierte en una respuesta HTTP con el mensaje.
    public class RegistroUsuarioException : Exception
    {
        public int StatusCode { get; }

        public RegistroUsuarioException(int statusCode, string mensaje)
            : base(mensaje)
        {
            StatusCode = statusCode;
        }
    }

    // Registra usuarios con su numero de control, correo institucional,
    // contraseña con hash y el perfil que corresponde a su rol.
    // Lo usan el administrador (cualquier rol) y el jefe de carrera
    // (profesores y alumnos de su carrera).
    public class RegistroUsuarioService
    {
        private readonly SecureCampusContext _context;
        private readonly PasswordService _passwordService;
        private readonly AuditoriaService _auditoria;
        private readonly IdentificadorService _identificadores;

        public RegistroUsuarioService(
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

        // Valida los datos del rol, crea la cuenta y su perfil en una transaccion.
        public async Task<Usuario> RegistrarAsync(RegistroUsuarioDTO datos)
        {
            string? claveCarrera = null;

            switch (datos.Rol)
            {
                case RolUsuario.Estudiante:
                    if (datos.CarreraId == null)
                    {
                        throw new RegistroUsuarioException(400, "Selecciona la carrera del estudiante.");
                    }

                    claveCarrera = await _context.Carreras
                        .Where(c => c.Id == datos.CarreraId)
                        .Select(c => c.Clave)
                        .FirstOrDefaultAsync()
                        ?? throw new RegistroUsuarioException(400, "La carrera seleccionada no existe.");
                    break;

                case RolUsuario.Profesor:
                    if (datos.DepartamentoId == null)
                    {
                        throw new RegistroUsuarioException(400, "Selecciona el departamento del profesor.");
                    }

                    if (!await _context.Departamentos.AnyAsync(d => d.Id == datos.DepartamentoId))
                    {
                        throw new RegistroUsuarioException(400, "El departamento seleccionado no existe.");
                    }
                    break;

                case RolUsuario.JefeCarrera:
                    if (datos.CarreraId == null)
                    {
                        throw new RegistroUsuarioException(400, "Selecciona la carrera que coordinara el jefe.");
                    }

                    if (!await _context.Carreras.AnyAsync(c => c.Id == datos.CarreraId))
                    {
                        throw new RegistroUsuarioException(400, "La carrera seleccionada no existe.");
                    }

                    if (await _context.PerfilesJefes.AnyAsync(p => p.CarreraId == datos.CarreraId))
                    {
                        throw new RegistroUsuarioException(409, "Esa carrera ya tiene un jefe asignado.");
                    }
                    break;
            }

            // Genera el identificador y el correo institucional.
            string numeroControl;

            try
            {
                numeroControl = await _identificadores.GenerarAsync(datos.Rol, claveCarrera);
            }
            catch (IdentificadorException ex)
            {
                throw new RegistroUsuarioException(409, ex.Message);
            }

            var usuario = new Usuario
            {
                NumeroControl = numeroControl,
                Nombre = datos.Nombre.Trim(),
                ApellidoPaterno = datos.ApellidoPaterno.Trim(),
                ApellidoMaterno = datos.ApellidoMaterno.Trim(),
                Correo = IdentificadorService.CorreoPara(numeroControl),
                Telefono = datos.Telefono.Trim(),
                Rol = datos.Rol,
                Activo = true
            };

            // Guarda solo el hash de la contraseña.
            usuario.Password = _passwordService.GenerarHash(usuario, datos.Password);

            await using var transaccion = await _context.Database.BeginTransactionAsync();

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

                case RolUsuario.Profesor:
                    _context.PerfilesProfesores.Add(new PerfilProfesor
                    {
                        NumeroEmpleado = numeroControl,
                        DepartamentoId = datos.DepartamentoId!.Value,
                        UsuarioId = usuario.Id
                    });
                    break;

                case RolUsuario.JefeCarrera:
                    _context.PerfilesJefes.Add(new PerfilJefe
                    {
                        NumeroEmpleado = numeroControl,
                        FechaNombramiento = DateTime.UtcNow,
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

            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "UsuarioRegistrado",
                $"Se registro a {numeroControl} ({usuario.Correo}) con rol {usuario.Rol}.",
                usuarioAfectadoId: usuario.Id);

            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            return usuario;
        }

        // Respuesta comun del registro (sin contraseña).
        public static object Respuesta(Usuario usuario) => new
        {
            mensaje = "Usuario registrado correctamente.",
            usuario.Id,
            usuario.NumeroControl,
            usuario.Nombre,
            usuario.Correo,
            usuario.Rol
        };
    }
}
