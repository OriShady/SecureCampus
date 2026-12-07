using System.Security.Claims;
using SecureCampus.API.Data;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    // Categorias usadas en el historial de actividades.
    public static class CategoriaLog
    {
        public const string Acceso = "Acceso";
        public const string Seguridad = "Seguridad";
        public const string Usuario = "Usuario";
        public const string Perfil = "Perfil";
        public const string Catalogo = "Catalogo";
        public const string Curso = "Curso";
        public const string Inscripcion = "Inscripcion";
        public const string Calificacion = "Calificacion";
        public const string Documento = "Documento";
        public const string Solicitud = "Solicitud";
    }

    // Registra en la bitacora los movimientos de cada actor.
    // El actor y la IP se obtienen de la peticion actual (token JWT),
    // por lo que los controladores no pueden falsificarlos.
    public class AuditoriaService
    {
        private readonly SecureCampusContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditoriaService(
            SecureCampusContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        // Agrega el registro al contexto sin guardarlo.
        // Se guarda junto con la operacion en el mismo SaveChanges,
        // de modo que si la operacion falla, tampoco queda el log.
        public void Registrar(
            string categoria,
            string accion,
            string descripcion,
            int? usuarioAfectadoId = null,
            int? usuarioId = null)
        {
            _context.LogsActividad.Add(new LogActividad
            {
                Fecha = DateTime.UtcNow,
                Categoria = categoria,
                Accion = accion,
                Descripcion = Recortar(descripcion, 500),
                UsuarioId = usuarioId ?? ObtenerUsuarioActualId(),
                UsuarioAfectadoId = usuarioAfectadoId,
                DireccionIp = ObtenerDireccionIp()
            });
        }

        // Registra y guarda de inmediato.
        // Se usa para eventos que no modifican otros datos, como descargas.
        public async Task RegistrarYGuardarAsync(
            string categoria,
            string accion,
            string descripcion,
            int? usuarioAfectadoId = null,
            int? usuarioId = null)
        {
            Registrar(categoria, accion, descripcion, usuarioAfectadoId, usuarioId);
            await _context.SaveChangesAsync();
        }

        // Obtiene el usuario autenticado desde el token, si existe.
        private int? ObtenerUsuarioActualId()
        {
            var valor = _httpContextAccessor.HttpContext?.User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(valor, out int id) ? id : null;
        }

        // Obtiene la IP de origen de la peticion.
        private string? ObtenerDireccionIp()
        {
            var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;

            if (ip == null)
            {
                return null;
            }

            if (ip.IsIPv4MappedToIPv6)
            {
                ip = ip.MapToIPv4();
            }

            return ip.ToString();
        }

        private static string Recortar(string texto, int maximo)
        {
            return texto.Length <= maximo ? texto : texto[..maximo];
        }
    }
}
