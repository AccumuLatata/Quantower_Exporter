using Exporter.Core;
using TDSequential.Engine;
using Xunit;

namespace Exporter.Core.Tests;

public class ExporterTests
{
    [Fact]
    public void CloseTracker_emits_previous_bar_only_when_a_later_bar_opens()
    {
        var tracker = new CloseTracker();
        var first = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);
        var second = first.AddMinutes(1);

        Assert.Null(tracker.Observe(first));
        Assert.Null(tracker.Observe(first));
        Assert.Equal(first, tracker.Observe(second));
        Assert.Null(tracker.Observe(second));
    }

    [Fact]
    public void Hub_marks_row_incomplete_until_all_three_closed_states_exist()
    {
        var hub = new SnapshotHub();
        var t0 = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);

        hub.PublishRjbo(new RjboSlice
        {
            ClosedBarOpenUtc = t0,
            InstanceFound = true,
            ContractReady = true,
            TradeCount = 4,
            S1Score = 61
        });

        CombinedRow missing = hub.Build(ChartRole.Rjbo1m, t0, 100, "BTCUSDT_SWAP", t0.AddMinutes(1));
        Assert.False(missing.Complete);
        Assert.True(missing.TrendStale);
        Assert.True(missing.ElliottStale);

        hub.PublishTrend(new TrendSlice { ClosedBarOpenUtc = t0, SetupNumber = 3 });
        hub.PublishElliott(new ElliottSlice
        {
            ClosedBarOpenUtc = t0,
            Published = true,
            InvalidationPrice = 90
        });

        CombinedRow ready = hub.Build(ChartRole.Rjbo1m, t0, 100, "BTCUSDT_SWAP", t0.AddMinutes(1));
        Assert.True(ready.Complete);
        Assert.Equal(61, ready.Rjbo!.S1Score);
        Assert.Equal(90, ready.Elliott!.InvalidationPrice);
    }

    [Fact]
    public void Hub_marks_rjbo_incomplete_without_orderflow()
    {
        var hub = new SnapshotHub();
        var t0 = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);
        hub.PublishRjbo(new RjboSlice { ClosedBarOpenUtc = t0, InstanceFound = true, ContractReady = true, TradeCount = 0 });
        hub.PublishTrend(new TrendSlice { ClosedBarOpenUtc = t0 });
        hub.PublishElliott(new ElliottSlice { ClosedBarOpenUtc = t0, Published = true });

        CombinedRow row = hub.Build(ChartRole.Trend5m, t0, 100, "BTCUSDT_SWAP", t0.AddMinutes(5));
        Assert.False(row.Complete);
        Assert.False(row.Rjbo!.HasOrderflow);
    }

    [Fact]
    public void Elliott_lookup_treats_btc_symbol_spellings_as_the_same_chart()
    {
        Assert.True(ElliottLookup.SameSymbol("BTC/USDT", "BTCUSDT"));
        Assert.True(ElliottLookup.LooksLikeThirtyMinutes("Time - 30 Minutes"));
        Assert.False(ElliottLookup.LooksLikeThirtyMinutes("Time - 5 Minutes"));
    }

    [Fact]
    public void Chart_timeframe_selects_the_exporter_role()
    {
        Assert.True(ChartRoleInfo.TryFromBarSpacing(TimeSpan.FromMinutes(1), out ChartRole one));
        Assert.Equal(ChartRole.Rjbo1m, one);
        Assert.True(ChartRoleInfo.TryFromBarSpacing(TimeSpan.FromMinutes(5), out ChartRole five));
        Assert.Equal(ChartRole.Trend5m, five);
        Assert.True(ChartRoleInfo.TryFromBarSpacing(TimeSpan.FromMinutes(30), out ChartRole thirty));
        Assert.Equal(ChartRole.Elliott30m, thirty);
        Assert.False(ChartRoleInfo.TryFromBarSpacing(TimeSpan.FromMinutes(15), out _));
    }

    [Fact]
    public void Stale_uses_each_indicators_own_period()
    {
        var open = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);
        Assert.False(SnapshotHub.IsStale(open, ChartRole.Elliott30m, open.AddMinutes(60)));
        Assert.True(SnapshotHub.IsStale(open, ChartRole.Elliott30m, open.AddMinutes(60).AddSeconds(1)));
        Assert.True(SnapshotHub.IsStale(open, ChartRole.Rjbo1m, open.AddMinutes(3)));
    }

    [Fact]
    public void Legacy_rjbo_lines_keep_the_old_score_fields()
    {
        var slice = new RjboSlice();
        RjboContract.Apply(slice, ["S1 Score", "S2 Score", "High Threshold", "Low Threshold", "Mid", "Zone Active"], line => line switch
        {
            0 => 61,
            1 => 55,
            5 => 100,
            _ => 0
        });

        Assert.Equal(RjboContract.Legacy, slice.Contract);
        Assert.True(slice.ContractReady);
        Assert.Equal(61, slice.S1Score);
        Assert.Equal(100, slice.ZoneActive);
        Assert.Null(slice.BreakoutScore);
    }

    [Fact]
    public void Current_rjbo2_lines_are_not_stored_as_the_old_score()
    {
        var slice = new RjboSlice();
        RjboContract.Apply(slice, ["Decision Confidence", "Diagnostic Score", "High Threshold", "Low Threshold", "Mid", "Phase Active", "Breakout Score"], line => line switch
        {
            0 => 40,
            1 => 72,
            5 => 100,
            6 => 68,
            _ => null
        });

        Assert.Equal(RjboContract.Rjbo2, slice.Contract);
        Assert.False(slice.ContractReady);
        Assert.Null(slice.S1Score);
        Assert.Null(slice.ZoneActive);
        Assert.Equal(40, slice.Confidence);
        Assert.Equal(68, slice.BreakoutScore);
        Assert.Contains("Linien 7 bis 11", slice.MissingReason);
    }

    [Fact]
    public void Rjbo2_decision_lines_decode_boundary_and_evidence()
    {
        var slice = new RjboSlice();
        RjboContract.Apply(slice, Rjbo2Names(), line => line switch
        {
            0 => 70,
            1 => 44,
            5 => 100,
            6 => 28,
            7 => 1,
            8 => 1,
            9 => 2,
            10 => 1,
            11 => 2,
            _ => null
        });

        Assert.True(slice.ContractReady);
        Assert.Equal("Rotation", slice.Decision);
        Assert.Equal("Approach", slice.Phase);
        Assert.Equal("Lower", slice.Boundary);
        Assert.Equal("ROT", slice.DecisionMarker);
        Assert.Equal("Full", slice.EvidenceQuality);
    }

    [Fact]
    public void Hub_marks_rjbo2_incomplete_until_the_decision_lines_exist()
    {
        var hub = new SnapshotHub();
        var t0 = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);
        var slice = new RjboSlice { ClosedBarOpenUtc = t0, InstanceFound = true, TradeCount = 3 };
        RjboContract.Apply(slice, ["Decision Confidence", "Diagnostic Score", "High Threshold", "Low Threshold", "Mid", "Phase Active", "Breakout Score"], line => 50);
        hub.PublishRjbo(slice);
        hub.PublishTrend(new TrendSlice { ClosedBarOpenUtc = t0 });
        hub.PublishElliott(new ElliottSlice { ClosedBarOpenUtc = t0, Published = true });

        CombinedRow row = hub.Build(ChartRole.Rjbo1m, t0, 100, "BTCUSDT_SWAP", t0.AddMinutes(1));
        Assert.False(row.Complete);
        Assert.False(row.Rjbo!.ContractReady);
    }

    [Fact]
    public void Writer_appends_one_json_line_per_row()
    {
        string path = Path.Combine(Path.GetTempPath(), "exporter-test-" + Guid.NewGuid().ToString("N") + ".jsonl");
        try
        {
            var writer = new JsonlWriter(path);
            writer.Append(new CombinedRow { Symbol = "BTCUSDT_SWAP", Trigger = "1m", Complete = false });
            writer.Append(new CombinedRow { Symbol = "BTCUSDT_SWAP", Trigger = "5m", Complete = true });
            string[] lines = File.ReadAllLines(path);
            Assert.Equal(2, lines.Length);
            Assert.Contains("BTCUSDT_SWAP", lines[0]);
            Assert.Contains("\"complete\":true", lines[1]);
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void Trend_closed_state_ignores_a_later_forming_bar()
    {
        Bar[] bars =
        [
            new(10, 11, 9, 10),
            new(10, 12, 10, 11),
            new(11, 13, 11, 12),
            new(12, 14, 12, 13),
            new(13, 15, 13, 14),
            new(14, 16, 14, 15),
            new(15, 40, 15, 39)
        ];

        TrendSlice closed = TrendClosedState.Compute(
            6,
            i => bars[i],
            i => new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc).AddMinutes(5 * i),
            i => bars[i].Close);

        TrendSlice withForming = TrendClosedState.Compute(
            7,
            i => bars[i],
            i => new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc).AddMinutes(5 * i),
            i => bars[i].Close);

        Assert.Equal(6, closed.ClosedBarIndex + 1);
        Assert.Equal(15, closed.Close);
        Assert.NotEqual(closed.Close, withForming.Close);
    }

    [Fact]
    public void Trend_closed_state_keeps_buy_risk_for_twelve_bars_after_countdown_13()
    {
        Bar[] bars = FallingBars(80);
        var adapter = new SequentialHistoryAdapter();
        adapter.Apply(bars.Length, i => bars[i]);

        RiskMark? risk = adapter.Output.Risk.Find(line => line.Dir == Direction.Buy);
        Assert.NotNull(risk);

        TrendSlice onThirteen = Compute(bars, risk.Bar + 1);
        TrendSlice stillActive = Compute(bars, risk.EndBar + 1);
        TrendSlice expired = Compute(bars, risk.EndBar + 2);

        Assert.Equal(risk.Price, onThirteen.RiskPrice);
        Assert.Equal("Buy", onThirteen.RiskDirection);
        Assert.Equal(risk.Price, onThirteen.ActiveRiskBuy);
        Assert.Null(onThirteen.ActiveRiskSell);

        Assert.Equal(risk.Price, stillActive.ActiveRiskBuy);
        Assert.Equal(risk.Price, stillActive.RiskPrice);

        Assert.Null(expired.ActiveRiskBuy);
        Assert.Null(expired.RiskPrice);
        Assert.Null(expired.RiskDirection);
    }

    [Fact]
    public void Trend_closed_state_keeps_sell_risk_for_twelve_bars_after_countdown_13()
    {
        Bar[] bars = RisingBars(80);
        var adapter = new SequentialHistoryAdapter();
        adapter.Apply(bars.Length, i => bars[i]);

        RiskMark? risk = adapter.Output.Risk.Find(line => line.Dir == Direction.Sell);
        Assert.NotNull(risk);

        TrendSlice stillActive = Compute(bars, risk.EndBar + 1);
        TrendSlice expired = Compute(bars, risk.EndBar + 2);

        Assert.Equal(risk.Price, stillActive.ActiveRiskSell);
        Assert.Equal("Sell", stillActive.RiskDirection);
        Assert.Null(expired.ActiveRiskSell);
        Assert.Null(expired.RiskPrice);
    }

    private static string[] Rjbo2Names() =>
    [
        "Decision Confidence", "Diagnostic Score", "High Threshold", "Low Threshold", "Mid", "Phase Active", "Breakout Score",
        "Decision", "Phase", "Boundary", "Decision Marker", "Evidence Quality"
    ];

    private static TrendSlice Compute(Bar[] bars, int closedCount)
    {
        return TrendClosedState.Compute(
            closedCount,
            i => bars[i],
            i => new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc).AddMinutes(5 * i),
            i => bars[i].Close);
    }

    private static Bar[] FallingBars(int count)
    {
        var bars = new Bar[count];
        for (int i = 0; i < count; i++)
        {
            // A rise first, so the later decline can print the bearish flip that unlocks the buy setup.
            double close = i < 12 ? 100 + i : 111 - (i - 12);
            bars[i] = i < 12
                ? new Bar(close - 0.4, close + 0.5, close - 0.5, close)
                : new Bar(close + 0.3, close + 0.4, close - 0.2, close);
        }
        return bars;
    }

    private static Bar[] RisingBars(int count)
    {
        var bars = new Bar[count];
        for (int i = 0; i < count; i++)
        {
            double close = i < 12 ? 200 - i : 189 + (i - 12);
            bars[i] = i < 12
                ? new Bar(close + 0.4, close + 0.5, close - 0.5, close)
                : new Bar(close - 0.3, close + 0.2, close - 0.4, close);
        }
        return bars;
    }
}
