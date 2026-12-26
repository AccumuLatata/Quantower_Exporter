namespace Exporter.Core;

/// <summary>
/// Publishes a closed 1m bar only after RJBO has scored it, independent of
/// Quantower indicator attachment order. Trade counters and Close are frozen
/// at bar close so later ticks stay on the next bar.
/// </summary>
public sealed class RjboCloseGate
{
    public const int MaxFlushAttempts = 40;

    public readonly record struct ClosedBar(
        DateTime ClosedOpenUtc,
        double Close,
        int TradeCount,
        double BuyVolume,
        double SellVolume);

    public readonly struct Readiness
    {
        public bool InstanceFound { get; private init; }
        public bool HasProcessedBarTime { get; private init; }
        public DateTime LastProcessedBarUtc { get; private init; }

        public static Readiness NotFound { get; } = new() { InstanceFound = false };

        public static Readiness Legacy { get; } = new()
        {
            InstanceFound = true,
            HasProcessedBarTime = false
        };

        public static Readiness Processed(DateTime lastProcessedUtc) => new()
        {
            InstanceFound = true,
            HasProcessedBarTime = true,
            LastProcessedBarUtc = lastProcessedUtc
        };
    }

    private readonly object _gate = new();
    private ClosedBar? _pending;
    private int _attempts;

    public bool HasPending
    {
        get { lock (_gate) return _pending is not null; }
    }

    public ClosedBar? Pending
    {
        get { lock (_gate) return _pending; }
    }

    public int Attempts
    {
        get { lock (_gate) return _attempts; }
    }

    public void Reset()
    {
        lock (_gate)
        {
            _pending = null;
            _attempts = 0;
        }
    }

    /// <summary>
    /// A new 1m bar has opened. Snapshots in <paramref name="closed"/> are already
    /// frozen. A still-pending previous bar is always returned first so it is
    /// never dropped. The new bar is returned only when RJBO has already scored it.
    /// </summary>
    public IReadOnlyList<ClosedBar> OnClosedBar(ClosedBar closed, Readiness readiness)
    {
        lock (_gate)
        {
            var due = new List<ClosedBar>(2);
            if (_pending is { } pending)
            {
                due.Add(pending);
                _pending = null;
                _attempts = 0;
            }

            if (IsReady(closed, readiness, atCloseEvent: true))
                due.Add(closed);
            else
            {
                _pending = closed;
                _attempts = 0;
            }

            return due;
        }
    }

    /// <summary>
    /// Later NewTick or OnPaintChart. Returns true when the pending bar should
    /// be written now: RJBO has scored it, the instance is gone, legacy RJBO has
    /// had a later callback, or the attempt budget is exhausted.
    /// Quantower can run OnUpdate and OnPaintChart at the same time; the lock
    /// lets only one caller claim a pending bar.
    /// </summary>
    public bool TryFlush(Readiness readiness, out ClosedBar closed)
    {
        lock (_gate)
        {
            closed = default;
            if (_pending is null)
                return false;

            _attempts++;
            if (IsReady(_pending.Value, readiness, atCloseEvent: false) || _attempts >= MaxFlushAttempts)
            {
                closed = _pending.Value;
                _pending = null;
                _attempts = 0;
                return true;
            }

            return false;
        }
    }

    public static bool IsReady(ClosedBar closed, Readiness readiness, bool atCloseEvent)
    {
        if (!readiness.InstanceFound)
            return true;

        if (readiness.HasProcessedBarTime)
        {
            if (readiness.LastProcessedBarUtc == DateTime.MinValue)
                return false;

            DateTime processed = RjboProcessedBar.AsUtc(readiness.LastProcessedBarUtc);
            DateTime closedOpen = RjboProcessedBar.AsUtc(closed.ClosedOpenUtc);
            return processed >= closedOpen;
        }

        // Legacy RJBO v5 has no watermark. All NewBar handlers finish before the
        // next tick or paint, so a later callback is safe. The close event itself
        // is not: this exporter may run before RJBO on that same NewBar.
        return !atCloseEvent;
    }
}
