namespace Exporter.Core;

public sealed class SnapshotHub
{
    private readonly object _gate = new();
    private RjboSlice? _rjbo;
    private TrendSlice? _trend;
    private ElliottSlice? _elliott;

    public void PublishRjbo(RjboSlice slice)
    {
        lock (_gate) _rjbo = slice;
    }

    public void PublishTrend(TrendSlice slice)
    {
        lock (_gate) _trend = slice;
    }

    public void PublishElliott(ElliottSlice slice)
    {
        lock (_gate) _elliott = slice;
    }

    public bool HasPublishedElliott
    {
        get
        {
            lock (_gate) return _elliott is { Published: true };
        }
    }

    public CombinedRow Build(ChartRole trigger, DateTime triggerClosedBarOpenUtc, double triggerClose, string symbol, DateTime writtenUtc)
    {
        lock (_gate)
        {
            var row = new CombinedRow
            {
                WrittenUtc = writtenUtc,
                Trigger = ChartRoleInfo.Label(trigger),
                TriggerClosedBarOpenUtc = triggerClosedBarOpenUtc,
                TriggerClose = triggerClose,
                Symbol = symbol,
                Rjbo = _rjbo,
                Trend = _trend,
                Elliott = _elliott
            };

            row.RjboStale = IsStale(_rjbo?.ClosedBarOpenUtc, ChartRole.Rjbo1m, writtenUtc);
            row.TrendStale = IsStale(_trend?.ClosedBarOpenUtc, ChartRole.Trend5m, writtenUtc);
            row.ElliottStale = IsStale(_elliott?.ClosedBarOpenUtc, ChartRole.Elliott30m, writtenUtc);
            row.Complete = _rjbo is { InstanceFound: true, HasOrderflow: true, ContractReady: true }
                && _trend is not null
                && _elliott is { Published: true }
                && !row.RjboStale
                && !row.TrendStale
                && !row.ElliottStale;
            return row;
        }
    }

    public static bool IsStale(DateTime? closedBarOpenUtc, ChartRole role, DateTime writtenUtc)
    {
        if (closedBarOpenUtc is null)
            return true;

        // The closed bar stays current until the next bar of that period has itself closed.
        DateTime freshUntil = closedBarOpenUtc.Value + ChartRoleInfo.Period(role) + ChartRoleInfo.Period(role);
        return writtenUtc > freshUntil;
    }
}
