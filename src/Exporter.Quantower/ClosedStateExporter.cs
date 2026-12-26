using System.Drawing;
using Exporter.Core;
using TradingPlatform.BusinessLayer;

namespace Exporter.Quantower;

public sealed class ClosedStateExporter : Indicator
{
    private static readonly object Gate = new();
    private static SnapshotHub Hub { get; } = new();
    private static JsonlWriter? Writer;
    private static string? WriterPath;

    [InputParameter("Rolle wird vom Chart gesetzt: 1m, 5m, 30m", 10, 0, 2, 1, 0)]
    public int RoleSetting = 0;

    [InputParameter("Ausgabeordner", 20)]
    public string OutputDirectory = @"C:\Users\frich\Documents\QuantowerExport";

    private readonly CloseTracker _tracker = new();
    private readonly RjboCloseGate _rjboGate = new();
    private readonly object _tradeGate = new();
    private int _tradeCount;
    private double _buyVolume;
    private double _sellVolume;
    private DateTime? _pendingElliottCloseUtc;
    private double _pendingElliottClose;
    private int _elliottPaintAttempts;

    public ClosedStateExporter()
    {
        Name = "BTC Closed Exporter";
        Description = "Schreibt geschlossene Staende von RJBO, Trend Counter und Elliott. Sendet keine Orders.";
        SeparateWindow = false;
        AddLineSeries("exporter_hidden", Color.Transparent, 0, LineStyle.Solid);
    }

    private bool _tradesHooked;

    protected override void OnInit()
    {
        HookTradesIfNeeded();
    }

    protected override void OnClear()
    {
        UnhookTrades();
        _rjboGate.Reset();
        lock (_tradeGate)
        {
            _tradeCount = 0;
            _buyVolume = 0;
            _sellVolume = 0;
        }
    }

    public override void Dispose()
    {
        UnhookTrades();
        base.Dispose();
    }

    protected override void OnUpdate(UpdateArgs args)
    {
        SetValue(0);
        if (Count < 2 || HistoricalData is null)
            return;

        bool historical = args != null && args.Reason == UpdateReason.HistoricalBar;

        if (!TryChartRole(out ChartRole role))
            return;

        HookTradesIfNeeded();

        DateTime latestOpen = DateTime.SpecifyKind(Time(0), DateTimeKind.Utc);
        DateTime? closedOpen = _tracker.Observe(latestOpen);
        if (historical)
            return;

        if (role == ChartRole.Rjbo1m)
        {
            if (closedOpen is DateTime closed)
            {
                int closedOffset = FindOffset(closed);
                if (closedOffset < 0)
                    return;

                RjboCloseGate.ClosedBar frozen = CaptureClosedBar(closed, Close(closedOffset));
                foreach (RjboCloseGate.ClosedBar due in _rjboGate.OnClosedBar(frozen, ProbeRjbo()))
                    PublishRjbo(due);
            }
            else
                TryFlushPendingRjbo();
            return;
        }

        if (closedOpen is null)
            return;

        int offset = FindOffset(closedOpen.Value);
        if (offset < 0)
            return;

        if (role == ChartRole.Trend5m)
            PublishTrend(closedOpen.Value, offset);
        else
        {
            _pendingElliottCloseUtc = closedOpen.Value;
            _pendingElliottClose = Close(offset);
            _elliottPaintAttempts = 0;
            return;
        }

        WriteRow(role, closedOpen.Value, Close(offset));
    }

    public override void OnPaintChart(PaintChartEventArgs args)
    {
        base.OnPaintChart(args);
        if (!TryChartRole(out ChartRole role))
            return;

        if (role == ChartRole.Rjbo1m)
        {
            TryFlushPendingRjbo();
            return;
        }

        if (role != ChartRole.Elliott30m)
            return;

        if (_pendingElliottCloseUtc is null)
        {
            if (Hub.HasPublishedElliott || Count < 2)
                return;

            DateTime closedOpen = DateTime.SpecifyKind(Time(1), DateTimeKind.Utc);
            ElliottSlice current = ElliottSharedReader.Read(SymbolName(), PeriodName(), closedOpen, Close(1));
            if (current.Published)
                Hub.PublishElliott(current);
            return;
        }

        ElliottSlice slice = ElliottSharedReader.Read(SymbolName(), PeriodName(), _pendingElliottCloseUtc.Value, _pendingElliottClose);
        _elliottPaintAttempts++;
        if (!slice.Published && _elliottPaintAttempts < 40)
            return;

        Hub.PublishElliott(slice);
        DateTime closed = _pendingElliottCloseUtc.Value;
        double close = _pendingElliottClose;
        _pendingElliottCloseUtc = null;
        WriteRow(ChartRole.Elliott30m, closed, close);
    }

    private void TryFlushPendingRjbo()
    {
        if (!_rjboGate.HasPending)
            return;
        if (_rjboGate.TryFlush(ProbeRjbo(), out RjboCloseGate.ClosedBar closed))
            PublishRjbo(closed);
    }

    private RjboCloseGate.Readiness ProbeRjbo()
    {
        Indicator? rjbo = ChartIndicatorFinder.FindRjbo(CurrentChart, SymbolName(), PeriodName());
        if (rjbo is null)
            return RjboCloseGate.Readiness.NotFound;
        if (!RjboProcessedBar.TryRead(rjbo, out DateTime processed))
            return RjboCloseGate.Readiness.Legacy;
        return RjboCloseGate.Readiness.Processed(processed);
    }

    private RjboCloseGate.ClosedBar CaptureClosedBar(DateTime closedOpen, double close)
    {
        lock (_tradeGate)
        {
            var frozen = new RjboCloseGate.ClosedBar(
                closedOpen,
                close,
                _tradeCount,
                _buyVolume,
                _sellVolume);
            _tradeCount = 0;
            _buyVolume = 0;
            _sellVolume = 0;
            return frozen;
        }
    }

    private void PublishRjbo(RjboCloseGate.ClosedBar closed)
    {
        var slice = new RjboSlice
        {
            ClosedBarOpenUtc = closed.ClosedOpenUtc,
            Close = closed.Close,
            TradeCount = closed.TradeCount,
            BuyVolume = closed.BuyVolume,
            SellVolume = closed.SellVolume
        };

        Indicator? rjbo = ChartIndicatorFinder.FindRjbo(CurrentChart, SymbolName(), PeriodName());
        if (rjbo is null)
        {
            slice.InstanceFound = false;
            slice.MissingReason = "RJBO v5 wurde auf diesem Chart nicht gefunden.";
        }
        else
        {
            slice.InstanceFound = true;
            int offset = FindOffset(closed.ClosedOpenUtc);
            if (offset < 0)
                slice.MissingReason = "Geschlossener Balken ist in der Historie nicht mehr zu finden.";
            else
                RjboContract.Apply(slice, ReadLineNames(rjbo), line => ReadLine(rjbo, offset, line));
        }

        Hub.PublishRjbo(slice);
        WriteRow(ChartRole.Rjbo1m, closed.ClosedOpenUtc, closed.Close);
    }

    private void PublishTrend(DateTime closedOpen, int closedOffset)
    {
        int closedIndex = (Count - 1) - closedOffset;
        int closedCount = closedIndex + 1;
        TrendSlice slice = TrendClosedState.Compute(
            closedCount,
            abs => new TDSequential.Engine.Bar(Open(OffsetOf(abs)), High(OffsetOf(abs)), Low(OffsetOf(abs)), Close(OffsetOf(abs))),
            abs => DateTime.SpecifyKind(Time(OffsetOf(abs)), DateTimeKind.Utc),
            abs => Close(OffsetOf(abs)));
        slice.ClosedBarOpenUtc = closedOpen;
        Hub.PublishTrend(slice);
    }

    private void WriteRow(ChartRole role, DateTime closedOpen, double close)
    {
        CombinedRow row = Hub.Build(role, closedOpen, close, SymbolName(), DateTime.UtcNow);
        WriterFor().Append(row);
    }

    private JsonlWriter WriterFor()
    {
        string path = Path.Combine(OutputDirectory, "btc-closed.jsonl");
        lock (Gate)
        {
            if (Writer is null || WriterPath != path)
            {
                Writer = new JsonlWriter(path);
                WriterPath = path;
            }
            return Writer;
        }
    }

    private void OnNewLast(Symbol symbol, Last last)
    {
        if (last is null || !TryChartRole(out ChartRole role) || role != ChartRole.Rjbo1m)
            return;
        lock (_tradeGate)
        {
            _tradeCount++;
            if (last.AggressorFlag == AggressorFlag.Buy)
                _buyVolume += last.Size;
            else if (last.AggressorFlag == AggressorFlag.Sell)
                _sellVolume += last.Size;
        }
    }

    private int FindOffset(DateTime closedOpenUtc)
    {
        for (int offset = 0; offset < Count; offset++)
        {
            DateTime open = DateTime.SpecifyKind(Time(offset), DateTimeKind.Utc);
            if (open == closedOpenUtc)
                return offset;
        }
        return -1;
    }

    private int OffsetOf(int absolute) => (Count - 1) - absolute;

    private bool TryChartRole(out ChartRole role)
    {
        role = default;
        if (Count < 2)
            return false;

        DateTime latest = DateTime.SpecifyKind(Time(0), DateTimeKind.Utc);
        DateTime previous = DateTime.SpecifyKind(Time(1), DateTimeKind.Utc);
        return ChartRoleInfo.TryFromBarSpacing(latest - previous, out role);
    }

    private void HookTradesIfNeeded()
    {
        if (_tradesHooked || Symbol is null || !TryChartRole(out ChartRole role) || role != ChartRole.Rjbo1m)
            return;
        Symbol.NewLast += OnNewLast;
        _tradesHooked = true;
    }

    private void UnhookTrades()
    {
        if (!_tradesHooked || Symbol is null)
            return;
        Symbol.NewLast -= OnNewLast;
        _tradesHooked = false;
    }

    private string SymbolName() => Symbol?.Name ?? "";

    private string PeriodName() => HistoricalData?.Aggregation?.ToString() ?? "";

    private static string[] ReadLineNames(Indicator indicator)
    {
        object? series = ReadMember(indicator, "LinesSeries") ?? ReadMember(indicator, "Lines");
        if (series is not System.Collections.IEnumerable items)
            return [];

        var names = new List<string>();
        foreach (object? item in items)
        {
            if (item is null)
            {
                names.Add("");
            }
            else
            {
                names.Add(ReadMember(item, "Name") as string ?? "");
            }

            if (names.Count > 32)
                break;
        }

        return names.ToArray();
    }

    private static double? ReadLine(Indicator indicator, int offset, int line)
    {
        try
        {
            double value = indicator.GetValue(offset, line);
            if (double.IsNaN(value) || double.IsInfinity(value))
                return null;
            return value;
        }
        catch
        {
            return null;
        }
    }

    private static object? ReadMember(object target, string name)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        try
        {
            var property = target.GetType().GetProperty(name, flags);
            if (property is not null && property.GetIndexParameters().Length == 0)
                return property.GetValue(target);
            return target.GetType().GetField(name, flags)?.GetValue(target);
        }
        catch
        {
            return null;
        }
    }
}
