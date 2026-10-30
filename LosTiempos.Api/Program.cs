using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Services;
using Google.Apis.YouTube.v3;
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
using System.Reflection.Emit;

var builder = WebApplication.CreateBuilder(args);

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

//Configuracion de servicios de youTube
builder.Services.Configure<YouTubeSettings>(opt =>
    builder.Configuration.GetSection(YouTubeSettings.Secction));


// 1. Obtener la zona horaria de Bolivia de forma compatible con Windows y Linux/Docker
TimeZoneInfo boliviaTimeZone;
try
{
    // Formato Linux / Docker / macOS
    boliviaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/La_Paz");
}
catch (TimeZoneNotFoundException)
{
    // Formato Windows Server
    boliviaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SA Western Standard Time");
}

var openIddictJobKey = new JobKey("OpenIddictQuartzJob", "OpenIddict");
// 1. Configurar Quartz.NET
builder.Services.AddQuartz(options =>
{
    options.UseSimpleTypeLoader();
    options.UseInMemoryStore();

    // Registramos el Job nativo de OpenIddict
    options.AddJob<OpenIddictQuartzJob>(job => job.WithIdentity(openIddictJobKey));

    // Asociamos el disparador a las 2:00 AM (Hora Bolivia)
    options.AddTrigger(trigger => trigger
        .WithIdentity("OpenIddictPruningTrigger", "OpenIddict")
        .ForJob(openIddictJobKey)
        .WithCronSchedule("0 0 2 * * ?", c => c.InTimeZone(boliviaTimeZone)));
});

// Registrar el servicio alojado de Quartz para que procese los Jobs
builder.Services.AddQuartzHostedService(options =>
{
    options.WaitForJobsToComplete = true;
});

builder.Services.AddScoped<YouTubeService>(sp =>
{
    var settings = builder.Configuration.GetSection(YouTubeSettings.Secction)
        .Get<YouTubeSettings>()!;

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

//Servicios de identity configuracion

builder.Services.AddDataProtection();

builder.Services.AddAuthentication(opt =>
{
    opt.DefaultAuthenticateScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    opt.DefaultChallengeScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;

}).AddCookie(IdentityConstants.ApplicationScheme, opt =>
{
    opt.LoginPath = "/Account/Login";

    opt.Cookie.SecurePolicy = CookieSecurePolicy.Always;

    opt.Cookie.HttpOnly = true;

    opt.Cookie.SameSite = SameSiteMode.None;
}).AddCookie(IdentityConstants.ExternalScheme, opt =>
{
    opt.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opt.Cookie.HttpOnly = true;
    opt.Cookie.SameSite = SameSiteMode.Lax;
}).AddGoogle(GoogleDefaults.AuthenticationScheme, opt =>
{
    opt.ClientId = builder.Configuration["Authentication:Google:ClientId"] ?? string.Empty;
    opt.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? string.Empty;
    opt.SignInScheme = IdentityConstants.ExternalScheme;
    opt.CallbackPath = "/signin-google";
    opt.Scope.Add("profile");
    opt.Scope.Add("email");
    opt.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.GivenName, "given_name");
    opt.ClaimActions.MapJsonKey(System.Security.Claims.ClaimTypes.Surname, "family_name");
}).AddFacebook(FacebookDefaults.AuthenticationScheme, opt =>
{
    opt.AppId = builder.Configuration["Authentication:Facebook:AppId"] ?? string.Empty;
    opt.AppSecret = builder.Configuration["Authentication:Facebook:AppSecret"] ?? string.Empty;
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

builder.Services.AddIdentityCore<Usuario>(options =>
{
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 5;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.User.RequireUniqueEmail = true;
    options.Lockout.AllowedForNewUsers = false;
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

//////////////////////
///Configuracion OpenIddict 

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

    opt.RegisterScopes(
        OpenIddictConstants.Scopes.OpenId,
        OpenIddictConstants.Scopes.Profile,
        OpenIddictConstants.Scopes.Email,
        OpenIddictConstants.Scopes.OfflineAccess,
        "users:read",
        "users:write"
        );

    opt.UseAspNetCore()
    .EnableAuthorizationEndpointPassthrough()
    .EnableUserInfoEndpointPassthrough();

    // Nota: /connect/token y /connect/revocation NO tienen
    // passthrough � OpenIddict los maneja autom�ticamente sin
    // necesitar ning�n controller nuestro para ellos.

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

//Configuracion de SignalR

builder.Services.AddSignalR(x =>
{
    x.KeepAliveInterval = TimeSpan.FromSeconds(15);
    x.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    x.HandshakeTimeout = TimeSpan.FromSeconds(15);
    x.MaximumReceiveMessageSize = 32 * 1024; // 32 KB
    x.EnableDetailedErrors = builder.Environment.IsDevelopment();

});




////////////////////

//Configuracion Scalar
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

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
builder.Services.AddSingleton<IChatModerationService, ChatModerationService>();
builder.Services.AddSingleton<IChatUserBlockService, ChatUserBlockService>();
builder.Services.AddScoped<IServiceCrearReel, ServiceCrearReel>();

builder.Services.AddHealthChecks();

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxConcurrentConnections = 10000;
    options.Limits.MaxConcurrentUpgradedConnections = 10000;
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>();

//////////////////
///
//Configuracion cors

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
                