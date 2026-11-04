using LosTiempos.Application.Dtos.Users;
using LosTiempos.Application.Exceptions.DbExceptions;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Domain.TiposDatos;
using LosTiempos.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Repositorio
{
    public class UsuarioRepositorio : IUsuarioRepositorio
    {
        private readonly UserManager<Usuario> _usuarios;

        private readonly AppDbContext _db;

        public UsuarioRepositorio(UserManager<Usuario> usuarios, AppDbContext db)
        {
            _usuarios = usuarios;
            _db = db;
        }

        public async Task Registrar(CreateUsersDto usuario, string Role)
        {
            var usuarioFin = usuario.createUser();
            
            var result = await _usuarios.CreateAsync(usuarioFin, usuario.Password);

            if (!result.Succeeded)
            {
                // Todos los errores vendrán en español automáticamente
                var mensaje = string.Join(" | ", result.Errors.Select(e => e.Description));

                // Lanzas tu excepción personalizada o una genérica que atrape tu GlobalHandler
                throw new InvalidOperationException(mensaje);
            }

            var rolResult = await _usuarios.AddToRoleAsync(usuarioFin, Role);

            if (!rolResult.Succeeded)
            {
                if (!rolResult.Succeeded)
                {
                    throw new Exception("No se pudo asignar el rol al usuario.");
                }
            }
        }

        public async Task<Usuario> RegistrarExterno(string nombre, string apellido, string email, string provider, string providerKey)
        {
            var login = new UserLoginInfo(provider, providerKey, provider);
            var existente = await _usuarios.FindByEmailAsync(email);

            if (existente is not null)
            {
                var logins = await _usuarios.GetLoginsAsync(existente);
                if (!logins.Any(item => item.LoginProvider == provider && item.ProviderKey == providerKey))
                {
                    var loginResult = await _usuarios.AddLoginAsync(existente, login);
                    if (!loginResult.Succeeded)
                    {
                        var mensaje = string.Join(" | ", loginResult.Errors.Select(e => e.Description));
                        throw new InvalidOperationException(mensaje);
                    }
                }

                return existente;
            }

            var usuario = new Usuario
            {
                Nombre = nombre,
                Apellido = apellido,
                Email = email,
                UserName = email,
                EmailConfirmed = true,
                AvatarColor = ColoresType.GenerateColor(),
                Auth = true,
                AuthProvider = provider
            };

            var createResult = await _usuarios.CreateAsync(usuario);
            if (!createResult.Succeeded)
            {
                var mensaje = string.Join(" | ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException(mensaje);
            }

            var rolResult = await _usuarios.AddToRoleAsync(usuario, RolesType.Usuario);
            if (!rolResult.Succeeded)
            {
                throw new Exception("No se pudo asignar el rol al usuario.");
            }

            var addLoginResult = await _usuarios.AddLoginAsync(usuario, login);
            if (!addLoginResult.Succeeded)
            {
                var mensaje = string.Join(" | ", addLoginResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException(mensaje);
            }

            return usuario;
        }

        public async Task<bool> UserExist(string email)
        {
            var user = await _usuarios.FindByEmailAsync(email);

            return user != null;
        }
        public async Task SaveAsync()
        {
            await _db.SaveChangesAsync();
        }
    }
}
