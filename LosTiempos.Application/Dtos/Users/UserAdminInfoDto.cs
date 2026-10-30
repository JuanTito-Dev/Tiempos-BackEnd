namespace LosTiempos.Application.Dtos.Users
{
    public sealed class UserAdminInfoDto
    {
        public string Nombre { get; init; } = string.Empty;
        public string Apellido { get; init; } = string.Empty;
        public string CorreoElectronico { get; init; } = string.Empty;
        public string Username { get; init; } = string.Empty;
    }
}
