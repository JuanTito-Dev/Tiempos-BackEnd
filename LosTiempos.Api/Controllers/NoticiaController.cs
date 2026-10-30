using LosTiempos.Application.Dtos.NoticiaFtos;
using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.IServices.INoticiaServicios;
using LosTiempos.Domain.Entidades;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace LosTiempos.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NoticiaController(IServiceCrearNoticia _services, INoticiaRepositorio _db) : ControllerBase
    {
        [HttpPost]
        [Authorize(Roles = RolesType.Admin)]
        public async Task<IActionResult> CrearNoticia(NoticiasCrearDto datos)
        {
            await _services.CrearModelo(datos.Url);

            return NoContent();
        }


        [HttpGet]
        public async Task<PagedResult<NoticiaGetDto>> Obtener([FromQuery] PaginacionParametros datos)
        {
            return await _db.ObtenerPaginado(
                datos,
                r => new NoticiaGetDto
                {
                    Titulo = r.Titulo,
                    Categoria = r.Categoria,
                    UrlImagen = r.UrlImagen,
                    Descripcion = r.Descripcion,
                    Fecha = r.Fecha,
                    Url = r.Url
                },
                orden: q => q.OrderByDescending(r => r.Fecha)
                );
        }


        [HttpGet("All")]
        [Authorize(Roles = RolesType.Admin)]
        public async Task<PagedResult<NoticiaGetAdminDto>> Admin([FromQuery] PaginacionParametros datos)
        {
            return await _db.ObtenerPaginado(
                datos,
                r => new NoticiaGetAdminDto
                {
                    Id = r.id,
                    Titulo = r.Titulo,
                    Categoria = r.Categoria,
                    UrlImagen = r.UrlImagen,
                    Descripcion = r.Descripcion,
                    Fecha = r.Fecha,
                    Url = r.Url
                },
                orden: q => q.OrderByDescending(r => r.Fecha)
                );
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = RolesType.Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            await _db.Delete(id);

            await _db.SaveAll();

            return NoContent();
        }
    }
}
