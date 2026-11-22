using Microsoft.AspNetCore.Http;

namespace LosTiempos.Api.Configuration
{
    // =====================================================================
    // Clases que representan las secciones de appsettings.json.
    // Cada propiedad tiene un valor por defecto: si la clave no existe en
    // el JSON, se usa ese valor. La descripción de cada opción está en
    // appsettings.json y en el README.
    // =====================================================================

    /// <summary>Sección "Identity:Lockout" (bloqueo por intentos fallidos).</summary>
    /// <remarks>
    /// El resto de la sección "Identity" (Password, User, SignIn y
    /// Lockout:MaxFailedAccessAttempts) se enlaza directamente con
    /// IdentityOptions de ASP.NET Core en Program.cs.
    /// </remarks>
    public sealed class IdentityLockoutSettings
    {
        public const string Section = "Identity:Lockout";

        /// <summary>Activa el bloqueo temporal de la cuenta tras varios intentos fallidos.</summary>
        public bool Enabled { get; set; } = false;

        /// <summary>Minutos que la cuenta queda bloqueada.</summary>
        public int DurationMinutes { get; set; } = 5;
    }

    /// <summary>Sección "Cookies".</summary>
    public sealed class CookieSettings
    {
        public const string Section = "Cookies";

        /// <summary>Cookie con el access token (la que lee AccessTokenCookieMiddleware).</summary>
        public CookieConfig AccessToken { get; set; } = new() { Path = "/" };

        /// <summary>Cookie con el refresh token. Su duración es OpenIddict:RefreshTokenLifetimeDays.</summary>
        public CookieConfig RefreshToken { get; set; } = new() { Path = "/api/auth" };

        /// <summary>Cookie de sesión de la página /Account/Login (usada por /connect/authorize).</summary>
        public CookieConfig Login { get; set; } = new() { Path = "/", ExpirationDays = 14 };

        /// <summary>Cookie temporal del login con Google/Facebook.</summary>
        public CookieConfig External { get; set; } = new() { Path = "/", SameSite = SameSiteMode.Lax };
    }

    public sealed class CookieConfig
    {
        /// <summary>true: JavaScript no puede leer la cookie (protege contra XSS).</summary>
        public bool HttpOnly { get; set; } = true;

        /// <summary>true: la cookie solo viaja por HTTPS. Obligatorio si SameSite = None.</summary>
        public bool Secure { get; set; } = true;

        /// <summary>None, Lax, Strict o Unspecified.</summary>
        public SameSiteMode SameSite { get; set; } = SameSiteMode.None;

        /// <summary>Ruta del servidor a la que se envía la cookie.</summary>
        public string Path { get; set; } = "/";

        /// <summary>Dominio de la cookie. Vacío = dominio actual de la API.</summary>
        public string? Domain { get; set; }

        /// <summary>Días de duración (solo se usa en la cookie Login y External).</summary>
        public double? ExpirationDays { get; set; }

        public CookieOptions ToCookieOptions(DateTimeOffset? expires = null) => new()
        {
            HttpOnly = HttpOnly,
            Secure = Secure,
            SameSite = SameSite,
            Path = Path,
            Domain = string.IsNullOrWhiteSpace(Domain) ? null : Domain,
            Expires = expires
        };
    }

    /// <summary>Sección "OpenIddict".</summary>
    public sealed class OpenIddictSettings
    {
        public const string Section = "OpenIddict";

        public int AccessTokenLifetimeMinutes { get; set; } = 60;

        public int RefreshTokenLifetimeDays { get; set; } = 14;

        public int AuthorizationCodeLifetimeMinutes { get; set; } = 5;

        /// <summary>
        /// true = OpenIddict solo acepta peticiones HTTPS (recomendado en producción).
        /// false = también acepta HTTP (solo para pruebas, ej. servidor sin dominio).
        /// </summary>
        public bool RequireHttps { get; set; } = true;

        /// <summary>Aplicaciones (frontends) autorizadas a iniciar sesión.</summary>
        public List<OpenIddictClientSettings> Clients { get; set; } = new();
    }

    public sealed class OpenIddictClientSettings
    {
        public string ClientId { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public List<string> RedirectUris { get; set; } = new();

        public List<string> PostLogoutRedirectUris { get; set; } = new();

        public List<string> Scopes { get; set; } = new();
    }

    /// <summary>Sección "Seed" (datos iniciales).</summary>
    public sealed class SeedSettings
    {
        public const string Section = "Seed";

        public AdminSeedSettings Admin { get; set; } = new();
    }

    public sealed class AdminSeedSettings
    {
        public bool Enabled { get; set; } = true;

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string NombreUsuario { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }

    /// <summary>Sección "Chat".</summary>
    public sealed class ChatSettings
    {
        public const string Section = "Chat";

        public int MinMillisecondsBetweenMessages { get; set; } = 400;

        public int MaxMessageLength { get; set; } = 1000;

        public bool UseAutomaticProfanityDetector { get; set; } = true;

        public List<string> BlockedWords { get; set; } = new();
    }

    /// <summary>Sección "SignalR".</summary>
    public sealed class SignalRSettings
    {
        public const string Section = "SignalR";

        public int KeepAliveIntervalSeconds { get; set; } = 15;

        public int ClientTimeoutIntervalSeconds { get; set; } = 30;

        public int HandshakeTimeoutSeconds { get; set; } = 15;

        public int MaximumReceiveMessageSizeKb { get; set; } = 32;

        /// <summary>null = solo en entorno Development.</summary>
        public bool? EnableDetailedErrors { get; set; }
    }

    /// <summary>Sección "Server" (límites de Kestrel).</summary>
    public sealed class ServerSettings
    {
        public const string Section = "Server";

        public long MaxConcurrentConnections { get; set; } = 10000;

        public long MaxConcurrentUpgradedConnections { get; set; } = 10000;
    }

    /// <summary>Sección "Maintenance" (tareas programadas con Quartz).</summary>
    public sealed class MaintenanceSettings
    {
        public const string Section = "Maintenance";

        /// <summary>Expresión cron de Quartz para limpiar tokens vencidos de OpenIddict.</summary>
        public string TokenCleanupCron { get; set; } = "0 0 2 * * ?";

        /// <summary>Zona horaria (IANA o Windows) en la que se evalúa el cron.</summary>
        public string TimeZone { get; set; } = "America/La_Paz";
    }
}
