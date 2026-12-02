using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WellRoute.API;
using WellRoute.Arquitecture.Auditoria;
using WellRoute.Arquitecture.Auth;
using WellRoute.Arquitecture.Destinos;
using WellRoute.Arquitecture.Favoritos;
using WellRoute.Arquitecture.Roles;
using WellRoute.Arquitecture.Security;
using WellRoute.Arquitecture.Usuarios;
using WellRoute.DataAccess.Context;
using Microsoft.AspNetCore.Authorization;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using WellRoute.Arquitecture.Paises;
using WellRoute.Arquitecture.Noticias;

var builder = WebApplication.CreateBuilder(args);



// Agregar DbContext
var connectionString = builder.Configuration.GetConnectionString("WellRouteConnection");
builder.Services.AddDbContext<WellRouteDbContext>(options =>
	options.UseSqlServer(connectionString));

builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.Seccion));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Seccion));

builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Gestión de usuarios y roles (issue #6)
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IRolService, RolService>();

// Destinos (portada y gestión)
builder.Services.AddScoped<IDestinoService, DestinoService>();
builder.Services.AddScoped<IFavoritoService, FavoritoService>();

// Historial de accesos y bitácora (issue #7)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IContextoSolicitud, ContextoSolicitud>();
builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();

var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();

if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
{
	throw new InvalidOperationException("Falta la clave Jwt:Key en user-secrets o es demasiado corta (mínimo 32 caracteres).");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.MapInboundClaims = false;
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidIssuer = jwt.Issuer,
			ValidateAudience = true,
			ValidAudience = jwt.Audience,
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
			ValidateLifetime = true,
			ClockSkew = TimeSpan.Zero,
			NameClaimType = "name",
			RoleClaimType = "role"
		};
	});

builder.Services.AddAuthorization(opciones =>
	{
		opciones.DefaultPolicy = new AuthorizationPolicyBuilder()
			.RequireAuthenticatedUser()
			.RequireClaim(ClaimNombres.DebeCambiarContrasena, "false")
			.Build();

		opciones.AddPolicy("CambioContrasenaTemporal", politica => politica
			.RequireAuthenticatedUser()
			.RequireClaim(ClaimNombres.DebeCambiarContrasena, "true"));
	});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configuración de REST Countries.
builder.Services.Configure<RestCountriesOptions>(
    builder.Configuration.GetSection(RestCountriesOptions.Seccion));

// Caché compartida por las instancias del cliente.
builder.Services.AddMemoryCache();

// Cliente HTTP dedicado al proveedor externo.
builder.Services.AddHttpClient<IPaisService, RestCountriesClient>(
    (servicios, cliente) =>
    {
        var configuracion = servicios
            .GetRequiredService<IOptions<RestCountriesOptions>>()
            .Value;

        var direccion = configuracion.BaseUrl.TrimEnd('/') + "/";

        if (!Uri.TryCreate(
                direccion,
                UriKind.Absolute,
                out var baseUrl) ||
            baseUrl.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "RestCountries:BaseUrl debe ser una dirección HTTPS válida.");
        }

        cliente.BaseAddress = baseUrl;

        cliente.Timeout = TimeSpan.FromSeconds(
            Math.Clamp(configuracion.TimeoutSegundos, 1, 10));

        cliente.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));

        if (!string.IsNullOrWhiteSpace(configuracion.ApiKey))
        {
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    configuracion.ApiKey.Trim());
        }
    });

// Noticias del destino: NewsData.io y The Guardian.
builder.Services.Configure<NewsDataOptions>(
    builder.Configuration.GetSection(NewsDataOptions.Seccion));

builder.Services.Configure<GuardianOptions>(
    builder.Configuration.GetSection(GuardianOptions.Seccion));

builder.Services.AddHttpClient<NewsDataClient>(
    (servicios, cliente) =>
    {
        var configuracion = servicios
            .GetRequiredService<IOptions<NewsDataOptions>>()
            .Value;

        ConfigurarClienteNoticias(
            cliente,
            configuracion.BaseUrl,
            configuracion.TimeoutSegundos,
            "NewsData:BaseUrl");
    });

builder.Services.AddHttpClient<GuardianClient>(
    (servicios, cliente) =>
    {
        var configuracion = servicios
            .GetRequiredService<IOptions<GuardianOptions>>()
            .Value;

        ConfigurarClienteNoticias(
            cliente,
            configuracion.BaseUrl,
            configuracion.TimeoutSegundos,
            "Guardian:BaseUrl");
    });

// Cada cliente se registra como proveedor; el servicio consulta a todos.
builder.Services.AddTransient<INoticiaProveedor>(
    servicios => servicios.GetRequiredService<NewsDataClient>());

builder.Services.AddTransient<INoticiaProveedor>(
    servicios => servicios.GetRequiredService<GuardianClient>());

builder.Services.AddScoped<INoticiaService, NoticiasService>();

static void ConfigurarClienteNoticias(
    HttpClient cliente,
    string baseUrl,
    int timeoutSegundos,
    string nombreConfiguracion)
{
    var direccion = baseUrl.TrimEnd('/') + "/";

    if (!Uri.TryCreate(direccion, UriKind.Absolute, out var url) ||
        url.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException(
            $"{nombreConfiguracion} debe ser una dirección HTTPS válida.");
    }

    cliente.BaseAddress = url;
    cliente.Timeout = TimeSpan.FromSeconds(Math.Clamp(timeoutSegundos, 1, 10));
    cliente.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
	await DevSeeder.SembrarAsync(app.Services);
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();