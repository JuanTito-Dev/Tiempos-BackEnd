using LosTiempos.Application.IRepositorio;
using LosTiempos.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Services.ServicesWithOutInterface
{
    public class MessagePersistenceWorker : BackgroundService
    {
        private readonly MessageQueueService _messages;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<MessagePersistenceWorker> _logger;


        public MessagePersistenceWorker(
            MessageQueueService queue,
            IServiceScopeFactory scopeFactory,
            ILogger<MessagePersistenceWorker> logger)
        {
            _messages = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var mens in _messages.GetMessageReader.ReadAllAsync(stoppingToken))
            {
                using var scope = _scopeFactory.CreateScope();

                var db = scope.ServiceProvider.GetRequiredService<IMessageChatRepositorio>();

                try
                {
                    await db.Crear(mens);

                    await db.SaveAll(cancelation: stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error persisting message {MessageId}", mens.Message);
                }
            }
        }
    }
}
