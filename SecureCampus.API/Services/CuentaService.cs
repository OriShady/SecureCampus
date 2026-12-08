using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    public enum ResultadoConfirmacion
    {
        Correcta,
        Incorrecta,
        Bloqueada
    }

    // Reglas sobre el estado de las cuentas: confirmacion con contraseña
    // de operaciones sensibles, condiciones para dar de baja y
    // generacion de contraseñas temporales.
    public class CuentaService
    {
        // Mismas reglas que el login: 3 intentos y 15 minutos de bloqueo.
        public const int IntentosMaximos = 3;
        public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

        // Sin caracteres que se confunden al dictarlos (0/O, 1/l/I).
        private const string AlfabetoTemporal = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";

        private readonly SecureCampusContext _context;
        private readonly PasswordService _passwordService;
        private readonly AuditoriaService _auditoria;

        public CuentaService(
            SecureCampusContext context,
            PasswordService passwordService,
            AuditoriaService auditoria)
        {
            _context = context;
            _passwordService = passwordService;
            _auditoria = auditoria;
        }

        // Verifica la contraseña del usuario autenticado antes de una operacion sensible.
        // Los fallos cuentan como intentos fallidos: al tercero la cuenta se bloquea,
        // igual que en el login, para impedir adivinarla con una sesion robada.
        public async Task<(ResultadoConfirmacion Resultado, string Mensaje)> ConfirmarAsync(
            int usuarioId, string password, string operacion)
        {
            var usuario = await _context.Usuarios.FirstAsync(u => u.Id == usuarioId);
            var ahora = DateTime.UtcNow;

            if (usuario.BloqueadoHasta > ahora)
            {
                return (ResultadoConfirmacion.Bloqueada,
                    "Tu cuenta esta bloqueada temporalmente por intentos fallidos. Intenta mas tarde.");
            }

            // El bloqueo anterior ya vencio.
            if (usuario.BloqueadoHasta != null)
            {
                usuario.BloqueadoHasta = null;
                usuario.IntentosFallidos = 0;
            }

            var (valida, requiereRehash) = _passwordService.Verificar(usuario, password);

            if (valida)
            {
                usuario.IntentosFallidos = 0;
                if (requiereRehash)
                {
                    usuario.Password = _passwordService.GenerarHash(usuario, password);
                }

                await _context.SaveChangesAsync();
                return (ResultadoConfirmacion.Correcta, string.Empty);
            }

            usuario.IntentosFallidos++;
            usuario.UltimoIntentoFallido = ahora;

            _auditoria.Registrar(
                CategoriaLog.Seguridad,
                "ConfirmacionFallida",
                $"Contrasena incorrecta al confirmar: {operacion}.",
                usuarioAfectadoId: usuario.Id);

            if (usuario.IntentosFallidos >= IntentosMaximos)
            {
                usuario.BloqueadoHasta = ahora.Add(DuracionBloqueo);

                _auditoria.Registrar(
                    CategoriaLog.Acceso,
                    "CuentaBloqueada",
                    $"Cuenta bloqueada por {IntentosMaximos} contrasenas incorrectas durante {DuracionBloqueo.TotalMinutes} minutos.",
                    usuarioAfectadoId: usuario.Id);

                await _context.SaveChangesAsync();
                return (ResultadoConfirmacion.Bloqueada,
                    $"Contrasena incorrecta. Tu cuenta quedo bloqueada {DuracionBloqueo.TotalMinutes} minutos.");
            }

            await _context.SaveChangesAsync();

            int restantes = IntentosMaximos - usuario.IntentosFallidos;
            return (ResultadoConfirmacion.Incorrecta,
                $"Contrasena incorrecta. Te quedan {restantes} intento(s) antes del bloqueo.");
        }

        // Motivo por el que una cuenta no puede darse de baja (null si se puede).
        public async Task<string?> ImpedimentoParaBajaAsync(Usuario usuario, int actorId)
        {
            if (usuario.Id == actorId)
            {
                return "No puedes dar de baja tu propia cuenta.";
            }

            switch (usuario.Rol)
            {
                case RolUsuario.Administrador:
                    return "La cuenta del administrador no se puede dar de baja.";

                case RolUsuario.Profesor:
                    int materias = await _context.Cursos.CountAsync(c => c.ProfesorId == usuario.Id);
                    if (materias > 0)
                    {
                        return $"El profesor tiene {materias} materia(s) asignada(s). Deben reasignarse antes de darlo de baja.";
                    }
                    break;

                case RolUsuario.JefeCarrera:
                    bool coordina = await _context.PerfilesJefes.AnyAsync(p =>
                        p.UsuarioId == usuario.Id && p.CarreraId != null);
                    if (coordina)
                    {
                        return "El jefe coordina una carrera. Quitale la carrera (o asignala a otro jefe) antes de darlo de baja.";
                    }
                    break;
            }

            return null;
        }

        // Contraseña temporal aleatoria de 10 caracteres con letras y numeros.
        public static string GenerarPasswordTemporal()
        {
            while (true)
            {
                var caracteres = new char[10];
                for (int i = 0; i < caracteres.Length; i++)
                {
                    caracteres[i] = AlfabetoTemporal[RandomNumberGenerator.GetInt32(AlfabetoTemporal.Length)];
                }

                var password = new string(caracteres);
                if (password.Any(char.IsDigit) && password.Any(char.IsUpper) && password.Any(char.IsLower))
                {
                    return password;
                }
            }
        }
    }
}
