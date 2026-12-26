using System.Collections.Concurrent;
using Exporter.Core;
using Xunit;

namespace Exporter.Core.Tests;

public class RjboCloseGateTests
{
    private static readonly DateTime T = new(2026, 12, 26, 21, 32, 0, DateTimeKind.Utc);
    private static readonly DateTime TMinus1 = T.AddMinutes(-1);
    private static readonly DateTime TPlus1 = T.AddMinutes(1);

    private static RjboCloseGate.ClosedBar Bar(
        DateTime open,
        double close = 49148.2,
        int trades = 12,
        double buy = 3.5,
        double sell = 1.25) =>
        new(open, close, trades, buy, sell);

    [Fact]
    public void Rjbo_already_scored_the_closed_bar_publishes_on_the_same_NewBar()
    {
        var gate = new RjboCloseGate();
        var closed = Bar(T, close: 49148.2, trades: 8);

        IReadOnlyList<RjboCloseGate.ClosedBar> due = gate.OnClosedBar(
            closed,
            RjboCloseGate.Readiness.Processed(T));

        Assert.Single(due);
        Assert.Equal(closed, due[0]);
        Assert.False(gate.HasPending);
    }

    [Fact]
    public void Exporter_first_on_NewBar_waits_until_rjbo_has_scored_the_closed_bar()
    {
        var gate = new RjboCloseGate();
        var closed = Bar(T, close: 49148.2, trades: 8, buy: 2, sell: 1);

        IReadOnlyList<RjboCloseGate.ClosedBar> onClose = gate.OnClosedBar(
            closed,
            RjboCloseGate.Readiness.Processed(TMinus1));

        Assert.Empty(onClose);
        Assert.True(gate.HasPending);

        Assert.False(gate.TryFlush(RjboCloseGate.Readiness.Processed(TMinus1), out _));
        Assert.True(gate.HasPending);

        Assert.True(gate.TryFlush(RjboCloseGate.Readiness.Processed(T), out RjboCloseGate.ClosedBar flushed));
        Assert.Equal(closed, flushed);
        Assert.Equal(49148.2, flushed.Close);
        Assert.Equal(8, flushed.TradeCount);
        Assert.Equal(2, flushed.BuyVolume);
        Assert.Equal(1, flushed.SellVolume);
        Assert.False(gate.HasPending);
    }

    [Fact]
    public void First_paint_after_rjbo_scores_is_enough_without_waiting_for_a_tick()
    {
        var gate = new RjboCloseGate();
        gate.OnClosedBar(Bar(T), RjboCloseGate.Readiness.Processed(TMinus1));

        Assert.True(gate.TryFlush(RjboCloseGate.Readiness.Processed(T), out RjboCloseGate.ClosedBar flushed));
        Assert.Equal(T, flushed.ClosedOpenUtc);
    }

    [Fact]
    public void Legacy_rjbo_without_watermark_defers_the_close_event_and_flushes_on_the_next_callback()
    {
        var gate = new RjboCloseGate();
        var closed = Bar(T, trades: 4);

        Assert.Empty(gate.OnClosedBar(closed, RjboCloseGate.Readiness.Legacy));
        Assert.True(gate.HasPending);

        Assert.True(gate.TryFlush(RjboCloseGate.Readiness.Legacy, out RjboCloseGate.ClosedBar flushed));
        Assert.Equal(closed, flushed);
        Assert.Equal(4, flushed.TradeCount);
    }

    [Fact]
    public void Missing_rjbo_does_not_wait()
    {
        var gate = new RjboCloseGate();
        var closed = Bar(T);

        IReadOnlyList<RjboCloseGate.ClosedBar> due = gate.OnClosedBar(closed, RjboCloseGate.Readiness.NotFound);

        Assert.Single(due);
        Assert.Equal(closed, due[0]);
        Assert.False(gate.HasPending);
    }

    [Fact]
    public void Pending_bar_flushes_immediately_if_rjbo_is_removed()
    {
        var gate = new RjboCloseGate();
        gate.OnClosedBar(Bar(T), RjboCloseGate.Readiness.Processed(TMinus1));

        Assert.True(gate.TryFlush(RjboCloseGate.Readiness.NotFound, out RjboCloseGate.ClosedBar flushed));
        Assert.Equal(T, flushed.ClosedOpenUtc);
    }

    [Fact]
    public void Frozen_trade_counters_and_close_survive_later_bars_and_ticks()
    {
        var gate = new RjboCloseGate();
        var first = Bar(T, close: 49148.2, trades: 11, buy: 4.2, sell: 0.8);

        gate.OnClosedBar(first, RjboCloseGate.Readiness.Processed(TMinus1));

        var later = Bar(TPlus1, close: 49183.3, trades: 99, buy: 50, sell: 40);
        IReadOnlyList<RjboCloseGate.ClosedBar> due = gate.OnClosedBar(
            later,
            RjboCloseGate.Readiness.Processed(T));

        Assert.Single(due);
        Assert.Equal(first, due[0]);
        Assert.Equal(11, due[0].TradeCount);
        Assert.Equal(4.2, due[0].BuyVolume);
        Assert.Equal(0.8, due[0].SellVolume);
        Assert.Equal(49148.2, due[0].Close);
        Assert.True(gate.HasPending);
        Assert.Equal(later, gate.Pending);
        Assert.Equal(99, gate.Pending!.Value.TradeCount);
        Assert.Equal(49183.3, gate.Pending.Value.Close);
    }

    [Fact]
    public void Next_bar_already_scored_publishes_the_overdue_bar_and_the_new_bar()
    {
        var gate = new RjboCloseGate();
        var first = Bar(T, trades: 11, buy: 4.2, sell: 0.8);
        gate.OnClosedBar(first, RjboCloseGate.Readiness.Processed(TMinus1));

        var later = Bar(TPlus1, close: 49183.3, trades: 99, buy: 50, sell: 40);
        IReadOnlyList<RjboCloseGate.ClosedBar> due = gate.OnClosedBar(
            later,
            RjboCloseGate.Readiness.Processed(TPlus1));

        Assert.Equal(2, due.Count);
        Assert.Equal(first, due[0]);
        Assert.Equal(11, due[0].TradeCount);
        Assert.Equal(later, due[1]);
        Assert.Equal(99, due[1].TradeCount);
        Assert.False(gate.HasPending);
    }

    [Fact]
    public void Next_bar_close_never_drops_a_pending_row_even_if_rjbo_is_still_behind()
    {
        var gate = new RjboCloseGate();
        var first = Bar(T, trades: 5);
        gate.OnClosedBar(first, RjboCloseGate.Readiness.Processed(TMinus1));

        IReadOnlyList<RjboCloseGate.ClosedBar> due = gate.OnClosedBar(
            Bar(TPlus1, trades: 7),
            RjboCloseGate.Readiness.Processed(TMinus1));

        Assert.Equal(first, due[0]);
        Assert.Equal(5, due[0].TradeCount);
        Assert.True(gate.HasPending);
        Assert.Equal(TPlus1, gate.Pending!.Value.ClosedOpenUtc);
        Assert.Equal(7, gate.Pending.Value.TradeCount);
    }

    [Fact]
    public void Never_processed_watermark_is_not_ready_until_the_attempt_budget()
    {
        var gate = new RjboCloseGate();
        gate.OnClosedBar(Bar(T), RjboCloseGate.Readiness.Processed(DateTime.MinValue));
        Assert.True(gate.HasPending);

        for (int i = 0; i < RjboCloseGate.MaxFlushAttempts - 1; i++)
            Assert.False(gate.TryFlush(RjboCloseGate.Readiness.Processed(DateTime.MinValue), out _));

        Assert.True(gate.TryFlush(RjboCloseGate.Readiness.Processed(DateTime.MinValue), out RjboCloseGate.ClosedBar flushed));
        Assert.Equal(T, flushed.ClosedOpenUtc);
        Assert.False(gate.HasPending);
    }

    [Fact]
    public void TryFlush_without_pending_is_a_noop()
    {
        var gate = new RjboCloseGate();
        Assert.False(gate.TryFlush(RjboCloseGate.Readiness.Processed(T), out _));
        Assert.Equal(0, gate.Attempts);
    }

    [Fact]
    public void Reset_drops_pending_without_publishing()
    {
        var gate = new RjboCloseGate();
        gate.OnClosedBar(Bar(T), RjboCloseGate.Readiness.Legacy);
        gate.Reset();
        Assert.False(gate.HasPending);
        Assert.False(gate.TryFlush(RjboCloseGate.Readiness.Legacy, out _));
    }

    [Fact]
    public void Ready_when_processed_time_matches_closed_open_ignoring_unspecified_kind()
    {
        var closed = Bar(DateTime.SpecifyKind(T, DateTimeKind.Unspecified));
        var readiness = RjboCloseGate.Readiness.Processed(T);

        Assert.True(RjboCloseGate.IsReady(closed, readiness, atCloseEvent: true));
        Assert.False(RjboCloseGate.IsReady(closed, RjboCloseGate.Readiness.Processed(TMinus1), atCloseEvent: true));
        Assert.True(RjboCloseGate.IsReady(closed, RjboCloseGate.Readiness.Processed(TPlus1), atCloseEvent: true));
    }

    [Fact]
    public void Legacy_is_not_ready_on_the_close_event_and_ready_afterwards()
    {
        var closed = Bar(T);
        Assert.False(RjboCloseGate.IsReady(closed, RjboCloseGate.Readiness.Legacy, atCloseEvent: true));
        Assert.True(RjboCloseGate.IsReady(closed, RjboCloseGate.Readiness.Legacy, atCloseEvent: false));
    }

    [Fact]
    public void Concurrent_TryFlush_claims_the_pending_bar_exactly_once()
    {
        var closed = Bar(T, close: 49148.2, trades: 8, buy: 2, sell: 1);
        var ready = RjboCloseGate.Readiness.Processed(T);

        for (int round = 0; round < 100; round++)
        {
            var gate = new RjboCloseGate();
            Assert.Empty(gate.OnClosedBar(closed, RjboCloseGate.Readiness.Processed(TMinus1)));

            const int callers = 16;
            var start = new Barrier(callers);
            var claimed = new ConcurrentBag<RjboCloseGate.ClosedBar>();
            var threads = new Thread[callers];
            for (int i = 0; i < callers; i++)
            {
                threads[i] = new Thread(() =>
                {
                    start.SignalAndWait();
                    if (gate.TryFlush(ready, out RjboCloseGate.ClosedBar flushed))
                        claimed.Add(flushed);
                });
                threads[i].IsBackground = true;
                threads[i].Start();
            }

            foreach (Thread thread in threads)
                thread.Join();

            Assert.Single(claimed);
            Assert.Equal(closed, claimed.Single());
            Assert.False(gate.HasPending);
            Assert.Equal(0, gate.Attempts);
        }
    }

    [Fact]
    public void Live_pairing_from_2026_12_26_does_not_attach_previous_bar_scores()
    {
        // Chart at 21:32Z Close=49148.2 had Confidence 1.24130. The exporter
        // previously wrote that Close with bar 21:31Z's 12.79433 because it
        // read RJBO before RJBO's NewBar SetValue.
        var gate = new RjboCloseGate();
        var closed2132 = Bar(T, close: 49148.2, trades: 20);

        Assert.Empty(gate.OnClosedBar(closed2132, RjboCloseGate.Readiness.Processed(TMinus1)));

        Assert.True(gate.TryFlush(RjboCloseGate.Readiness.Processed(T), out RjboCloseGate.ClosedBar flushed));
        Assert.Equal(T, flushed.ClosedOpenUtc);
        Assert.Equal(49148.2, flushed.Close);
        Assert.Equal(20, flushed.TradeCount);
    }
}

public class RjboProcessedBarTests
{
    [Fact]
    public void Reads_private_lastProcessedBarTime()
    {
        var t = new DateTime(2026, 12, 26, 21, 32, 0, DateTimeKind.Utc);
        Assert.True(RjboProcessedBar.TryRead(new Rjbo2Fake(t), out DateTime read));
        Assert.Equal(t, read);
    }

    [Fact]
    public void Prefers_lastProcessedBarTime_over_lastLiveBarTime()
    {
        var processed = new DateTime(2026, 12, 26, 21, 32, 0, DateTimeKind.Utc);
        var live = processed.AddMinutes(1);
        Assert.True(RjboProcessedBar.TryRead(new Rjbo2BothFake(processed, live), out DateTime read));
        Assert.Equal(processed, read);
    }

    [Fact]
    public void Falls_back_to_lastLiveBarTime()
    {
        var t = new DateTime(2026, 12, 26, 21, 32, 0, DateTimeKind.Utc);
        Assert.True(RjboProcessedBar.TryRead(new LiveOnlyFake(t), out DateTime read));
        Assert.Equal(t, read);
    }

    [Fact]
    public void Legacy_instance_without_watermark_is_not_readable()
    {
        Assert.False(RjboProcessedBar.TryRead(new LegacyFake(), out DateTime read));
        Assert.Equal(DateTime.MinValue, read);
    }

    [Fact]
    public void Public_property_watermark_is_readable()
    {
        var t = new DateTime(2026, 12, 26, 21, 32, 0, DateTimeKind.Utc);
        Assert.True(RjboProcessedBar.TryRead(new PropertyFake { LastProcessedBarTime = t }, out DateTime read));
        Assert.Equal(t, read);
    }

    [Fact]
    public void Unspecified_kind_is_treated_as_utc()
    {
        var unspecified = new DateTime(2026, 12, 26, 21, 32, 0, DateTimeKind.Unspecified);
        Assert.True(RjboProcessedBar.TryRead(new Rjbo2Fake(unspecified), out DateTime read));
        Assert.Equal(DateTimeKind.Utc, read.Kind);
        Assert.Equal(unspecified.Ticks, read.Ticks);
    }

    private sealed class Rjbo2Fake
    {
        private readonly DateTime _lastProcessedBarTime;
        public Rjbo2Fake(DateTime lastProcessedBarTime) => _lastProcessedBarTime = lastProcessedBarTime;
    }

    private sealed class Rjbo2BothFake
    {
        private readonly DateTime _lastProcessedBarTime;
        private readonly DateTime _lastLiveBarTime;
        public Rjbo2BothFake(DateTime processed, DateTime live)
        {
            _lastProcessedBarTime = processed;
            _lastLiveBarTime = live;
        }
    }

    private sealed class LiveOnlyFake
    {
        private readonly DateTime _lastLiveBarTime;
        public LiveOnlyFake(DateTime lastLiveBarTime) => _lastLiveBarTime = lastLiveBarTime;
    }

    private sealed class LegacyFake
    {
        public string Name { get; } = "RJBO v5";
    }

    private sealed class PropertyFake
    {
        public DateTime LastProcessedBarTime { get; init; }
    }
}
