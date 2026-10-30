using LosTiempos.Domain.Entidades.Identity;
using LosTiempos.Domain.TiposDatos;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.Users
{
    public class CreateUsersDto
    {
        [Required (ErrorMessage = "Nombre Obligatorio")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Apellidos obligatorios")]
        public string Apellido {  get; set; } = string.Empty;

        [Required(ErrorMessage = "Nombre de Usuario requerido")]
        public string NombreUsuario {  get; set; } = string.Empty;

        [Required(ErrorMessage = "Email requerido")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "requerida")]
        [DataType(DataType.Password)]
        public string Password {  get; set; } = string.Empty;

        [Required(ErrorMessage = "requerida")]
        [Compare("Password", ErrorMessage = "Las contraseñas no coinciden")]
        public string PasswordConfir { get; set; } = string.Empty; 

        public Usuario createUser()
        {
            var usuario = new Usuario
            {
                Nombre = Nombre,
                Apellido = Apellido,
                Email = Email,
                UserName = NombreUsuario.Trim(),
                AvatarColor = ColoresType.GenerateColor(),
                Auth = false
            };

            return usuario;
        }
    }
}
