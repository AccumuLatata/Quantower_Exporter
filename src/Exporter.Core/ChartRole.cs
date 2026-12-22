namespace Exporter.Core;

public enum ChartRole
{
    Rjbo1m,
    Trend5m,
    Elliott30m
}

public static class ChartRoleInfo
{
    public static TimeSpan Period(ChartRole role) => role switch
    {
        ChartRole.Rjbo1m => TimeSpan.FromMinutes(1),
        ChartRole.Trend5m => TimeSpan.FromMinutes(5),
        ChartRole.Elliott30m => TimeSpan.FromMinutes(30),
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };

    public static string Label(ChartRole role) => role switch
    {
        ChartRole.Rjbo1m => "1m",
        ChartRole.Trend5m => "5m",
        ChartRole.Elliott30m => "30m",
        _ => throw new ArgumentOutOfRangeException(nameof(role))
    };
}
