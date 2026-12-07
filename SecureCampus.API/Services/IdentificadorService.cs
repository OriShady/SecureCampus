using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    // Error de negocio al generar un identificador (por ejemplo, prefijo agotado).
    public class IdentificadorException : Exception
    {
        public IdentificadorException(string mensaje) : base(mensaje) { }
    }

    // Genera los identificadores (numeros de control) y los correos institucionales.
    //
    // Formato:
    //   Administrador     -> admin
    //   Jefe de carrera   -> JEF + 28 + 2 digitos aleatorios (JEF2847)
    //   Profesor          -> PRF + 28 + 2 digitos aleatorios (PRF2803)
    //   Estudiante        -> clave de su carrera + 28 + 2 digitos (SIS2815, IND2890, QUI2822)
    //
    // El correo se deriva del identificador: sis2815@securecampus.mx
    public class IdentificadorService
    {
        public const string Dominio = "securecampus.mx";
        public const string Generacion = "28";
        public const string IdentificadorAdministrador = "admin";
        public const string PrefijoJefe = "JEF";
        public const string PrefijoProfesor = "PRF";

        private readonly SecureCampusContext _context;
        private readonly AuditoriaService _auditoria;

        public IdentificadorService(
            SecureCampusContext context,
            AuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // Correo institucional a partir del identificador.
        public static string CorreoPara(string numeroControl)
        {
            return $"{numeroControl.ToLowerInvariant()}@{Dominio}";
        }

        // Genera un identificador libre para el rol indicado.
        // Para estudiantes se requiere la clave de su carrera.
        // "reservados" evita repetir numeros asignados en el mismo lote antes de guardar.
        public async Task<string> GenerarAsync(
            RolUsuario rol,
            string? claveCarrera = null,
            ISet<string>? reservados = null)
        {
            if (rol == RolUsuario.Administrador)
            {
                bool existe = await _context.Usuarios.AnyAsync(u =>
                    u.NumeroControl == IdentificadorAdministrador);

                if (existe || reservados?.Contains(IdentificadorAdministrador) == true)
                {
                    throw new IdentificadorException("Solo puede existir un administrador (admin).");
                }

                return IdentificadorAdministrador;
            }

            string prefijo = rol switch
            {
                RolUsuario.JefeCarrera => PrefijoJefe,
                RolUsuario.Profesor => PrefijoProfesor,
                RolUsuario.Estudiante => string.IsNullOrWhiteSpace(claveCarrera)
                    ? throw new IdentificadorException("El estudiante necesita una carrera para generar su numero de control.")
                    : claveCarrera.Trim().ToUpperInvariant(),
                _ => throw new IdentificadorException("Rol no valido.")
            };

            string inicio = prefijo + Generacion;

            var usados = await _context.Usuarios
                .Where(u => u.NumeroControl != null && u.NumeroControl.StartsWith(inicio))
                .Select(u => u.NumeroControl!)
                .ToListAsync();

            var ocupados = new HashSet<string>(usados, StringComparer.OrdinalIgnoreCase);
            if (reservados != null)
            {
                ocupados.UnionWith(reservados);
            }

            // Solo hay 100 combinaciones por prefijo (00 a 99).
            var disponibles = Enumerable.Range(0, 100)
                .Select(n => inicio + n.ToString("00"))
                .Where(numero => !ocupados.Contains(numero))
                .ToList();

            if (disponibles.Count == 0)
            {
                throw new IdentificadorException(
                    $"Ya no hay numeros de control disponibles con el prefijo {inicio} (maximo 100).");
            }

            return disponibles[Random.Shared.Next(disponibles.Count)];
        }

        // Asigna identificador y correo institucional a los usuarios que aun no lo tienen
        // y sincroniza el identificador en sus perfiles. Se ejecuta al iniciar la API,
        // por lo que cubre datos existentes y los cargados con el script de demostracion.
        public async Task<List<string>> AsignarFaltantesAsync()
        {
            var asignaciones = new List<string>();
            var reservados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var pendientes = await _context.Usuarios
                .Where(u => u.NumeroControl == null || u.NumeroControl == "")
                .OrderBy(u => u.Id)
                .ToListAsync();

            // Clave de carrera de cada estudiante segun su perfil academico.
            var clavesPorEstudiante = await (
                from perfil in _context.PerfilesEstudiantes
                join carrera in _context.Carreras on perfil.CarreraId equals carrera.Id
                select new { perfil.UsuarioId, carrera.Clave })
                .ToDictionaryAsync(x => x.UsuarioId, x => x.Clave);

            int administradoresExtra = 1;

            foreach (var usuario in pendientes)
            {
                string? numero;

                if (usuario.Rol == RolUsuario.Administrador)
                {
                    // Datos anteriores pueden traer mas de un administrador:
                    // el primero recibe "admin" y los demas admin2, admin3...
                    bool adminLibre =
                        !reservados.Contains(IdentificadorAdministrador) &&
                        !await _context.Usuarios.AnyAsync(u => u.NumeroControl == IdentificadorAdministrador);

                    numero = adminLibre
                        ? IdentificadorAdministrador
                        : IdentificadorAdministrador + (++administradoresExtra);
                }
                else if (usuario.Rol == RolUsuario.Estudiante)
                {
                    if (!clavesPorEstudiante.TryGetValue(usuario.Id, out var clave) ||
                        string.IsNullOrWhiteSpace(clave))
                    {
                        asignaciones.Add(
                            $"Usuario {usuario.Id} ({usuario.Correo}) sin perfil academico: no se pudo asignar numero de control.");
                        continue;
                    }

                    numero = await GenerarAsync(usuario.Rol, clave, reservados);
                }
                else
                {
                    numero = await GenerarAsync(usuario.Rol, null, reservados);
                }

                reservados.Add(numero);

                string correoAnterior = usuario.Correo;
                usuario.NumeroControl = numero;
                usuario.Correo = CorreoPara(numero);

                _auditoria.Registrar(
                    CategoriaLog.Usuario,
                    "IdentificadorAsignado",
                    $"Se asigno el numero de control {numero} y el correo {usuario.Correo} " +
                    $"(correo anterior: {correoAnterior}).",
                    usuarioAfectadoId: usuario.Id);

                asignaciones.Add($"Usuario {usuario.Id}: {numero} -> {usuario.Correo}");
            }

            await _context.SaveChangesAsync();

            await SincronizarPerfilesAsync();

            return asignaciones;
        }

        // Copia el identificador del usuario a sus perfiles para que
        // kardex, constancia y listados muestren siempre el mismo dato.
        private async Task SincronizarPerfilesAsync()
        {
            var numeros = await _context.Usuarios
                .Where(u => u.NumeroControl != null)
                .ToDictionaryAsync(u => u.Id, u => u.NumeroControl!);

            foreach (var perfil in await _context.PerfilesEstudiantes.ToListAsync())
            {
                if (numeros.TryGetValue(perfil.UsuarioId, out var numero) && perfil.NumeroControl != numero)
                {
                    perfil.NumeroControl = numero;
                }
            }

            foreach (var perfil in await _context.PerfilesProfesores.ToListAsync())
            {
                if (numeros.TryGetValue(perfil.UsuarioId, out var numero) && perfil.NumeroEmpleado != numero)
                {
                    perfil.NumeroEmpleado = numero;
                }
            }

            foreach (var perfil in await _context.PerfilesJefes.ToListAsync())
            {
                if (numeros.TryGetValue(perfil.UsuarioId, out var numero) && perfil.NumeroEmpleado != numero)
                {
                    perfil.NumeroEmpleado = numero;
                }
            }

            foreach (var perfil in await _context.PerfilesAdministradores.ToListAsync())
            {
                if (numeros.TryGetValue(perfil.UsuarioId, out var numero) && perfil.NumeroEmpleado != numero)
                {
                    perfil.NumeroEmpleado = numero;
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}
