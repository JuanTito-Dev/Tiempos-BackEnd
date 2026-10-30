using Google.Apis.YouTube.v3;
using Google.Apis.YouTube.v3.Data;
using LosTiempos.Application.Dtos.UtilidadesDto;
using LosTiempos.Application.Dtos.YouTubeDtos;
using LosTiempos.Application.Exceptions.DbExceptions;
using LosTiempos.Application.IRepositorio;
using LosTiempos.Application.IServices;
using LosTiempos.Domain.Entidades;
using LosTiempos.Domain.TiposDatos;
using LosTiempos.Infrastructure.Repositorio;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LosTiempos.Infrastructure.Services
{
    public class ServicesYoutubeStreaming : IServicesYoutubeStreaming
    {
        private readonly YouTubeService _servive;
        private readonly IStreamYtRepositorio _db;
        private readonly IEstadoTransmisionService _estadoTransmision;
        private readonly ILiveConnectionStatistics _liveConnectionStatistics;
        private readonly IChatUserBlockService _chatUserBlockService;

        public ServicesYoutubeStreaming(
            YouTubeService service,
            IStreamYtRepositorio db,
            IEstadoTransmisionService estadoTransmision,
            ILiveConnectionStatistics liveConnectionStatistics,
            IChatUserBlockService chatUserBlockService)
        {
            _servive = service;
            _db = db;
            _estadoTransmision = estadoTransmision;
            _liveConnectionStatistics = liveConnectionStatistics;
            _chatUserBlockService = chatUserBlockService;
        }

        public async Task<TransmisionRespuestaDto> CrearTrasmision(CrearTrasmicionDto datos)
        {
            if (await _db.ExisteRegistro()) throw new EntidadNotFoundException("Ya existe un stream activo");
            //Crear el BROADCAST
            var broadcast = new LiveBroadcast
            {
                Snippet = new LiveBroadcastSnippet
                {
                    Title = datos.Titulo,
                    Description = datos.Descripcion,
                    ScheduledStartTimeDateTimeOffset = datos.Inicio
                },
                Status = new LiveBroadcastStatus
                {
                    PrivacyStatus = "public" // Puede ser "public", "unlisted" o "private"
                },
                ContentDetails = new LiveBroadcastContentDetails
                {
                    // Habilita el inicio automático cuando OBS envíe señal
                    EnableAutoStart = true,
                    // Habilita el corte automático cuando detengas OBS
                    EnableAutoStop = true,
                    // (Opcional) Permite incrustar el video en tu web/iframe
                    EnableEmbed = true,

                    LatencyPreference = "ultraLow"
                }
            };

            var broadcastReuqest = _servive.LiveBroadcasts.Insert(broadcast, "snippet,status,contentDetails");

            var createBroadcast = await broadcastReuqest.ExecuteAsync();

            //Crear el stream

            var stream = new LiveStream
            {
                Snippet = new LiveStreamSnippet { Title = datos.Titulo },
                Cdn = new CdnSettings
                {
                    FrameRate = "60fps",
                    IngestionType = "rtmp",
                    Resolution = "1080p"
                }
            };

            var streamRequest = _servive.LiveStreams.Insert(stream, "snippet,cdn");

            var createdStream = await streamRequest.ExecuteAsync();

            // C) Vincular el Broadcast con el Stream
            var bindRequest = _servive.LiveBroadcasts.Bind(createBroadcast.Id, "id,contentDetails");
            bindRequest.StreamId = createdStream.Id;
            await bindRequest.ExecuteAsync();

            var streamYt = new StreamYt(
                nombre: datos.Titulo,
                Descripcion: datos.Descripcion,
                broactcast: createBroadcast.Id,
                watchUrl: $"https://www.youtube.com/watch?v={createBroadcast.Id}",
                embeUrl: $"https://www.youtube.com/embed/{createBroadcast.Id}",
                rtmServerUrl: createdStream.Cdn.IngestionInfo.IngestionAddress,
                streamkey: createdStream.Cdn.IngestionInfo.StreamName
                );

            await _db.Crear(streamYt);
            await _db.SaveAll();
            _chatUserBlockService.Clear();
            await _estadoTransmision.Activar(streamYt.embeUrl, streamYt.broadcastId);
            await _liveConnectionStatistics.StartNewStreamTracking();

            // D) Retornar todos los links necesarios
            return new TransmisionRespuestaDto {

                nombre = datos.Titulo,
                descripcion = datos.Descripcion,
                incio = streamYt.incio,
                BroadcastId = streamYt.broadcastId,
                WatchUrl = streamYt.watchUrl,
                RtmpServerUrl = streamYt.rtmpServerUrl,
                EmbeUrl = streamYt.ObtenerUrlEmbed(),
                StreamingKey = streamYt.streamingKey,
                Estado = EstadosYtType.activo
            };
        }

        public async Task<string> ObtenerLink()
        {
            return await _db.ObtenerLink();
        }

        public async Task<StreamYt> ObtenerStreamActivo()
        {
            var stream = await _db.BuscarStreamActivo();

            return stream;
        }


        public async Task<PagedResult<SteamGetDto>> ObtenerPaginado(PaginacionParametros datos)
        {
            return await _db.ObtenerPaginado(
                datos,
                r => new SteamGetDto
                {
                    broadcastId = r.broadcastId,
                    watchUrl = r.watchUrl,
                    nombre = r.nombre,
                    descripcion = r.descripcion,
                    incio = r.incio,
                    fin = r.fin,
                    Espectadores = r.Espectadores,
                    estado = r.estado

                },
                orden: q => q.OrderByDescending(x => x.incio)
                );
        }


        public async Task FinalizarTrasmision()
        {
            var stream = await _db.BuscarStreamActivo();

            // 1. Consultar en qué estado real se encuentra en YouTube
            var listRequest = _servive.LiveBroadcasts.List("status");

            listRequest.Id = stream.broadcastId;

            var response = await listRequest.ExecuteAsync();

            var broadcast = response.Items.FirstOrDefault();

            if (broadcast != null)
            {
                var estadoActual = broadcast.Status.LifeCycleStatus; // "created", "live", "complete", etc.

                if (estadoActual == "live" || estadoActual == "testing")
                {
                    // Transición normal si se transmitió video
                    var transmisionEnd = _servive.LiveBroadcasts.Transition(
                        LiveBroadcastsResource.TransitionRequest.BroadcastStatusEnum.Complete,
                        stream.broadcastId,
                        "id,status"
                    );
                    await transmisionEnd.ExecuteAsync();
                }
                else if (estadoActual == "created" || estadoActual == "ready")
                {
                    // Si nunca se transmitió nada, se elimina de YouTube en lugar de transicionar
                    var deleteRequest = _servive.LiveBroadcasts.Delete(stream.broadcastId);
                    await deleteRequest.ExecuteAsync();
                }
            }

            var espectadoresPico = _liveConnectionStatistics.GetSnapshot().PeakConnectedCount;
            stream.Finalizar(espectadoresPico);

            await _db.SaveAll();
            await _estadoTransmision.Finalizar(stream.embeUrl);
            await _liveConnectionStatistics.StopStreamTracking();
            _chatUserBlockService.Clear();
        }
    }
}
