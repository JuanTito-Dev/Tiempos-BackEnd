using LosTiempos.Api.Configuration;
using LosTiempos.Application.Dtos.Users;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

/// <summary>
/// Siembra de datos. Se ejecuta en CADA arranque de la API y solo crea lo
/// que falta (no duplica nada):
///   1. Clientes de OpenIddict  -> sección "OpenIddict:Clients" (se crean o se ACTUALIZAN).
///   2. Roles "User" y "Admin".
///   3. Administrador inicial   -> sección "Seed:Admin" (solo si todavía no hay ningún admin).
/// </summary>
public class OpenIddictSedingWorker : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly OpenIddictSettings _openIddict;
    private readonly SeedSettings _seed;
    private readonly ILogger<OpenIddictSedingWorker> _logger;

    public OpenIddictSedingWorker(
        IServiceProvider serviceProvider,
        IOptions<OpenIddictSettings> openIddict,
        IOptions<SeedSettings> seed,
        ILogger<OpenIddictSedingWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _openIddict = openIddict.Value;
        _seed = seed.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        await SembrarClientesAsync(services, cancellationToken);
        await SembrarRolesAsync(services);
        await SembrarAdministradorAsync(services);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // ---------------------------------------------------------------------
    // 1. Clientes de OpenIddict
    // ---------------------------------------------------------------------
    private async Task SembrarClientesAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var applicationManager = services.GetRequiredService<IOpenIddictApplicationManager>();

        if (_openIddict.Clients.Count == 0)
        {
            _logger.LogWarning("No hay clientes configurados en OpenIddict:Clients. Ningún frontend podrá iniciar sesión.");
            return;
        }

        foreach (var client in _openIddict.Clients)
        {
            if (string.IsNullOrWhiteSpace(client.ClientId))
            {
                _logger.LogWarning("Se ignoró un cliente de OpenIddict:Clients porque no tiene ClientId.");
                continue;
            }

            var descriptor = CrearDescriptor(client);
            if (descriptor is null)
            {
                continue;
            }

            var existente = await applicationManager.FindByClientIdAsync(client.ClientId, cancellationToken);

            if (existente is null)
            {
                await applicationManager.CreateAsync(descriptor, cancellationToken);
                _logger.LogInformation("Cliente OpenIddict '{ClientId}' creado.", client.ClientId);
            }
            else
            {
                // Sincroniza con lo que diga appsettings.json (redirect URIs, scopes, nombre...).
                await applicationManager.UpdateAsync(existente, descriptor, cancellationToken);
                _logger.LogInformation("Cliente OpenIddict '{ClientId}' actualizado desde la configuración.", client.ClientId);
            }
        }
    }

    private OpenIddictApplicationDescriptor? CrearDescriptor(OpenIddictClientSettings client)
    {
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = client.ClientId,
            ClientType = ClientTypes.Public,
            DisplayName = string.IsNullOrWhiteSpace(client.DisplayName) ? client.ClientId : client.DisplayName,
        };

        foreach (var uri in client.RedirectUris)
        {
            if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
            {
                _logger.LogError("El cliente '{ClientId}' tiene una RedirectUri inválida: '{Uri}'. No se creó/actualizó.", client.ClientId, uri);
                return null;
            }
            descriptor.RedirectUris.Add(parsed);
        }

        foreach (var uri in client.PostLogoutRedirectUris)
        {
            if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed))
            {
                _logger.LogError("El cliente '{ClientId}' tiene una PostLogoutRedirectUri inválida: '{Uri}'. No se creó/actualizó.", client.ClientId, uri);
                return null;
            }
            descriptor.PostLogoutRedirectUris.Add(parsed);
        }

        descriptor.Permissions.UnionWith(new[]
        {
            Permissions.Endpoints.Authorization,
            Permissions.Endpoints.Token,
            Permissions.Endpoints.EndSession,
            Permissions.GrantTypes.AuthorizationCode,
            Permissions.GrantTypes.RefreshToken,
            Permissions.ResponseTypes.Code,
        });

        foreach (var scope in client.Scopes.Where(s => !string.IsNullOrWhiteSpace(s)))
        {
            descriptor.Permissions.Add(Permissions.Prefixes.Scope + scope.Trim());
        }

        descriptor.Requirements.Add(Requirements.Features.ProofKeyForCodeExchange);

        return descriptor;
    }

    // ---------------------------------------------------------------------
    // 2. Roles
    // ---------------------------------------------------------------------
    private static async Task SembrarRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        string[] roles = { RolesType.Usuario, RolesType.Admin };

        foreach (var rol in roles)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(rol));
            }
        }
    }

    // ---------------------------------------------------------------------
    // 3. Administrador inicial
    // ---------------------------------------------------------------------
    private async Task SembrarAdministradorAsync(IServiceProvider services)
    {
        var admin = _seed.Admin;

        if (!admin.Enabled)
        {
            _logger.LogInformation("Creación del administrador inicial desactivada (Seed:Admin:Enabled = false).");
            return;
        }

        var userManager = services.GetRequiredService<UserManager<Usuario>>();

        // Si ya existe al menos un administrador, no se crea otro.
        var administradores = await userManager.GetUsersInRoleAsync(RolesType.Admin);
        if (administradores.Count > 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(admin.Email) ||
            string.IsNullOrWhiteSpace(admin.Password) ||
            string.IsNullOrWhiteSpace(admin.NombreUsuario))
        {
            _logger.LogWarning("No existe ningún administrador y Seed:Admin está incompleto (Email, NombreUsuario y Password son obligatorios). No se creó el administrador.");
            return;
        }

        // Si el correo ya pertenece a un usuario, se le asigna el rol Admin.
        var existente = await userManager.FindByEmailAsync(admin.Email);
        if (existente is not null)
        {
            await userManager.AddToRoleAsync(existente, RolesType.Admin);
            _logger.LogInformation("El usuario existente {Email} recibió el rol Admin.", admin.Email);
            return;
        }

        var usuarios = services.GetRequiredService<IUsuarioRepositorio>();

        try
        {
            await usuarios.Registrar(new CreateUsersDto
            {
                Nombre = admin.Nombre,
                Apellido = admin.Apellido,
                NombreUsuario = admin.NombreUsuario,
                Email = admin.Email,
                Password = admin.Password,
                PasswordConfir = admin.Password
            }, RolesType.Admin);

            await usuarios.SaveAsync();

            _logger.LogInformation("Administrador inicial {Email} creado.", admin.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError("No se pudo crear el administrador inicial {Email}: {Error}. Revisa Seed:Admin y las reglas de Identity:Password.", admin.Email, ex.Message);
        }
    }
}
