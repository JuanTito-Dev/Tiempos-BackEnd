using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Services;
using Google.Apis.YouTube.v3;
using LosTiempos.Api.Configuration;
using LosTiempos.Api.Handler;
using LosTiempos.Api.Hubs;
using LosTiempos.Api.Middleware;
using LosTiempos.Api.Services;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.IServices;
using LosTiempos.Application.IServices.INoticiaServicios;
using LosTiempos.Application.IServices.IReelServicios;
using LosTiempos.Domain.Configuration;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Infrastructure.Data;
using LosTiempos.Infrastructure.Repositorio;
using LosTiempos.Infrastructure.Services;
using LosTiempos.Infrastructure.Services.ModelsServices;
using LosTiempos.Infrastructure.Services.ReelServicios;
using LosTiempos.Infrastructure.Services.ServicesWithOutInterface;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Facebook;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Quartz;
using OpenIddict.Validation.AspNetCore;
using Quartz;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// =====================================================================
// Lectura de la configuración (appsettings.json / user-secrets / env)
// =====================================================================

var identityLockout = builder.Configuration.GetSection(IdentityLockoutSettings.Section).Get<IdentityLockoutSettings>() ?? new IdentityLockoutSettings();
var cookieSettings = builder.Configuration.GetSection(CookieSettings.Section).Get<CookieSettings>() ?? new CookieSettings();
var openIddictSettings = builder.Configuration.GetSection(OpenIddictSettings.Section).Get<OpenIddictSettings>() ?? new OpenIddictSettings();
var chatSettings = builder.Configuration.GetSection(ChatSettings.Section).Get<ChatSettings>() ?? new ChatSettings();
var signalRSettings = builder.Configuration.GetSection(SignalRSettings.Section).Get<SignalRSettings>() ?? new SignalRSettings();
var serverSettings = builder.Configuration.GetSection(ServerSettings.Section).Get<ServerSettings>() ?? new ServerSettings();
var maintenanceSettings = builder.Configuration.GetSection(MaintenanceSettings.Section).Get<MaintenanceSettings>() ?? new MaintenanceSettings();

// Disponibles por inyección de dependencias como IOptions<T>
builder.Services.Configure<IdentityLockoutSettings>(builder.Configuration.GetSection(IdentityLockoutSettings.Section));
builder.Services.Configure<CookieSettings>(builder.Configuration.GetSection(CookieSettings.Section));
builder.Services.Configure<OpenIddictSettings>(builder.Configuration.GetSection(OpenIddictSettings.Section));
builder.Services.Configure<SeedSettings>(builder.Configuration.GetSection(SeedSettings.Section));
builder.Services.Configure<ChatSettings>(builder.Configuration.GetSection(ChatSettings.Section));
builder.Services.Configure<YouTubeSettings>(builder.Configuration.GetSection(YouTubeSettings.Secction));

builder.Services.AddControllers();

builder.Services.AddRazorPages();
builder.Services.AddHttpClient();

//Manejo de errores de los data anotations
builder.Services.Configure<ApiBehaviorOptions>(opt =>
{
    opt.InvalidModelStateResponseFactory = conext =>
    {

        var errores = conext.ModelState.Where(x => x.Value != null && x.Value.Errors.Count > 0)
        .ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray()
            );

        return new BadRequestObjectResult(new { errors = errores });
    };
});

// =====================================================================
// Quartz: limpieza diaria de tokens vencidos de OpenIddict
// (horario y zona horaria en "Maintenance")
// =====================================================================

var maintenanceTimeZone = ObtenerZonaHoraria(maintenanceSettings.TimeZone);

var openIddictJobKey = new JobKey("OpenIddictQuartzJob", "OpenIddict");
builder.Services.AddQuartz(options =>
{
    options.UseSimpleTypeLoader();
    options.UseInMemoryStore();

    // Registramos el Job nativo de OpenIddict
    options.AddJob<OpenIddictQuartzJob>(job => job.WithIdentity(openIddictJobKey));

    options.AddTrigger(trigger => trigger
        .WithIdentity("OpenIddictPruningTrigger", "OpenIddict")
        .ForJob(openIddictJobKey)
        .WithCronSchedule(maintenanceSettings.TokenCleanupCron, c => c.InTimeZone(maintenanceTimeZone)));
});

// Registrar el servicio alojado de Quartz para que procese los Jobs
builder.Services.AddQuartzHostedService(options =>
{
    options.WaitForJobsToComplete = true;
});

builder.Services.AddScoped<YouTubeService>(sp =>
{
    var settings = sp.GetRequiredService<IOptions<YouTubeSettings>>().Value;

    var TokenResponse = new TokenResponse
    {
        RefreshToken = settings.RefreshToken
    };

    var Flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
    {
        ClientSecrets = new ClientSecrets
        {
            ClientId = settings.Id_Client,
            ClientSecret = settings.Secret_Client
        },
        Scopes = new[] { YouTubeService.Scope.Youtube }
    });

    var credential = new UserCredential(Flow, "user", TokenResponse);

    return new YouTubeService(new BaseClientService.Initializer
    {
        HttpClientInitializer = credential,
        ApplicationName = settings.ApllicationName
    });

});

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseNpgsql(builder.Configuration["ConnectionStrings:DataBaseConnection"]);
    opt.UseOpenIddict();
});

// =====================================================================
// Autenticación (cookies configuradas en "Cookies")
// =====================================================================

builder.Services.AddDataProtection();

var authBuilder = builder.Services.AddAuthentication(opt =>
{
    opt.DefaultAuthenticateScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    opt.DefaultChallengeScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;

}).AddCookie(IdentityConstants.ApplicationScheme, opt =>
{
    opt.LoginPath = "/Account/Login";
    AplicarCookie(opt, cookieSettings.Login);
}).AddCookie(IdentityConstants.ExternalScheme, opt =>
{
    AplicarCookie(opt, cookieSettings.External);
});

// Google y Facebook solo se registran si sus claves están configuradas.
// Si faltan, la API funciona igual (solo se desactiva ese botón de login)
// en lugar de responder 500 a todas las peticiones.
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
var facebookAppId = builder.Configuration["Authentication:Facebook:AppId"];
var facebookAppSecret = builder.Configuration["Authentication:Facebook:AppSecret"];

var googleConfigurado = !string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret);
var facebookConfigurado = !string.IsNullOrWhiteSpace(facebookAppId) && !string.IsNullOrWhiteSpace(facebookAppSecret);

if (googleConfigurado) authBuilder.AddGoogle(GoogleDefaults.AuthenticationScheme, opt =>
{
    opt.ClientId = googleClientId!;
    opt.ClientSecret = googleClientSecret!;
    opt.SignInScheme = IdentityConstants.ExternalScheme;
    opt.CallbackPath = "/signin-google";
    opt.Scope.Add("profile");
    opt.Scope.Add("email");
    opt.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.GivenName, "given_name");
    opt.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.Surname, "family_name");
});

if (facebookConfigurado) authBuilder.AddFacebook(FacebookDefaults.AuthenticationScheme, opt =>
{
    opt.AppId = facebookAppId!;
    opt.AppSecret = facebookAppSecret!;
    opt.SignInScheme = IdentityConstants.ExternalScheme;
    opt.CallbackPath = "/signin-facebook";
    opt.Fields.Add("email");
    opt.Fields.Add("name");
    opt.Fields.Add("first_name");
    opt.Fields.Add("last_name");
    opt.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.GivenName, "first_name");
    opt.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.Surname, "last_name");
    opt.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.Email, "email");
});

// =====================================================================
// Identity (reglas de contraseña, usuario y bloqueo en "Identity")
// =====================================================================

builder.Services.AddIdentityCore<Usuario>(options =>
{
    // Enlaza Identity:Password, Identity:User, Identity:SignIn e
    // Identity:Lockout:MaxFailedAccessAttempts con IdentityOptions.
    builder.Configuration.GetSection("Identity").Bind(options);

    options.Lockout.AllowedForNewUsers = identityLockout.Enabled;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(identityLockout.DurationMinutes);
}).AddRoles<IdentityRole<Guid>>()
.AddEntityFrameworkStores<AppDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders()
.AddErrorDescriber<IdentityHandler>();

builder.Services.AddAuthorization(opt =>
{
    opt.DefaultPolicy = new AuthorizationPolicyBuilder(
        OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();
});

// =====================================================================
// OpenIddict (duración de tokens y clientes en "OpenIddict")
// =====================================================================

// Scopes registrados en el servidor = estándar + todos los que usen los clientes
var scopesRegistrados = new[]
    {
        OpenIddictConstants.Scopes.OpenId,
        OpenIddictConstants.Scopes.Profile,
        OpenIddictConstants.Scopes.Email,
        OpenIddictConstants.Scopes.OfflineAccess
    }
    .Concat(openIddictSettings.Clients.SelectMany(c => c.Scopes))
    .Where(s => !string.IsNullOrWhiteSpace(s))
    .Distinct(StringComparer.Ordinal)
    .ToArray();

builder.Services.AddOpenIddict().AddCore(opt =>
{
    opt.UseEntityFrameworkCore()
    .UseDbContext<AppDbContext>();

    opt.UseQuartz();

}).AddServer(opt =>
{
    opt.SetAuthorizationEndpointUris("connect/authorize")
    .SetTokenEndpointUris("connect/token")
    .SetRevocationEndpointUris("connect/revocation");

    opt.AllowAuthorizationCodeFlow()
    .AllowRefreshTokenFlow();

    opt.RequireProofKeyForCodeExchange();

    opt.RegisterScopes(scopesRegistrados);

    opt.SetAccessTokenLifetime(TimeSpan.FromMinutes(openIddictSettings.AccessTokenLifetimeMinutes));
    opt.SetRefreshTokenLifetime(TimeSpan.FromDays(openIddictSettings.RefreshTokenLifetimeDays));
    opt.SetAuthorizationCodeLifetime(TimeSpan.FromMinutes(openIddictSettings.AuthorizationCodeLifetimeMinutes));

    var aspNetCore = opt.UseAspNetCore()
    .EnableAuthorizationEndpointPassthrough()
    .EnableUserInfoEndpointPassthrough();

    // "OpenIddict:RequireHttps": false permite el login por HTTP (solo pruebas).
    if (!openIddictSettings.RequireHttps)
    {
        aspNetCore.DisableTransportSecurityRequirement();
    }

    // Nota: /connect/token y /connect/revocation NO tienen passthrough:
    // OpenIddict los maneja automáticamente sin ningún controller.

    opt.AddEphemeralEncryptionKey()
        .AddEphemeralSigningKey();
}).AddValidation(opt =>
{
    opt.UseLocalServer();
    opt.UseAspNetCore();
});

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<LiveHubStatistics>();
builder.Services.AddSingleton<ILiveConnectionStatistics>(services => services.GetRequiredService<LiveHubStatistics>());
builder.Services.AddHostedService<LiveHubHistoryWorker>();

// =====================================================================
// SignalR (tiempos y tamaños en "SignalR")
// =====================================================================

builder.Services.AddSignalR(x =>
{
    x.KeepAliveInterval = TimeSpan.FromSeconds(signalRSettings.KeepAliveIntervalSeconds);
    x.ClientTimeoutInterval = TimeSpan.FromSeconds(signalRSettings.ClientTimeoutIntervalSeconds);
    x.HandshakeTimeout = TimeSpan.FromSeconds(signalRSettings.HandshakeTimeoutSeconds);
    x.MaximumReceiveMessageSize = signalRSettings.MaximumReceiveMessageSizeKb * 1024L;
    x.EnableDetailedErrors = signalRSettings.EnableDetailedErrors ?? builder.Environment.IsDevelopment();
});

//Configuracion Scalar
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

// Siembra de datos: clientes OpenIddict, roles y administrador ("OpenIddict:Clients" y "Seed")
builder.Services.AddHostedService<OpenIddictSedingWorker>();


////Repositorios

builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
builder.Services.AddScoped<IReelRepositorio, ReelRepositorio>();
builder.Services.AddScoped<IMessageChatRepositorio, MessageChatRepositorio>();
builder.Services.AddSingleton<MessageQueueService>();
builder.Services.AddHostedService<MessagePersistenceWorker>();
builder.Services.AddScoped<IStreamYtRepositorio, SreamYtRepositorio>();
builder.Services.AddScoped<INoticiaRepositorio, NoticiaRepositorio>();
builder.Services.AddExceptionHandler<GlobalHandler>();

builder.Services.AddScoped<IServiceCrearNoticia, ServiceCrearNoticia>();
builder.Services.AddScoped<IServicesYoutubeStreaming, ServicesYoutubeStreaming>();
builder.Services.AddScoped<IEstadoTransmisionService, EstadoTransmisionService>();
builder.Services.AddSingleton<IChatModerationService>(_ =>
    new ChatModerationService(chatSettings.BlockedWords, chatSettings.UseAutomaticProfanityDetector));
builder.Services.AddSingleton<IChatUserBlockService, ChatUserBlockService>();
builder.Services.AddScoped<IServiceCrearReel, ServiceCrearReel>();

// Límites del servidor ("Server")
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxConcurrentConnections = serverSettings.MaxConcurrentConnections;
    options.Limits.MaxConcurrentUpgradedConnections = serverSettings.MaxConcurrentUpgradedConnections;
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>();

// =====================================================================
// CORS ("Cors:Origin")
// =====================================================================

var origin = builder.Configuration.GetSection("Cors:Origin").Get<string[]>() ?? [];
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("CorsPoliticy", policy =>
    {
        policy.WithOrigins(origin)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});




var app = builder.Build();

if (!googleConfigurado)
    app.Logger.LogWarning("Login con Google DESACTIVADO: faltan Authentication:Google:ClientId / ClientSecret.");
if (!facebookConfigurado)
    app.Logger.LogWarning("Login con Facebook DESACTIVADO: faltan Authentication:Facebook:AppId / AppSecret.");
if (!openIddictSettings.RequireHttps)
    app.Logger.LogWarning("OpenIddict acepta peticiones HTTP (OpenIddict:RequireHttps = false). Úsalo solo para pruebas.");

app.UseStaticFiles();

app.UseExceptionHandler(_ => { });


app.UseHttpsRedirection();

app.UseCors("CorsPoliticy");

app.UseMiddleware<AccessTokenCookieMiddleware>();
app.UseAuthentication();
app.UseAuthorization();


// Configure the HTTP request pipeline con Scalar

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference(options =>
{
    options.Title = "Los Tiempos Api";
    options.Theme = ScalarTheme.DeepSpace;
}).AllowAnonymous();

app.MapControllers();

app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<LiveHub>("/hubs/live");
app.MapHealthChecks("/health");

app.MapRazorPages();

app.Run();

// =====================================================================
// Funciones auxiliares
// =====================================================================

// Aplica la configuración de "Cookies:<nombre>" a una cookie de autenticación.
static void AplicarCookie(CookieAuthenticationOptions opt, CookieConfig config)
{
    opt.Cookie.HttpOnly = config.HttpOnly;
    opt.Cookie.SecurePolicy = config.Secure ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
    opt.Cookie.SameSite = config.SameSite;
    opt.Cookie.Path = config.Path;

    if (!string.IsNullOrWhiteSpace(config.Domain))
    {
        opt.Cookie.Domain = config.Domain;
    }

    if (config.ExpirationDays is double dias && dias > 0)
    {
        opt.ExpireTimeSpan = TimeSpan.FromDays(dias);
    }
}

// Busca la zona horaria aceptando el formato IANA (Linux/Docker) o Windows.
static TimeZoneInfo ObtenerZonaHoraria(string id)
{
    try
    {
        return TimeZoneInfo.FindSystemTimeZoneById(id);
    }
    catch (TimeZoneNotFoundException)
    {
        if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId))
            return TimeZoneInfo.FindSystemTimeZoneById(windowsId);

        if (TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var ianaId))
            return TimeZoneInfo.FindSystemTimeZoneById(ianaId);

        throw new InvalidOperationException($"La zona horaria '{id}' configurada en Maintenance:TimeZone no existe.");
    }
}
