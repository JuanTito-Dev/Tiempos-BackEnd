using LosTiempos.Api.Services;
using LosTiempos.Domain.TiposDatos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LosTiempos.Api.Hubs
{
    [Authorize(Roles = RolesType.Admin)]
    public sealed class LiveHub : Hub
    {
        private readonly LiveHubStatistics _statistics;

        public LiveHub(LiveHubStatistics statistics)
        {
            _statistics = statistics;
        }

        public override async Task OnConnectedAsync()
        {
            await Clients.Caller.SendAsync("LiveStats", _statistics.GetSnapshot());
            await base.OnConnectedAsync();
        }
    }
}
