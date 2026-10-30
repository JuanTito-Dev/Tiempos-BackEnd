namespace LosTiempos.Application.Dtos.YouTubeDtos
{
    public sealed record LiveConnectionSampleDto(DateTime TimestampUtc, int ConnectedCount);

    public sealed record LiveStatisticsDto(
        int ConnectedCount,
        int PeakConnectedCount,
        IReadOnlyList<LiveConnectionSampleDto> History);
}
