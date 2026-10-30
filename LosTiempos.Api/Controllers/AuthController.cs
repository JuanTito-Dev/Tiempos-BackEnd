using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using static System.Runtime.InteropServices.JavaScript.JSType;
using OpenIddict.EntityFrameworkCore.Models;

namespace LosTiempos.Api.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly IOpenIddictTokenManager _tokenManager;
        public AuthController(IHttpClientFactory httpClientFactory,
            IConfiguration configuration, IOpenIddictTokenManager _tokenManager
            )
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            this._tokenManager = _tokenManager;
        }
        public record ExchangeRequest(string Code, string CodeVerifier, string RedirectUri, string ClientId);

        [HttpPost("exchange")]
        public async Task<IActionResult> Exchange([FromBody] ExchangeRequest request)
        {
            var client = _httpClientFactory.CreateClient();

            var tokenEndpoint = $"{Request.Scheme}://{Request.Host}/connect/token";

            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = request.ClientId,
                ["redirect_uri"] = request.RedirectUri,
                ["code"] = request.Code,
                ["code_verifier"] = request.CodeVerifier,
            };

            var response = await client.PostAsync(tokenEndpoint, new FormUrlEncodedContent(form));
            var debugBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return Unauthorized(new
                {
                    error = "No se pudo completar el inicio de sesión.",
                    detail = debugBody,
                    statusFromToken = (int)response.StatusCode,
                    tokenEndpointCalled = tokenEndpoint,
                    formSent = form
                });
            }

            var tokenResult = await response.Content.ReadFromJsonAsync<TokenResult>();
            if (tokenResult is null)
                return StatusCode(500);

            // Aquí está el paso clave: el refresh_token NUNCA llega a
            // React como JSON. Lo interceptamos aquí y lo ponemos
            // directamente como cookie HttpOnly en la respuesta.
            if (tokenResult.refresh_token is not null)
            {
                Response.Cookies.Append(EnumCookies.refreshToken, tokenResult.refresh_token, new CookieOptions
                {
                    HttpOnly = true,          // JS no puede leerla, ni el tuyo ni un XSS.
                    Secure = true,            // Solo viaja por HTTPS.
                    SameSite = SameSiteMode.None, // Mismo origen: la más restrictiva posible.
                    Expires = DateTimeOffset.UtcNow.AddDays(14),
                    Path = "/api/auth"        // Solo se envía a endpoints de auth, no a toda la API.
                });
            }

            Response.Cookies.Append(EnumCookies.accessToken, tokenResult.access_token, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddSeconds(tokenResult.expires_in),
                Path = "/"
            });



            // A React solo le devolvemos lo que necesita para operar
            // en memoria: el access_token y cuánto dura.
            return Ok(new
            {
                message = "Login exitoso"
            });
        }

        private record TokenResult(string access_token, string? refresh_token, int expires_in, string? id_token);
        public record RefreshRequest(string ClientId);

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
        {
            if (!Request.Cookies.TryGetValue(EnumCookies.refreshToken, out var refreshToken))
                return Unauthorized(new { error = "No hay sesión activa." });

            var client = _httpClientFactory.CreateClient();

            var tokenEndpoint = $"{Request.Scheme}://{Request.Host}/connect/token";

            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = request.ClientId,
                ["refresh_token"] = refreshToken,
            };

            var response = await client.PostAsync(tokenEndpoint, new FormUrlEncodedContent(form));

            if (!response.IsSuccessStatusCode)
            {
                // Refresh token inválido/expirado/revocado → borramos la
                // cookie inútil y forzamos re-login real.
                Response.Cookies.Delete(EnumCookies.refreshToken);
                return Unauthorized(new { error = "Sesión expirada." });
            }

            var tokenResult = await response.Content.ReadFromJsonAsync<TokenResult>();

            // Refresh Token Rotation: OpenIddict, por defecto, invalida el
            // refresh token usado y emite uno NUEVO en cada refresh. Por
            // eso hay que sobrescribir la cookie con el nuevo valor — si
            // no lo haces, el siguiente refresh fallará porque el token
            // viejo ya fue consumido. Esto es una protección importante:
            // si alguien roba un refresh token viejo y lo usa, y luego el
            // usuario legítimo también lo intenta usar, OpenIddict detecta
            // la reutilización y puede revocar toda la cadena de tokens.
            if (tokenResult?.refresh_token is not null)
            {
                Response.Cookies.Append(EnumCookies.refreshToken, tokenResult.refresh_token, new CookieOptions
                {
                    HttpOnly = true,    
                    Secure = true,
                    SameSite = SameSiteMode.None,
                    Expires = DateTimeOffset.UtcNow.AddDays(14),
                    Path = "/api/auth"
                });
            }

            if (tokenResult?.access_token is not null)
            {
                Response.Cookies.Append(EnumCookies.accessToken, tokenResult.access_token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.None,
                    Expires = DateTimeOffset.UtcNow.AddSeconds(tokenResult.expires_in),
                    Path = "/"
                });
            }

            return Ok(new { message = "Sesión renovada." });
        }



        public record LogoutRequest(string ClientId);
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
        {
            if (Request.Cookies.TryGetValue(EnumCookies.refreshToken, out var refreshToken))
            {
                // 1. Intentar buscar por ReferenceId (si usas tokens de referencia)
                object? tokenObject = await _tokenManager.FindByReferenceIdAsync(refreshToken);

                // 2. Si es nulo, intentar por Id directo
                tokenObject ??= await _tokenManager.FindByIdAsync(refreshToken);

                if (tokenObject != null)
                {
                    await _tokenManager.TryRevokeAsync(tokenObject);
                }
                else
                {
                    // 3. FALLBACK DEFINITIVO PARA JWTs:
                    // Obtenemos el ID del usuario desde las claims del Access Token (si el endpoint tiene [Authorize])
                    var userId = User.FindFirst(OpenIddictConstants.Claims.Subject)?.Value
                                 ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                    if (!string.IsNullOrEmpty(userId))
                    {
                        // Busca todos los tokens del usuario y los revoca
                        await foreach (var token in _tokenManager.FindBySubjectAsync(userId))
                        {
                            if (await _tokenManager.GetStatusAsync(token) == OpenIddictConstants.Statuses.Valid)
                            {
                                await _tokenManager.TryRevokeAsync(token);
                            }
                        }
                    }
                }
            }

            // Limpieza de cookies en el cliente
            Response.Cookies.Delete(EnumCookies.refreshToken, new CookieOptions
            {
                Path = "/api/auth",
                Secure = true,
                SameSite = SameSiteMode.None
            });

            Response.Cookies.Delete(EnumCookies.accessToken, new CookieOptions
            {
                Path = "/",
                Secure = true,
                SameSite = SameSiteMode.None
            });

            await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);

            return NoContent();
        }
    }
}
