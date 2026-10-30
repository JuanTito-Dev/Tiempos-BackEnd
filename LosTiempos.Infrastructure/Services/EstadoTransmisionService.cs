using LosTiempos.Application.Dtos.YouTubeDtos;
using LosTiempos.Application.IServices;
using LosTiempos.Application.IRepositorio;
using Microsoft.Extensions.Caching.Memory;

namespace LosTiempos.Infrastructure.Services
{
    public sealed class EstadoTransmisionService : IEstadoTransmisionService
    {
        private const string CacheKey = "transmision:estado";
        private readonly IMemoryCache _cache;
        private readonly IStreamYtRepositorio _streams;

        public EstadoTransmisionService(IMemoryCache cache, IStreamYtRepositorio streams)
        {
            _cache = cache;
            _streams = streams;
        }

        public async Task<EstadoTransmisionDto> ObtenerEstado()
        {
            // La base de datos es la fuente de verdad para determinar si hay un live activo.
            var streamActivo = await _streams.ObtenerStreamActivoSiExiste();
            if (streamActivo is not null)
            {
                var estadoActivo = new EstadoTransmisionInterno(
                    streamActivo.ObtenerUrlEmbed(),
                    true,
                    streamActivo.broadcastId);

                _cache.Set(CacheKey, estadoActivo);
                return ToDto(estadoActivo);
            }

            // La caché se actualiza para reflejar transiciones, pero la BD determina
            // siempre cuál es el último live terminado (también tras reinicios).
            var ultimoStream = await _streams.ObtenerUltimo();
            var estadoFinal = ultimoStream is null
                ? new EstadoTransmisionInterno(string.Empty, false, null)
                : new EstadoTransmisionInterno(ultimoStream.ObtenerUrlEmbed(), false, null);

            _cache.Set(CacheKey, estadoFinal);
            return ToDto(estadoFinal);
        }

        public Task Activar(string urlVideo, string broadcastIdYt)
        {
            _cache.Set(CacheKey, new EstadoTransmisionInterno(urlVideo, true, broadcastIdYt));
            return Task.CompletedTask;
        }

        public Task Finalizar(string urlVideo)
        {
            _cache.Set(CacheKey, new EstadoTransmisionInterno(urlVideo, false, null));
            return Task.CompletedTask;
        }

        private static EstadoTransmisionDto ToDto(EstadoTransmisionInterno estado)
        {
            return new EstadoTransmisionDto(estado.UrlVideo, estado.IsLive);
        }
    }
}
