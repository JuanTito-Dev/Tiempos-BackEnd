using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.Dtos.ChatMessageDtos;
using LosTiempos.Application.Dtos.UtilidadesDto;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Authorization;
using LosTiempos.Domain.TiposDatos;

namespace LosTiempos.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController(IMessageChatRepositorio _db, IStreamYtRepositorio _stream) : ControllerBase
    {
        [HttpGet("history")]
        public async Task<IActionResult> GetChatHistory([FromQuery] DateTime? before, [FromQuery] int Take = 50)
        {
            if (Take > 100) Take = 100;

            var stream = await _stream.BuscarStreamActivo();

            var message = await _db.GetRecentMessagesAsync(before, Take, stream.broadcastId);

            return Ok(message);
        }

        [HttpGet("history/stream/{broadcastId}")]
        [Authorize(Roles = RolesType.Admin)]
        public async Task<ActionResult<PagedResult<GetChatMessage>>> GetChatHistoryByBroadcast(
            string broadcastId,
            [FromQuery] PaginacionParametros pagination)
        {
            var history = await _db.ObtenerHistorialPaginado(pagination, broadcastId);
            return Ok(history);
        }
    }
}
