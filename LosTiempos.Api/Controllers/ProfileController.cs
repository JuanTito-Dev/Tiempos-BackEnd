using LosTiempos.Application.Dtos.ChatMessageDtos;
using LosTiempos.Application.Dtos.Users;
using LosTiempos.Application.IServices;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace LosTiempos.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly IEstadoTransmisionService _estadoTransmision;
        private readonly IChatUserBlockService _chatUserBlockService;

        public ProfileController(
            UserManager<Usuario> userManager,
            IEstadoTransmisionService estadoTransmision,
            IChatUserBlockService chatUserBlockService)
        {
            _userManager = userManager;
            _estadoTransmision = estadoTransmision;
            _chatUserBlockService = chatUserBlockService;
        }

        [HttpGet]
        public IActionResult Get()
        {
            var email = User.FindFirstValue(Claims.Email);
            var username = User.FindFirstValue("username");
            var rol = User.FindAll(Claims.Role).Select(claim => claim.Value);
            var auth = string.Equals(User.FindFirstValue(AuthProviders.AuthClaim), "true", StringComparison.OrdinalIgnoreCase);
            var authProvider = User.FindFirstValue(AuthProviders.AuthProviderClaim);

            return Ok(new { email, rol, username, auth, authProvider });
        }

        [Authorize(Roles = RolesType.Admin)]
        [HttpGet("users/{username}")]
        public async Task<ActionResult<UserAdminInfoDto>> GetUserInfo([FromRoute] string username)
        {
            var user = await _userManager.FindByNameAsync(username);
            if (user is null)
            {
                return NotFound(new { message = "No existe un usuario con ese nombre de usuario." });
            }

            var userInfo = new UserAdminInfoDto
            {
                Nombre = user.Nombre,
                Apellido = user.Apellido,
                CorreoElectronico = user.Email ?? string.Empty,
                Username = user.UserName ?? string.Empty
            };

            return Ok(userInfo);
        }

        [Authorize(Roles = RolesType.Admin)]
        [HttpGet("chat/blocked-users")]
        public async Task<IActionResult> GetBlockedChatUsers()
        {
            var live = await _estadoTransmision.ObtenerEstado();
            var blockedUsers = live.IsLive
                ? _chatUserBlockService.GetBlockedUsers()
                : Array.Empty<string>();

            return Ok(new { blockedUsers, count = blockedUsers.Count });
        }

        [Authorize(Roles = RolesType.Admin)]
        [HttpPost("chat/blocked-users")]
        public async Task<IActionResult> BlockChatUser([FromBody] BlockChatUserDto request)
        {
            var live = await _estadoTransmision.ObtenerEstado();
            if (!live.IsLive)
            {
                return Conflict(new { message = "Solo se pueden bloquear usuarios mientras hay una transmisión activa." });
            }

            var requestedUsername = request.Username.Trim();
            var user = await _userManager.FindByNameAsync(requestedUsername);
            if (user is null)
            {
                return NotFound(new { message = "No existe un usuario con ese nombre de usuario." });
            }

            var username = user.UserName ?? requestedUsername;
            if (!_chatUserBlockService.TryBlock(username))
            {
                return Conflict(new { message = "El usuario ya está bloqueado." });
            }

            return Ok(new { message = "Usuario bloqueado para el chat.", username });
        }

        [Authorize(Roles = RolesType.Admin)]
        [HttpDelete("chat/blocked-users/{username}")]
        public async Task<IActionResult> UnblockChatUser([FromRoute] string username)
        {
            var live = await _estadoTransmision.ObtenerEstado();
            if (!live.IsLive)
            {
                return Conflict(new { message = "Solo se pueden desbloquear usuarios mientras hay una transmisión activa." });
            }

            if (!_chatUserBlockService.TryUnblock(username))
            {
                return NotFound(new { message = "El usuario no está bloqueado para este chat." });
            }

            return Ok(new { message = "Usuario desbloqueado para el chat.", username });
        }

        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
        {
            var userId = User.FindFirstValue(Claims.Subject)
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized(new { message = "No se pudo identificar al usuario autenticado." });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return Unauthorized(new { message = "La sesión no corresponde a un usuario válido." });
            }

            if (user.Auth)
            {
                return BadRequest(new
                {
                    message = "No puedes cambiar la contraseña porque tu cuenta se autenticó con Google o Facebook."
                });
            }

            var result = await _userManager.ChangePasswordAsync(
                user,
                request.CurrentPassword,
                request.NewPassword);

            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    message = "No se pudo cambiar la contraseña.",
                    errors = result.Errors.Select(error => error.Description)
                });
            }

            return Ok(new { message = "La contraseña se cambió correctamente." });
        }
    }
}