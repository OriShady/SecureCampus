using SecureCampus.API.Services;

namespace SecureCampus.API.Middlewares
{
    // Registra en la bitacora cada intento de acceso denegado (403)
    // de un usuario autenticado: rol insuficiente o datos de otro usuario.
    public class AuditoriaAccesoMiddleware
    {
        private readonly RequestDelegate _next;

        public AuditoriaAccesoMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, AuditoriaService auditoria)
        {
            await _next(context);

            if (context.Response.StatusCode == StatusCodes.Status403Forbidden &&
                context.User.Identity?.IsAuthenticated == true)
            {
                await auditoria.RegistrarYGuardarAsync(
                    CategoriaLog.Seguridad,
                    "AccesoDenegado",
                    $"Intento sin permiso: {context.Request.Method} {context.Request.Path}");
            }
        }
    }
}
