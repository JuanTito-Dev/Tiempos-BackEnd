using LosTiempos.Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace LosTiempos.Api.Services
{
    public sealed class LiveHubHistoryWorker : BackgroundService
    {
        private readonly LiveHubStatistics _statistics;
        private readonly IHubContext<LiveHub> _hub;
        private readonly ILogger<LiveHubHistoryWorker> _logger;

        public LiveHubHistoryWorker(
            LiveHubStatistics statistics,
            IHubContext<LiveHub> hub,
            ILogger<LiveHubHistoryWorker> logger)
        {
            _statistics = statistics;
            _hub = hub;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var snapshot = _statistics.CaptureMinute();
                try
                {
                    await _hub.Clients.All.SendAsync("LiveStats", snapshot, stoppingToken);
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(exception, "No se pudo enviar el historial de conexiones del LiveHub.");
                }
            }
        }
    }
}
