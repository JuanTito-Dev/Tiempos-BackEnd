using LosTiempos.Application.Dtos.NoticiaFtos;
using LosTiempos.Application.Dtos.ReelDtos;
using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.IServices.IReelServicios;
using LosTiempos.Domain.Entidades;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LosTiempos.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReelController(IReelRepositorio _db, IServiceCrearReel _reel) : ControllerBase
    {
        [HttpPost]
        //[Authorize(Roles = RolesType.Admin)]
        public async Task<IActionResult> Add(ReelCrearDto datos)
        {
            await _reel.CrearReel(datos.Url);

            return NoContent();
        }

        [HttpGet]
        public async Task<PagedResult<ReelGetDto>> Get([FromQuery] PaginacionParametros datos)
        {
            return await _db.ObtenerPaginado(
                datos,
                r => new ReelGetDto
                {
                    Link = r.Link,
                    Titulo = r.Titulo,
                    PortadaUrl = r.PortadaUrl,
                    TiktokVideoId = r.TiktokVideoId
                },
                orden: q => q.OrderBy(x => x.id)
                );
        }

        [HttpGet("All")]
        //[Authorize(Roles = RolesType.Admin)]
        public async Task<PagedResult<ReelGetAdminDto>> GetAdmin([FromQuery] PaginacionParametros datos)
        {
            return await _db.ObtenerPaginado(
                datos,
                r => new ReelGetAdminDto
                {
                    Id = r.id,
                    Link = r.Link,
                    PortadaUrl = r.PortadaUrl,
                    TiktokVideoId = r.TiktokVideoId
                }
                );
        }

        [HttpDelete("{id:int}")]
        //[Authorize(Roles = RolesType.Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            await _db.Delete(id);

            await _db.SaveAll();

            return NoContent();
        }
    }
}
