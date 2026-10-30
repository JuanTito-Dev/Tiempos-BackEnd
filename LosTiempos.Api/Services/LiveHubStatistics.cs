using LosTiempos.Api.Hubs;
using LosTiempos.Application.Dtos.YouTubeDtos;
using LosTiempos.Application.IServices;
using Microsoft.AspNetCore.SignalR;

namespace LosTiempos.Api.Services
{
    public sealed class LiveHubStatistics : ILiveConnectionStatistics
    {
        private readonly object _sync = new();
        private readonly HashSet<string> _connections = [];
        private readonly List<LiveConnectionSampleDto> _history = [];
        private int _peakConnectedCount;
        private bool _isTracking;
        private readonly IHubContext<LiveHub> _hub;
        private readonly ILogger<LiveHubStatistics> _logger;

        public LiveHubStatistics(IHubContext<LiveHub> hub, ILogger<LiveHubStatistics> logger)
        {
            _hub = hub;
            _logger = logger;
        }

        public async Task<LiveStatisticsDto> TrackConnected(string connectionId)
        {
            LiveStatisticsDto snapshot;
            lock (_sync)
            {
                _connections.Add(connectionId);
                if (_isTracking)
                {
                    _peakConnectedCount = Math.Max(_peakConnectedCount, _connections.Count);
                }
                snapshot = CreateSnapshot();
            }

            await BroadcastAsync(snapshot);
            return snapshot;
        }

        public async Task<LiveStatisticsDto?> TrackDisconnected(string connectionId)
        {
            LiveStatisticsDto? snapshot;
            lock (_sync)
            {
                snapshot = _connections.Remove(connectionId) ? CreateSnapshot() : null;
            }

            if (snapshot is not null)
            {
                await BroadcastAsync(snapshot);
            }
            return snapshot;
        }

        public LiveStatisticsDto CaptureMinute()
        {
            lock (_sync)
            {
                if (_isTracking)
                {
                    _history.Add(new LiveConnectionSampleDto(DateTime.UtcNow, _connections.Count));
                }
                return CreateSnapshot();
            }
        }

        public async Task<LiveStatisticsDto> StartNewStreamTracking()
        {
            LiveStatisticsDto snapshot;
            lock (_sync)
            {
                _history.Clear();
                _isTracking = true;
                _peakConnectedCount = _connections.Count;
                snapshot = CreateSnapshot();
            }

            await BroadcastAsync(snapshot);
            return snapshot;
        }

        public async Task<LiveStatisticsDto> StopStreamTracking()
        {
            LiveStatisticsDto snapshot;
            lock (_sync)
            {
                _isTracking = false;
                _history.Clear();
                _peakConnectedCount = 0;
                snapshot = CreateSnapshot();
            }

            await BroadcastAsync(snapshot);
            return snapshot;
        }

        public LiveStatisticsDto GetSnapshot()
        {
            lock (_sync)
            {
                return CreateSnapshot();
            }
        }

        private LiveStatisticsDto CreateSnapshot()
        {
            return new LiveStatisticsDto(
                _isTracking ? _connections.Count : 0,
                _isTracking ? _peakConnectedCount : 0,
                _isTracking ? _history.ToArray() : []);
        }

        private async Task BroadcastAsync(LiveStatisticsDto snapshot)
        {
            try
            {
                await _hub.Clients.All.SendAsync("LiveStats", snapshot);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "No se pudieron notificar las métricas de conexiones del live.");
            }
        }
    }
}
