using LosTiempos.Application.Dtos.YouTubeDtos;

namespace LosTiempos.Application.IServices
{
    public interface IEstadoTransmisionService
    {
        Task<EstadoTransmisionDto> ObtenerEstado();
        Task Activar(string urlVideo, string broadcastIdYt);
        Task Finalizar(string urlVideo);
    }
}
