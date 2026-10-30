using LosTiempos.Application.Dtos.ChatMessageDtos;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Domain.Entidades;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Services.ServicesWithOutInterface
{
    public class MessageQueueService(IServiceScopeFactory _scopeFactory)
    {
        private readonly Channel<MessageChat> _chanel = Channel.CreateUnbounded<MessageChat>();

        public async Task EnqueueMessageAsync(GetChatMessage message, Guid IdUaser)
        {

            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<IStreamYtRepositorio>();

            var broadcastActivo = await db.BuscarStreamActivo();

            var messageChat = message.Convertir(broadcastActivo.broadcastId, IdUaser);

            await _chanel.Writer.WriteAsync(messageChat);
        }

        public ChannelReader<MessageChat> GetMessageReader => _chanel.Reader;


    }
}
