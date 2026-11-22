using LosTiempos.Api.Configuration;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace LosTiempos.Api.Pages.Account
{
    public class Login : PageModel
    {
        private readonly SignInManager<Usuario> _manager;
        private readonly UserManager<Usuario> _usermanager;
        private readonly IUsuarioRepositorio _usuarios;
        private readonly IdentityLockoutSettings _lockout;

        public Login(SignInManager<Usuario> _manager, UserManager<Usuario> usuario, IUsuarioRepositorio usuarios, IOptions<IdentityLockoutSettings> lockout)
        {
            _lockout = lockout.Value;
            this._manager = _manager;
            _usermanager = usuario;
            _usuarios = usuarios;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
            [EmailAddress(ErrorMessage = "Ingresa un correo electrónico válido.")]

            public string Email { get; set; } = String.Empty;

            [Required(ErrorMessage = "La contraseña es obligatoria.")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;
        }

        public void OnGet()
        {

        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var usuario = await _usermanager.FindByEmailAsync(Input.Email);

            if (usuario is null)
            {
                ModelState.AddModelError("Input.Password", "El correo electrónico o la contraseña son incorrectos.");
                return Page();
            }

            if (usuario.Auth)
            {
                ModelState.AddModelError("Input.Password", "Esta cuenta se autenticó con Google o Facebook. Usa ese método para iniciar sesión.");
                return Page();
            }

            // Bloqueo por intentos fallidos (Identity:Lockout en appsettings.json).
            // Las cuentas creadas antes de activar el bloqueo se habilitan aquí.
            if (_lockout.Enabled && !usuario.LockoutEnabled)
            {
                await _usermanager.SetLockoutEnabledAsync(usuario, true);
            }

            var result = await _manager.PasswordSignInAsync(usuario, Input.Password, isPersistent: false, lockoutOnFailure: _lockout.Enabled);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("Input.Password", "Tu cuenta está bloqueada temporalmente por demasiados intentos fallidos. Inténtalo de nuevo más tarde.");
                return Page();
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError("Input.Password", "El correo electrónico o la contraseña son incorrectos.");
                return Page();
            }

            return LocalRedirect(ReturnUrl ?? "/");
        }

        public async Task<IActionResult> OnPostExternalLoginAsync(string provider)
        {
            if (provider is not (AuthProviders.Google or AuthProviders.Facebook))
            {
                ModelState.AddModelError(string.Empty, "El proveedor de autenticación no es válido.");
                return Page();
            }

            // El proveedor solo existe si sus claves están en appsettings.json.
            var proveedores = await _manager.GetExternalAuthenticationSchemesAsync();
            if (!proveedores.Any(p => p.Name == provider))
            {
                ModelState.AddModelError(string.Empty, $"El inicio de sesión con {provider} no está disponible en este momento.");
                return Page();
            }

            var redirectUrl = Url.Page("./Login", pageHandler: "ExternalLoginCallback", values: new { ReturnUrl })
                ?? "/Account/Login";

            var properties = _manager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return Challenge(properties, provider);
        }

        public async Task<IActionResult> OnGetExternalLoginCallbackAsync(string? remoteError)
        {
            if (!string.IsNullOrWhiteSpace(remoteError))
            {
                ModelState.AddModelError(string.Empty, "No se pudo completar el inicio de sesión con el proveedor externo.");
                return Page();
            }

            var info = await _manager.GetExternalLoginInfoAsync();
            if (info is null)
            {
                ModelState.AddModelError(string.Empty, "No se pudo obtener la información de Google o Facebook.");
                return Page();
            }

            var existingLogin = await _manager.ExternalLoginSignInAsync(
                info.LoginProvider,
                info.ProviderKey,
                isPersistent: false,
                bypassTwoFactor: true);

            if (existingLogin.Succeeded)
            {
                return LocalRedirect(ReturnUrl ?? "/");
            }

            var email = info.Principal.FindFirstValue(ClaimTypes.Email)
                ?? info.Principal.FindFirstValue("email");

            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(string.Empty, "El proveedor no devolvió un correo electrónico. Revisa los permisos de Google o Facebook.");
                return Page();
            }

            var (nombre, apellido) = ExtraerNombre(info.Principal);
            var usuario = await _usuarios.RegistrarExterno(
                nombre,
                apellido,
                email,
                info.LoginProvider,
                info.ProviderKey);

            await _manager.SignInAsync(usuario, isPersistent: false);
            return LocalRedirect(ReturnUrl ?? "/");
        }

        private static (string Nombre, string Apellido) ExtraerNombre(ClaimsPrincipal principal)
        {
            var nombre = principal.FindFirstValue(ClaimTypes.GivenName)
                ?? principal.FindFirstValue("given_name");
            var apellido = principal.FindFirstValue(ClaimTypes.Surname)
                ?? principal.FindFirstValue("family_name");

            if (string.IsNullOrWhiteSpace(nombre))
            {
                var nombreCompleto = principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
                var partes = nombreCompleto.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                nombre = partes.ElementAtOrDefault(0) ?? "Usuario";
                apellido ??= partes.ElementAtOrDefault(1);
            }

            if (string.IsNullOrWhiteSpace(apellido))
            {
                apellido = nombre;
            }

            return (nombre, apellido);
        }
    }
}
