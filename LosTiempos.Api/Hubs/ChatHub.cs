using LosTiempos.Api.Configuration;
using LosTiempos.Application.Dtos.ChatMessageDtos;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.IServices;
using LosTiempos.Domain.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace LosTiempos.Infrastructure.Services.ServicesWithOutInterface
{
    public class ChatHub : Hub
    {
        private readonly MessageQueueService _messageQueueService;
        private readonly ILogger<ChatHub> _logger;
        private readonly IStreamYtRepositorio _stream;
        private readonly IEstadoTransmisionService _estadoTransmision;
        private readonly ILiveConnectionStatistics _liveConnectionStatistics;
        private readonly IChatModerationService _chatModerationService;
        private readonly IChatUserBlockService _chatUserBlockService;

        private static readonly ConcurrentDictionary<string, DateTime> _lastMessageTime = new ConcurrentDictionary<string, DateTime>();
        private readonly ChatSettings _chat;

        public ChatHub(MessageQueueService messageQueueService, ILogger<ChatHub> logger, IStreamYtRepositorio _stream, IEstadoTransmisionService estadoTransmision, ILiveConnectionStatistics liveConnectionStatistics, IChatModerationService chatModerationService, IChatUserBlockService chatUserBlockService, IOptions<ChatSettings> chatOptions)
        {
            _chat = chatOptions.Value;
            _messageQueueService = messageQueueService;
            _logger = logger;
            this._stream = _stream;
            _estadoTransmision = estadoTransmision;
            _liveConnectionStatistics = liveConnectionStatistics;
            _chatModerationService = chatModerationService;
            _chatUserBlockService = chatUserBlockService;
        }

        [Authorize]
        public async Task SendMessage(string message)
        {
            try
            {
                if (!await _stream.ExisteRegistro()) return;

                // 1. Extraer claims usando la misma sintaxis que utilizas
                var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? Context.User?.FindFirstValue("sub");

                var userName = Context.User?.FindFirstValue("username");
                var avatarColor = Context.User?.FindFirstValue("avatarColor");

                if (!string.IsNullOrWhiteSpace(userName) && _chatUserBlockService.IsBlocked(userName))
                {
                    await Clients.Caller.SendAsync("Message", "No puedes enviar mensajes porque estás bloqueado en este chat.");
                    return;
                }

                // 2. Validación ESTRICТА: Si falta CUALQUIERA de los datos obligatorios, cortamos y notificamos
                if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(avatarColor))
                {
                    _logger.LogWarning("Intento de envío de mensaje con claims incompletos. ConnId: {ConnectionId}", Context.ConnectionId);

                    //await Clients.Caller.SendAsync("Message", "No se pudieron obtener los datos del usuario desde la sesión.");
                    return;
                }



                if (string.IsNullOrEmpty(message) || message.Length > _chat.MaxMessageLength)
                {
                    //await Clients.Caller.SendAsync("Message", "Mensaje inválido (máx. 1000 caracteres)");
                    return;
                }

                if (_chatModerationService.ContienePalabrasNoPermitidas(message))
                {
                    //await Clients.Caller.SendAsync("Message", "Tu mensaje contiene palabras no permitidas.");
                    return;
                }

                var conectId = Context.ConnectionId;

                var now = DateTime.UtcNow;

                if (_lastMessageTime.TryGetValue(userId, out var lasttime) && (now - lasttime).TotalMilliseconds < _chat.MinMillisecondsBetweenMessages)
                {
                    await Clients.Caller.SendAsync("Message", "Estás enviando mensajes muy rápido");
                    return;
                }

                _lastMessageTime[userId] = now;

                var messagechat = new GetChatMessage
                {
                    UserName = userName,
                    AvatarColor = avatarColor,
                    Fecha = now,
                    Message = message,
                };

                await Clients.All.SendAsync("RecibeMessage", messagechat);

                await _messageQueueService.EnqueueMessageAsync(messagechat, Guid.Parse(userId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en SendMessage, conexión {ConnectionId}", Context.ConnectionId);
                await Clients.Caller.SendAsync("Error", "No se pudo enviar el mensaje");
            }
        }

        public override async Task OnConnectedAsync()
        {
            _logger.LogInformation("Cliente conectado: {ConnectionId}", Context.ConnectionId);
            await _liveConnectionStatistics.TrackConnected(Context.ConnectionId);
            var estado = await _estadoTransmision.ObtenerEstado();
            await Clients.Caller.SendAsync("LiveInfo", estado);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await _liveConnectionStatistics.TrackDisconnected(Context.ConnectionId);

            var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Context.User?.FindFirstValue("sub");

            if (!string.IsNullOrEmpty(userId))
            {
                _lastMessageTime.TryRemove(userId, out _);
            }

            if (exception != null)
                _logger.LogWarning(exception, "Cliente desconectado con error: {ConnectionId}", Context.ConnectionId);
            else
                _logger.LogInformation("Cliente desconectado: {ConnectionId}", Context.ConnectionId);

            await base.OnDisconnectedAsync(exception);
        }
    }
}
