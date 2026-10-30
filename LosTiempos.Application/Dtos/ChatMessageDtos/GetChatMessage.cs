using LosTiempos.Domain.Entidades;
using LosTiempos.Domain.Entidades.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.Dtos.ChatMessageDtos
{
    public class GetChatMessage
    {
        public string Message { get; set; } = string.Empty;

        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        public required string UserName { get; set; }

        public string AvatarColor { get; set; } = string.Empty;


        public MessageChat Convertir(string IdYt, Guid userId)
        {
            return new MessageChat
            {
                Message = this.Message,
                Fecha = this.Fecha,
                BroadCastIdYt = IdYt,
                UserId = userId

            };
        }
    }
}
