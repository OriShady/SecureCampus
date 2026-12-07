using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    // Centraliza el manejo seguro de contraseñas.
    // Utiliza PBKDF2 con sal aleatoria (PasswordHasher de ASP.NET Core).
    public class PasswordService
    {
        private readonly IPasswordHasher<Usuario> _hasher;

        public PasswordService(IPasswordHasher<Usuario> hasher)
        {
            _hasher = hasher;
        }

        // Genera el hash que se guardara en la base de datos.
        public string GenerarHash(Usuario usuario, string password)
        {
            return _hasher.HashPassword(usuario, password);
        }

        // Compara la contraseña ingresada contra el hash guardado.
        // Devuelve si es correcta y si conviene volver a generar el hash
        // (por ejemplo, cuando cambian los parametros del algoritmo).
        public (bool Valida, bool RequiereRehash) Verificar(
            Usuario usuario, string password)
        {
            if (!EsHash(usuario.Password))
            {
                return (false, false);
            }

            var resultado = _hasher.VerifyHashedPassword(
                usuario, usuario.Password, password);

            return resultado switch
            {
                PasswordVerificationResult.Success => (true, false),
                PasswordVerificationResult.SuccessRehashNeeded => (true, true),
                _ => (false, false)
            };
        }

        // Indica si el valor guardado ya tiene formato de hash
        // de ASP.NET Core Identity (version 2 o version 3).
        public static bool EsHash(string valor)
        {
            if (string.IsNullOrEmpty(valor))
            {
                return false;
            }

            var bytes = new byte[valor.Length];

            if (!Convert.TryFromBase64String(valor, bytes, out int longitud))
            {
                return false;
            }

            // V2: marcador 0x00 y 49 bytes. V3: marcador 0x01 con encabezado.
            return (bytes[0] == 0x00 && longitud == 49) ||
                   (bytes[0] == 0x01 && longitud >= 61);
        }

        // Convierte a hash las contraseñas que sigan guardadas en texto plano.
        // Se ejecuta al iniciar la API para proteger datos existentes,
        // como los cargados con el script de demostracion.
        public async Task<int> MigrarPasswordsEnTextoPlanoAsync(
            SecureCampusContext context)
        {
            var usuarios = await context.Usuarios.ToListAsync();
            int convertidas = 0;

            foreach (var usuario in usuarios)
            {
                if (EsHash(usuario.Password))
                {
                    continue;
                }

                usuario.Password = GenerarHash(usuario, usuario.Password);
                convertidas++;
            }

            if (convertidas > 0)
            {
                context.LogsActividad.Add(new LogActividad
                {
                    Fecha = DateTime.UtcNow,
                    Categoria = "Seguridad",
                    Accion = "PasswordsProtegidas",
                    Descripcion =
                        $"Se convirtieron {convertidas} contraseñas en texto plano a hash."
                });

                await context.SaveChangesAsync();
            }

            return convertidas;
        }
    }
}
