using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.Dtos.YouTubeDtos;
using LosTiempos.Domain.Entidades;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Application.IServices
{
    public interface IServicesYoutubeStreaming
    {
        public Task<TransmisionRespuestaDto> CrearTrasmision(CrearTrasmicionDto datos);

        public Task FinalizarTrasmision();

        Task<string> ObtenerLink();

        Task<StreamYt> ObtenerStreamActivo();

        Task<PagedResult<SteamGetDto>> ObtenerPaginado(PaginacionParametros datos);
    }
}
