using Microsoft.EntityFrameworkCore;
using SecureCampus.API.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using SecureCampus.API.Services;
using Microsoft.OpenApi;
using QuestPDF.Infrastructure;


var builder = WebApplication.CreateBuilder(args);


// Configura QuestPDF para generar documentos academicos.
// Community debe utilizarse solamente si se cumplen sus condiciones de licencia.
QuestPDF.Settings.License = LicenseType.Community;


// Establece la conexion a SQLite utilizando la cadena de configuracion
builder.Services.AddDbContext<SecureCampusContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Agrega el servicio de CORS al contenedor de dependencias
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Agrega el soporte para controladores
builder.Services.AddControllers();


// Registra el servicio encargado de generar tokens JWT.
builder.Services.AddScoped<JwtService>();

// Registra el hash de contraseñas (PBKDF2 con sal aleatoria).
builder.Services.AddScoped<
    Microsoft.AspNetCore.Identity.IPasswordHasher<SecureCampus.API.Models.Usuario>,
    Microsoft.AspNetCore.Identity.PasswordHasher<SecureCampus.API.Models.Usuario>>();
builder.Services.AddScoped<PasswordService>();

// Registra la bitacora de auditoria; necesita la peticion actual
// para conocer al actor (token) y su IP.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditoriaService>();

// Genera numeros de control y correos institucionales.
builder.Services.AddScoped<IdentificadorService>();
builder.Services.AddScoped<RegistroUsuarioService>();
builder.Services.AddScoped<CuentaService>();
builder.Services.AddScoped<HistorialAcademicoService>();


// Obtener la configuracion JWT.
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "No se encontro la clave JWT.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "No se encontro el emisor JWT.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "No se encontro la audiencia JWT.");

// Configurar la validacion de los tokens.
builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),

            ClockSkew = TimeSpan.Zero
        };

        // Una cuenta dada de baja deja de tener acceso de inmediato,
        // aunque su token todavia no haya expirado. Si su contraseña es
        // temporal, se marca la peticion para exigir el cambio.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async contexto =>
            {
                var valor = contexto.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var db = contexto.HttpContext.RequestServices.GetRequiredService<SecureCampusContext>();

                var cuenta = int.TryParse(valor, out int usuarioId)
                    ? await db.Usuarios
                        .Where(u => u.Id == usuarioId)
                        .Select(u => new { u.Activo, u.DebeCambiarPassword })
                        .FirstOrDefaultAsync()
                    : null;

                if (cuenta == null || !cuenta.Activo)
                {
                    contexto.Fail("La cuenta fue dada de baja.");
                    return;
                }

                if (cuenta.DebeCambiarPassword)
                {
                    contexto.HttpContext.Items[SecureCampus.API.Middlewares.CambioPasswordPendienteMiddleware.Marca] = true;
                }
            }
        };
    });

// Habilitar las politicas de autorizacion.
// Por defecto todo endpoint exige un token valido; solo los marcados
// con [AllowAnonymous] (como el login) quedan abiertos.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Agrega los servicios necesarios para Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    // Configura el esquema de autenticacion JWT.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Introduce el token JWT.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    // Indica que los endpoints protegidos utilizan JWT.
    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});



var app = builder.Build();


// Protege las contraseñas que aun esten guardadas en texto plano.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<SecureCampusContext>();
    var passwordService = scope.ServiceProvider.GetRequiredService<PasswordService>();

    int convertidas = await passwordService.MigrarPasswordsEnTextoPlanoAsync(context);

    if (convertidas > 0)
    {
        app.Logger.LogWarning(
            "Se convirtieron {Cantidad} contraseñas en texto plano a hash.",
            convertidas);
    }

    // Asigna numero de control y correo @securecampus.mx a quien no los tenga.
    var identificadores = scope.ServiceProvider.GetRequiredService<IdentificadorService>();

    foreach (var asignacion in await identificadores.AsignarFaltantesAsync())
    {
        app.Logger.LogWarning("Identificador: {Asignacion}", asignacion);
    }
}


// Habilita Swagger en el entorno de desarrollo
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


// Registra el componente de manejo de errores
app.UseMiddleware<SecureCampus.API.Middlewares.ErrorHandlerMiddleware>();

// Habilita el middleware de CORS utilizando la politica definida
app.UseCors("PermitirFrontend");

// Verifica la identidad del usuario.
app.UseAuthentication();

// Registra en la bitacora los accesos denegados (403).
app.UseMiddleware<SecureCampus.API.Middlewares.AuditoriaAccesoMiddleware>();

// Con contraseña temporal solo se permite cambiarla o cerrar sesion.
app.UseMiddleware<SecureCampus.API.Middlewares.CambioPasswordPendienteMiddleware>();

// Comprueba los permisos de acceso.
app.UseAuthorization();

// Mapea las rutas de los controladores
app.MapControllers();

// Inicia la ejecucion de la aplicacion
app.Run();