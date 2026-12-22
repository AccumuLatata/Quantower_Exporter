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

    /// <summary>
    /// The chart timeframe selects the role. A wrong Rolle setting must not
    /// publish RJBO from the 5m chart or Trend Counter from the 30m chart.
    /// </summary>
    public static bool TryFromBarSpacing(TimeSpan spacing, out ChartRole role)
    {
        if (spacing == TimeSpan.FromMinutes(1))
        {
            role = ChartRole.Rjbo1m;
            return true;
        }

        if (spacing == TimeSpan.FromMinutes(5))
        {
            role = ChartRole.Trend5m;
            return true;
        }

        if (spacing == TimeSpan.FromMinutes(30))
        {
            role = ChartRole.Elliott30m;
            return true;
        }

        role = default;
        return false;
    }
}
