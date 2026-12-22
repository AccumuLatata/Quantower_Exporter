using System.Collections;
using System.Reflection;
using TradingPlatform.BusinessLayer;
using TradingPlatform.BusinessLayer.Chart;

namespace Exporter.Quantower;

internal static class ChartIndicatorFinder
{
    public static Indicator? FindRjbo(IChart? chart, string symbol, string period)
    {
        if (chart is null)
            return null;

        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (Indicator indicator in Walk(chart, seen, 0))
        {
            if (!string.Equals(indicator.Name, "RJBO v5", StringComparison.Ordinal))
                continue;
            if (!string.Equals(indicator.Symbol?.Name, symbol, StringComparison.Ordinal))
                continue;
            string indicatorPeriod = indicator.HistoricalData?.Aggregation?.ToString() ?? "";
            if (period.Length > 0 && indicatorPeriod.Length > 0 && !string.Equals(indicatorPeriod, period, StringComparison.Ordinal))
                continue;
            return indicator;
        }

        return null;
    }

    private static IEnumerable<Indicator> Walk(object node, HashSet<object> seen, int depth)
    {
        if (depth > 6 || !seen.Add(node))
            yield break;

        if (node is Indicator indicator)
        {
            yield return indicator;
            yield break;
        }

        if (node is string || node.GetType().IsPrimitive)
            yield break;

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (PropertyInfo property in node.GetType().GetProperties(flags))
        {
            if (property.GetIndexParameters().Length != 0 || !property.CanRead)
                continue;
            object? value;
            try { value = property.GetValue(node); }
            catch { continue; }
            if (value is null)
                continue;
            foreach (Indicator found in WalkValue(value, seen, depth + 1))
                yield return found;
        }

        foreach (FieldInfo field in node.GetType().GetFields(flags))
        {
            object? value;
            try { value = field.GetValue(node); }
            catch { continue; }
            if (value is null)
                continue;
            foreach (Indicator found in WalkValue(value, seen, depth + 1))
                yield return found;
        }
    }

    private static IEnumerable<Indicator> WalkValue(object value, HashSet<object> seen, int depth)
    {
        if (value is Indicator || value is IChart || value is IChartWindow)
        {
            foreach (Indicator found in Walk(value, seen, depth))
                yield return found;
            yield break;
        }

        if (value is IEnumerable items and not string)
        {
            int n = 0;
            foreach (object? item in items)
            {
                if (item is null)
                    continue;
                if (item is Indicator || item is IChartWindow || item.GetType().Name.Contains("Indicator", StringComparison.Ordinal))
                {
                    foreach (Indicator found in Walk(item, seen, depth))
                        yield return found;
                }
                if (++n > 64)
                    break;
            }
        }
    }
}
