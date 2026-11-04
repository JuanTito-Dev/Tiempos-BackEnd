using LosTiempos.Application.Dtos.Users;
using LosTiempos.Domain.Entidades.Identity;

namespace LosTiempos.Application.IRepositorio
{
    public interface IUsuarioRepositorio
    {
        public Task Registrar(CreateUsersDto usuario, string Role);
        public Task<Usuario> RegistrarExterno(string nombre, string apellido, string email, string provider, string providerKey);

        Task<bool> UserExist(string email);
        public Task SaveAsync();
    }
}
