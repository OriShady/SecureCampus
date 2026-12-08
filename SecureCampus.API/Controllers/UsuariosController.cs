using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.DTOs;
using SecureCampus.API.Models;
using SecureCampus.API.Services;

namespace SecureCampus.API.Controllers
{
    // Administracion de cuentas: consulta, registro y operaciones condicionadas.
    // Solo el administrador tiene acceso.
    //
    // Operaciones condicionadas (restablecer contraseña, desbloquear, dar de baja
    // y reactivar): el admin debe volver a escribir su contraseña y un motivo.
    // Tres contraseñas incorrectas bloquean su cuenta, igual que en el login.
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolAdministrador)]
    public class UsuariosController : ApiBaseController
    {
        private readonly SecureCampusContext _context;
        private readonly RegistroUsuarioService _registro;
        private readonly CuentaService _cuentas;
        private readonly PasswordService _passwordService;
        private readonly AuditoriaService _auditoria;

        public UsuariosController(
            SecureCampusContext context,
            RegistroUsuarioService registro,
            CuentaService cuentas,
            PasswordService passwordService,
            AuditoriaService auditoria)
        {
            _context = context;
            _registro = registro;
            _cuentas = cuentas;
            _passwordService = passwordService;
            _auditoria = auditoria;
        }

        // Obtiene todos los usuarios registrados con el estado de su cuenta.
        // Nunca devuelve la contraseña.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UsuarioResumenDTO>>> GetUsuarios()
        {
            var ahora = DateTime.UtcNow;

            var usuarios = await _context.Usuarios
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
                    Rol = u.Rol,
                    Activo = u.Activo,
                    Bloqueado = u.BloqueadoHasta != null && u.BloqueadoHasta > ahora,
                    BloqueadoHasta = u.BloqueadoHasta,
                    IntentosFallidos = u.IntentosFallidos,
                    DebeCambiarPassword = u.DebeCambiarPassword
                })
                .ToListAsync();

            // Se marcan como UTC para que el navegador las muestre en hora local.
            foreach (var u in usuarios.Where(u => u.BloqueadoHasta.HasValue))
            {
                u.BloqueadoHasta = DateTime.SpecifyKind(u.BloqueadoHasta!.Value, DateTimeKind.Utc);
            }

            return usuarios;
        }

        // Registra un nuevo usuario de cualquier rol.
        // El numero de control y el correo los genera el sistema y
        // se crea el perfil que corresponde al rol.
        [HttpPost]
        public async Task<IActionResult> PostUsuario(RegistroUsuarioDTO datos)
        {
            try
            {
                var usuario = await _registro.RegistrarAsync(datos);
                return StatusCode(201, RegistroUsuarioService.Respuesta(usuario));
            }
            catch (RegistroUsuarioException ex)
            {
                return StatusCode(ex.StatusCode, new { mensaje = ex.Message });
            }
        }

        // POST: api/Usuarios/5/restablecer-password
        // Genera una contraseña temporal (se muestra una sola vez) que el
        // usuario debe cambiar al iniciar sesion. Tambien quita el bloqueo
        // y atiende sus solicitudes de recuperacion pendientes.
        [HttpPost("{id}/restablecer-password")]
        public async Task<IActionResult> RestablecerPassword(int id, OperacionCondicionadaDTO datos)
        {
            var (usuario, error) = await ObtenerOtraCuentaAsync(id);
            if (error != null) return error;

            var errorConfirmacion = await ConfirmarAsync(datos, $"restablecer la contrasena de {usuario!.NumeroControl}");
            if (errorConfirmacion != null) return errorConfirmacion;

            string temporal = CuentaService.GenerarPasswordTemporal();

            usuario.Password = _passwordService.GenerarHash(usuario, temporal);
            usuario.DebeCambiarPassword = true;
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;

            var motivo = datos.Motivo.Trim();
            var pendientes = await _context.RecuperacionesAcceso
                .Where(r => r.UsuarioId == id && r.Estado == EstadoRecuperacion.Pendiente)
                .ToListAsync();

            foreach (var recuperacion in pendientes)
            {
                recuperacion.Estado = EstadoRecuperacion.Atendida;
                recuperacion.AtendidaPorId = UsuarioActualId;
                recuperacion.FechaAtencion = DateTime.UtcNow;
                recuperacion.Comentario = motivo;
            }

            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "PasswordRestablecida",
                $"Se genero una contrasena temporal para {usuario.NumeroControl}. Motivo: {motivo}",
                usuarioAfectadoId: usuario.Id);

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Contrasena temporal generada. Entregala al usuario; no se volvera a mostrar.",
                usuario.NumeroControl,
                usuario.Correo,
                passwordTemporal = temporal,
                solicitudesAtendidas = pendientes.Count
            });
        }

        // POST: api/Usuarios/5/desbloquear
        // Quita el bloqueo por intentos fallidos antes de que venzan los 15 minutos.
        [HttpPost("{id}/desbloquear")]
        public async Task<IActionResult> Desbloquear(int id, OperacionCondicionadaDTO datos)
        {
            var (usuario, error) = await ObtenerOtraCuentaAsync(id);
            if (error != null) return error;

            if (usuario!.BloqueadoHasta == null || usuario.BloqueadoHasta <= DateTime.UtcNow)
            {
                return Conflict(new { mensaje = "La cuenta no esta bloqueada." });
            }

            var errorConfirmacion = await ConfirmarAsync(datos, $"desbloquear a {usuario.NumeroControl}");
            if (errorConfirmacion != null) return errorConfirmacion;

            usuario.BloqueadoHasta = null;
            usuario.IntentosFallidos = 0;

            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "CuentaDesbloqueadaPorAdmin",
                $"Se desbloqueo la cuenta {usuario.NumeroControl}. Motivo: {datos.Motivo.Trim()}",
                usuarioAfectadoId: usuario.Id);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Cuenta desbloqueada." });
        }

        // POST: api/Usuarios/5/baja
        // Desactiva la cuenta: no puede iniciar sesion y sus sesiones abiertas dejan de valer.
        [HttpPost("{id}/baja")]
        public async Task<IActionResult> DarDeBaja(int id, OperacionCondicionadaDTO datos)
        {
            var (usuario, error) = await ObtenerOtraCuentaAsync(id);
            if (error != null) return error;

            if (!usuario!.Activo)
            {
                return Conflict(new { mensaje = "La cuenta ya esta dada de baja." });
            }

            var impedimento = await _cuentas.ImpedimentoParaBajaAsync(usuario, UsuarioActualId);
            if (impedimento != null)
            {
                return Conflict(new { mensaje = impedimento });
            }

            var errorConfirmacion = await ConfirmarAsync(datos, $"dar de baja a {usuario.NumeroControl}");
            if (errorConfirmacion != null) return errorConfirmacion;

            usuario.Activo = false;

            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "CuentaDadaDeBaja",
                $"Se dio de baja la cuenta {usuario.NumeroControl}. Motivo: {datos.Motivo.Trim()}",
                usuarioAfectadoId: usuario.Id);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Cuenta dada de baja." });
        }

        // POST: api/Usuarios/5/reactivar
        [HttpPost("{id}/reactivar")]
        public async Task<IActionResult> Reactivar(int id, OperacionCondicionadaDTO datos)
        {
            var (usuario, error) = await ObtenerOtraCuentaAsync(id);
            if (error != null) return error;

            if (usuario!.Activo)
            {
                return Conflict(new { mensaje = "La cuenta ya esta activa." });
            }

            var errorConfirmacion = await ConfirmarAsync(datos, $"reactivar a {usuario.NumeroControl}");
            if (errorConfirmacion != null) return errorConfirmacion;

            usuario.Activo = true;

            _auditoria.Registrar(
                CategoriaLog.Usuario,
                "CuentaReactivada",
                $"Se reactivo la cuenta {usuario.NumeroControl}. Motivo: {datos.Motivo.Trim()}",
                usuarioAfectadoId: usuario.Id);

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Cuenta reactivada." });
        }

        // La cuenta debe existir y no ser la del propio administrador
        // (su contraseña la cambia desde su perfil).
        private async Task<(Usuario? Usuario, IActionResult? Error)> ObtenerOtraCuentaAsync(int id)
        {
            if (EsUsuarioActual(id))
            {
                return (null, Conflict(new { mensaje = "Esta operacion no aplica a tu propia cuenta." }));
            }

            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                return (null, NotFound(new { mensaje = "El usuario no existe." }));
            }

            return (usuario, null);
        }

        // Confirma la operacion con la contraseña del administrador.
        private async Task<IActionResult?> ConfirmarAsync(OperacionCondicionadaDTO datos, string operacion)
        {
            var (resultado, mensaje) = await _cuentas.ConfirmarAsync(UsuarioActualId, datos.PasswordAdmin, operacion);

            return resultado switch
            {
                ResultadoConfirmacion.Correcta => null,
                ResultadoConfirmacion.Bloqueada => StatusCode(423, new { mensaje }),
                _ => BadRequest(new { mensaje })
            };
        }
    }
}
