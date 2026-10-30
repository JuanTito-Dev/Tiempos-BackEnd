using LosTiempos.Application.Dtos.YouTubeDtos;

namespace LosTiempos.Application.IServices
{
    public interface ILiveConnectionStatistics
    {
        Task<LiveStatisticsDto> TrackConnected(string connectionId);
        Task<LiveStatisticsDto?> TrackDisconnected(string connectionId);
        LiveStatisticsDto GetSnapshot();
        LiveStatisticsDto CaptureMinute();
        Task<LiveStatisticsDto> StartNewStreamTracking();
        Task<LiveStatisticsDto> StopStreamTracking();
    }
}
