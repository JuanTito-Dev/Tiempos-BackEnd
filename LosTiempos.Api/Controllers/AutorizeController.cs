using LosTiempos.Application.Dtos.Users;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using System.Collections.Immutable;
using System.Linq;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace LosTiempos.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutorizeController : ControllerBase
    {
        private readonly IUsuarioRepositorio _usuarios;
        private readonly UserManager<Usuario> _usermanager;
        private readonly IOpenIddictApplicationManager _openManager;
        private readonly IOpenIddictScopeManager _openScopedManager;

        public AutorizeController(IUsuarioRepositorio usuarios,
            UserManager<Usuario> _usermanager,
            IOpenIddictApplicationManager _openManager,
            IOpenIddictScopeManager _openScopedManager,
            IHttpClientFactory httpClientFactory, 
            IConfiguration configuration)
        {
            _usuarios = usuarios;
            this._usermanager = _usermanager;
            this._openManager = _openManager;
            this._openScopedManager = _openScopedManager;

        }

        [HttpPost("/SingIn")]
        public async Task<IActionResult> Registrar(CreateUsersDto datos)
        {    
            
            await _usuarios.Registrar(datos, RolesType.Usuario);

            await _usuarios.SaveAsync();

            return Created();
        }


        [HttpGet("/connect/authorize")]
        [HttpPost("/connect/authorize")]
        public async Task<IActionResult> Authorize()
        {
            var request = HttpContext.GetOpenIddictServerRequest() ??
                throw new InvalidOperationException("No se pudo leer la solicitud OpenID Connect.");

            var result = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);

            if (!result.Succeeded)
            {
                return Challenge(
                    authenticationSchemes: IdentityConstants.ApplicationScheme,
                    properties: new AuthenticationProperties
                    {
                        RedirectUri = Request.PathBase + Request.Path + QueryString.Create(
                            Request.HasFormContentType ? Request.Form.ToList() : Request.Query.ToList())
                    }
                );
            }

            // 2. Ya hay sesión. Buscamos el usuario real en la BD.
            var user = await _usermanager.GetUserAsync(result.Principal) ??
                throw new InvalidOperationException("No se pudo encontrar al usuario.");

            // 3. Validamos que la aplicación cliente (React) que está
            // pidiendo autorización exista y esté registrada como
            // Application en tus tablas de OpenIddict.
            var application = await _openManager.FindByClientIdAsync(request.ClientId!) ??
                throw new InvalidOperationException("La aplicación cliente no está registrada.");

            var identity = new ClaimsIdentity(
                authenticationType: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
                nameType: Claims.Name,
                roleType: Claims.Role);


            identity.SetClaim(Claims.Subject, await _usermanager.GetUserIdAsync(user));
            identity.SetClaim(Claims.Email, await _usermanager.GetEmailAsync(user));
            identity.SetClaim(Claims.Name, user.Nombre);
            identity.SetClaim("username", user.UserName);
            identity.SetClaim("avatarColor", user.AvatarColor);
            identity.SetClaim(AuthProviders.AuthClaim, user.Auth ? "true" : "false");

            if (!string.IsNullOrWhiteSpace(user.AuthProvider))
            {
                identity.SetClaim(AuthProviders.AuthProviderClaim, user.AuthProvider.ToLowerInvariant());
            }



            // Roles: los traemos de Identity y los agregamos como
            // claims individuales para que puedan viajar en el token.
            var roles = await _usermanager.GetRolesAsync(user);
            identity.SetClaims(Claims.Role, roles.ToImmutableArray());

            // 5. Le decimos a OpenIddict qué scopes fueron aprobados.
            // Aquí, para simplificar (como pediste, sin sobreingeniería),
            // aprobamos automáticamente los scopes pedidos si el usuario
            // ya está logueado — no implementamos pantalla de "consent"
            // tipo Google ("esta app quiere acceder a tu email, ¿permitir?")
            // porque tu React es un cliente propio y confiable, no un
            // tercero. Si mañana permites apps de terceros, ahí sí
            // se vuelve necesario un consent screen.
            identity.SetScopes(request.GetScopes());

            var resources = new List<string>();

            await foreach (var resource in _openScopedManager.ListResourcesAsync(identity.GetScopes()))
            {
                resources.Add(resource);
            }

            identity.SetResources(resources);

            foreach (var claim in identity.Claims)
            {
                claim.SetDestinations(GetDestinations(claim, identity));
            }

            return SignIn(new ClaimsPrincipal(identity), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        private static IEnumerable<string> GetDestinations(Claim claim, ClaimsIdentity identity)
        {
            switch (claim.Type)
            {
                case Claims.Name or Claims.PreferredUsername:
                    yield return Destinations.AccessToken;
                    if (identity.HasScope(Scopes.Profile))
                        yield return Destinations.IdentityToken;
                    yield break;

                case Claims.Email:
                    yield return Destinations.AccessToken;
                    if (identity.HasScope(Scopes.Email))
                        yield return Destinations.IdentityToken;
                    yield break;

                case Claims.Role:
                    // Los roles solo van en el Access Token, no en el
                    // ID Token. El ID Token es para "quién es el usuario"
                    // de cara al frontend; el Access Token es para
                    // "qué puede hacer" de cara a tu API. Mantener los
                    // roles fuera del ID Token reduce lo que React
                    // puede leer sin necesidad real.
                    yield return Destinations.AccessToken;
                    yield break;

                case AuthProviders.AuthClaim:
                case AuthProviders.AuthProviderClaim:
                    yield return Destinations.AccessToken;
                    if (identity.HasScope(Scopes.Profile))
                        yield return Destinations.IdentityToken;
                    yield break;

                default:
                    yield return Destinations.AccessToken;
                    yield break;
            }
        }


        
    }
}
