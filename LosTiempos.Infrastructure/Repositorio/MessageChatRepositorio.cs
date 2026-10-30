using LosTiempos.Domain.Entidades;
using LosTiempos.Infrastructure.Data;
using LosTiempos.Application.IRepositorio;
using Microsoft.EntityFrameworkCore;
using LosTiempos.Application.Dtos.ChatMessageDtos;
using LosTiempos.Application.Dtos.UtilidadesDto;

namespace LosTiempos.Infrastructure.Repositorio
{
    public class MessageChatRepositorio : GenericRepositorio<MessageChat>, IMessageChatRepositorio
    {
        private readonly DbSet<MessageChat> _set;
        private readonly DbSet<Stream> _stream;
        public MessageChatRepositorio(AppDbContext _db) : base(_db)
        {
            _set = _db.Set<MessageChat>();
            _stream = _db.Set<Stream>();
        }

        public async Task<List<GetChatMessage>> GetRecentMessagesAsync(DateTime? before, int take, string broadcast)
        {
            var query = _set.AsQueryable();

            query = query.Where(m => m.BroadCastIdYt == broadcast);

            if (before.HasValue) query = query.Where(m => m.Fecha < before.Value);

            var messages = await query
                .OrderByDescending(x => x.Fecha)
                .Take(take)
                .Select(x => new GetChatMessage
                {
                    Message = x.Message,
                    Fecha = x.Fecha,
                    UserName = x.User.UserName!,
                    AvatarColor = x.User.AvatarColor
                })
                .ToListAsync();

            messages.Reverse(); // Reverse the list to have the oldest message first

            return messages;
        }

        public async Task<PagedResult<GetChatMessage>> ObtenerHistorialPaginado(PaginacionParametros datos, string broadcastId)
        {
            var query = _set.Where(m => m.BroadCastIdYt == broadcastId);
            var totalCount = await query.CountAsync();

            if (totalCount == 0)
            {
                return new PagedResult<GetChatMessage>(new List<GetChatMessage>(), 0, datos.PageIndex, datos.PageSize);
            }

            var messages = await query
                .OrderByDescending(m => m.Fecha)
                .ThenByDescending(m => m.id)
                .Skip((datos.PageIndex - 1) * datos.PageSize)
                .Take(datos.PageSize)
                .Select(m => new GetChatMessage
                {
                    Message = m.Message,
                    Fecha = m.Fecha,
                    UserName = m.User.UserName!,
                    AvatarColor = m.User.AvatarColor
                })
                .ToListAsync();

            messages.Reverse();

            return new PagedResult<GetChatMessage>(messages, totalCount, datos.PageIndex, datos.PageSize);
        }
    }
}
