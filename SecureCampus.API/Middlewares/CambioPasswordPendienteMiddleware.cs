namespace SecureCampus.API.Middlewares
{
    // Un usuario con contraseña temporal solo puede cambiarla o cerrar sesion.
    // La marca la coloca la validacion del token (Program.cs).
    public class CambioPasswordPendienteMiddleware
    {
        public const string Marca = "DebeCambiarPassword";

        private static readonly string[] RutasPermitidas =
        {
            "/api/auth/cambiar-password",
            "/api/auth/logout"
        };

        private readonly RequestDelegate _next;

        public CambioPasswordPendienteMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            bool pendiente = context.Items.TryGetValue(Marca, out var valor) && valor is true;
            string ruta = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

            if (pendiente && !RutasPermitidas.Contains(ruta))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    mensaje = "Debes cambiar tu contrasena temporal antes de continuar."
                });
                return;
            }

            await _next(context);
        }
    }
}
