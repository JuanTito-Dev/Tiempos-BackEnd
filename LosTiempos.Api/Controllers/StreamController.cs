using LosTiempos.Application.Dtos.YouTubeDtos;
using LosTiempos.Application.IServices;
using LosTiempos.Application.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using LosTiempos.Application.Exceptions.DbExceptions;
using Microsoft.AspNetCore.Authorization;
using LosTiempos.Domain.TiposDatos;
using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using LosTiempos.Infrastructure.Services.ServicesWithOutInterface;

namespace LosTiempos.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = RolesType.Admin)]
    public class StreamController(IServicesYoutubeStreaming _service, IEstadoTransmisionService estadoTransmision, IHubContext<ChatHub> hub) : ControllerBase
    {

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Get()
        {
            var linkLive = await _service.ObtenerLink();

            return Ok(new {link = linkLive});
        }

        [HttpGet("/stream")]
        public async Task<IActionResult> GetAll()
        {
            var streeam = await _service.ObtenerStreamActivo();
            return Ok(streeam);
        }

        [HttpGet("all")]
        public async Task<PagedResult<SteamGetDto>> ObtenerStream([FromQuery] PaginacionParametros datos)
        {
            return await _service.ObtenerPaginado(datos);
        }

        [HttpPost]
        public async Task<IActionResult> CrearStream(CrearTrasmicionDto datos)
        {

            var nuevaTransmision = await _service.CrearTrasmision(datos);

            await hub.Clients.All.SendAsync("LiveInfo", await estadoTransmision.ObtenerEstado());

            return Ok(nuevaTransmision);
        }

        [HttpDelete]
        public async Task<IActionResult> Cerrar()
        {

            await _service.FinalizarTrasmision();
            await hub.Clients.All.SendAsync("LiveInfo", await estadoTransmision.ObtenerEstado());

            return Ok(new
            {
                menssgee = "Transmisión finalizada correctamente en YouTube.",
            });
        }
    }
}
