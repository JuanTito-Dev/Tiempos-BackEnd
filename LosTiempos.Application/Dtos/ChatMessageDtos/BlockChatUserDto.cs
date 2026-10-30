using System.ComponentModel.DataAnnotations;

namespace LosTiempos.Application.Dtos.ChatMessageDtos
{
    public sealed class BlockChatUserDto
    {
        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [MaxLength(256, ErrorMessage = "El nombre de usuario supera la longitud permitida.")]
        public string Username { get; set; } = string.Empty;
    }
}
