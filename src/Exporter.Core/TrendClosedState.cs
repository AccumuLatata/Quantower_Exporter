using TDSequential.Engine;

namespace Exporter.Core;

public static class TrendClosedState
{
    /// <summary>
    /// Recompute Trend Counter on closed bars only. The forming bar is excluded.
    /// closedCount is the number of bars that have already closed.
    /// </summary>
    public static TrendSlice Compute(int closedCount, Func<int, Bar> readBar, Func<int, DateTime> readTime, Func<int, double> readClose)
    {
        if (closedCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(closedCount));

        var adapter = new SequentialHistoryAdapter();
        adapter.Apply(closedCount, readBar);
        int bar = closedCount - 1;
        BarOutput at = adapter.Output.OutputAt(bar);

        double? support = null;
        double? resistance = null;
        foreach (TdstMark line in adapter.Output.Tdst)
        {
            if (line.StartBar > bar)
                continue;
            if (line.EndBar is int end && end < bar)
                continue;
            if (line.IsSupport)
                support = line.Price;
            else
                resistance = line.Price;
        }

        double? riskBuy = null;
        double? riskSell = null;
        int riskBuyBar = -1;
        int riskSellBar = -1;
        foreach (RiskMark line in adapter.Output.Risk)
        {
            if (line.Bar > bar || line.EndBar < bar)
                continue;
            if (line.Dir == Direction.Buy && line.Bar >= riskBuyBar)
            {
                riskBuy = line.Price;
                riskBuyBar = line.Bar;
            }
            else if (line.Dir == Direction.Sell && line.Bar >= riskSellBar)
            {
                riskSell = line.Price;
                riskSellBar = line.Bar;
            }
        }

        string? riskDirection = null;
        double? riskPrice = null;
        if (riskBuyBar >= 0 || riskSellBar >= 0)
        {
            bool buyIsLatest = riskBuyBar >= riskSellBar;
            riskDirection = buyIsLatest ? Direction.Buy.ToString() : Direction.Sell.ToString();
            riskPrice = buyIsLatest ? riskBuy : riskSell;
        }

        return new TrendSlice
        {
            ClosedBarOpenUtc = readTime(bar),
            Close = readClose(bar),
            ClosedBarIndex = bar,
            SetupDirection = at.Setup?.Dir.ToString(),
            SetupNumber = at.Setup?.Number,
            SetupPerfected = at.Setup?.Perfected ?? false,
            CountdownDirection = at.Countdown?.Dir.ToString(),
            CountdownText = at.Countdown?.Text,
            RecycleMarker = at.Recycle?.Marker,
            ActiveTdstSupport = support,
            ActiveTdstResistance = resistance,
            RiskPrice = riskPrice,
            RiskDirection = riskDirection,
            ActiveRiskBuy = riskBuy,
            ActiveRiskSell = riskSell
        };
    }
}
