using LosTiempos.Application.Dtos.Users;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using static OpenIddict.Abstractions.OpenIddictConstants;

public class OpenIddictSedingWorker : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;

    public OpenIddictSedingWorker(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var applicationManager = scope.ServiceProvider
            .GetRequiredService<IOpenIddictApplicationManager>();

        var _usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepositorio>();

        var role = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        // Lee la URL del frontend según el entorno actual (dev/prod)
        // en vez de tenerla escrita fija en el código. Así, cuando
        // despliegues a producción, solo cambias el appsettings —
        // cero riesgo de olvidar actualizar este archivo.
        var frontendUrl = _configuration["Frontend:BaseUrl"]
            ?? throw new InvalidOperationException("Falta configurar Frontend:BaseUrl");

        if (await applicationManager.FindByClientIdAsync("react-client") is null)
        {
            await applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = "react-client",
                ClientType = ClientTypes.Public,
                DisplayName = "React SPA - Los Tiempos",

                RedirectUris = { new Uri($"{frontendUrl}/auth/callback") },
                PostLogoutRedirectUris = { new Uri($"{frontendUrl}/") },

                Permissions =
                {
                    Permissions.Endpoints.Authorization,
                    Permissions.Endpoints.Token,
                    Permissions.Endpoints.EndSession,
                    Permissions.GrantTypes.AuthorizationCode,
                    Permissions.GrantTypes.RefreshToken,
                    Permissions.ResponseTypes.Code,
                    Permissions.Scopes.Email,
                    Permissions.Scopes.Profile,
                    Permissions.Prefixes.Scope + "users:read",
                    Permissions.Prefixes.Scope + "users:write",
                },

                Requirements =
                {
                    Requirements.Features.ProofKeyForCodeExchange
                }
            });
        }

        

        string[] Roles = { RolesType.Usuario, RolesType.Admin, };

        foreach (var item in Roles)
        {
            if (! await role.RoleExistsAsync(item))
            {
                await role.CreateAsync(new IdentityRole<Guid>(item));
            }
        }

        if(!await _usuarios.UserExist("admin@gmail.com"))
        {
            var adminUser = new CreateUsersDto
            {
                Nombre = "Admin",
                Apellido = "Tiempos",
                NombreUsuario = "admin",
                Email = "admin@gmail.com",
                Password = "Admin123#",
                PasswordConfir = "Admin123#"
            };

            await _usuarios.Registrar(adminUser, RolesType.Admin);

            await _usuarios.SaveAsync();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}