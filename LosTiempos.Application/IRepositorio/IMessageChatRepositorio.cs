using LosTiempos.Application.Dtos.ChatMessageDtos;
using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Domain.Entidades;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.IRepositorio
{
    public interface IMessageChatRepositorio : IGenericRepositorio<MessageChat>
    {
        Task<List<GetChatMessage>> GetRecentMessagesAsync(DateTime? before, int take, string broadcast);

        Task<PagedResult<GetChatMessage>> ObtenerHistorialPaginado(PaginacionParametros datos, string broadcastId);
    }
}
