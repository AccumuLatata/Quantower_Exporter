using System.Collections;
using System.Reflection;
using Exporter.Core;

namespace Exporter.Quantower;

internal static class ElliottSharedReader
{
    public static ElliottSlice Read(string symbol, string period, DateTime closedBarOpenUtc, double close)
    {
        var slice = new ElliottSlice
        {
            ClosedBarOpenUtc = closedBarOpenUtc,
            Close = close
        };

        Assembly? core = FindCore();
        if (core is null)
        {
            slice.MissingReason = "ElliottWave.Core ist in diesem Prozess nicht geladen.";
            return slice;
        }

        Type? sharedCounts = core.GetType("ElliottWave.SharedCounts");
        MethodInfo? read = sharedCounts?.GetMethod("Read", BindingFlags.Public | BindingFlags.Static);
        object? shared = read?.Invoke(null, [symbol, period]);
        if (shared is null)
            shared = FindPublished(sharedCounts, symbol, period);
        if (shared is null)
        {
            slice.MissingReason = MissingReason(sharedCounts, symbol, period);
            return slice;
        }

        object? counts = shared.GetType().GetProperty("Counts")?.GetValue(shared);
        object? slot = shared.GetType().GetProperty("Slot")?.GetValue(shared);
        string? latticeId = shared.GetType().GetProperty("LatticeId")?.GetValue(shared) as string;
        slice.Version = shared.GetType().GetProperty("Version")?.GetValue(shared) as long? ?? 0;
        slice.Reading = string.IsNullOrWhiteSpace(latticeId) ? slot?.ToString() : latticeId;

        object? pattern = Choose(counts, latticeId, slot);
        if (pattern is null)
        {
            slice.MissingReason = "Die gewaehlte Elliott-Lesart ist leer.";
            return slice;
        }

        slice.Published = true;
        slice.Family = pattern.GetType().GetProperty("Family")?.GetValue(pattern)?.ToString();
        slice.Direction = pattern.GetType().GetProperty("Direction")?.GetValue(pattern)?.ToString();
        slice.Degree = pattern.GetType().GetProperty("Degree")?.GetValue(pattern)?.ToString();
        slice.Phase = pattern.GetType().GetProperty("Phase")?.GetValue(pattern)?.ToString();
        slice.Status = pattern.GetType().GetProperty("Status")?.GetValue(pattern)?.ToString();
        slice.InvalidationRule = pattern.GetType().GetProperty("InvalidationRule")?.GetValue(pattern)?.ToString();
        object? invalidation = pattern.GetType().GetProperty("InvalidationPrice")?.GetValue(pattern);
        if (invalidation is double price && double.IsFinite(price))
            slice.InvalidationPrice = price;
        return slice;
    }

    private static Assembly? FindCore()
    {
        Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => assembly.GetName().Name == "ElliottWave.Core")
            .ToArray();
        foreach (Assembly assembly in loaded)
        {
            Type? sharedCounts = assembly.GetType("ElliottWave.SharedCounts");
            MethodInfo? published = sharedCounts?.GetMethod("PublishedCounts", BindingFlags.Public | BindingFlags.Static);
            if (published?.Invoke(null, null) is IEnumerable items && items.Cast<object>().Any())
                return assembly;
        }

        return loaded.FirstOrDefault();
    }

    private static object? FindPublished(Type? sharedCounts, string symbol, string period)
    {
        MethodInfo? published = sharedCounts?.GetMethod("PublishedCounts", BindingFlags.Public | BindingFlags.Static);
        if (published?.Invoke(null, null) is not IEnumerable items)
            return null;

        object[] counts = items.Cast<object>().ToArray();
        object? sameChart = counts.FirstOrDefault(item =>
            ElliottLookup.SameSymbol(Text(item, "Symbol"), symbol)
            && (string.Equals(Text(item, "Period"), period, StringComparison.Ordinal)
                || ElliottLookup.LooksLikeThirtyMinutes(Text(item, "Period"))));
        if (sameChart is not null)
            return sameChart;

        object[] sameSymbol = counts.Where(item => ElliottLookup.SameSymbol(Text(item, "Symbol"), symbol)).ToArray();
        if (sameSymbol.Length == 1)
            return sameSymbol[0];

        return counts.Length == 1 ? counts[0] : null;
    }

    private static string MissingReason(Type? sharedCounts, string symbol, string period)
    {
        MethodInfo? published = sharedCounts?.GetMethod("Published", BindingFlags.Public | BindingFlags.Static);
        string available = "";
        if (published?.Invoke(null, null) is IEnumerable items)
            available = string.Join(", ", items.Cast<object>().Select(item => item?.ToString()).Where(text => !string.IsNullOrWhiteSpace(text)));

        if (string.IsNullOrWhiteSpace(available))
            return "Kein veroeffentlichter Elliott-Stand. Gesucht: " + symbol + " " + period + ".";

        return "Kein veroeffentlichter Elliott-Stand fuer " + symbol + " " + period + ". Vorhanden: " + available + ".";
    }

    private static string Text(object item, string property) =>
        item.GetType().GetProperty(property)?.GetValue(item)?.ToString() ?? "";

    private static object? Choose(object? counts, string? latticeId, object? slot)
    {
        if (counts is null)
            return null;

        if (!string.IsNullOrWhiteSpace(latticeId))
        {
            MethodInfo? byChoice = counts.GetType().GetMethod("Choose", [typeof(string)]);
            return byChoice?.Invoke(counts, [latticeId]);
        }

        if (slot is null)
            return counts.GetType().GetProperty("Primary")?.GetValue(counts);

        MethodInfo? bySlot = counts.GetType().GetMethods()
            .FirstOrDefault(method => method.Name == "Choose" && method.GetParameters().Length == 1 && method.GetParameters()[0].ParameterType == slot.GetType());
        return bySlot?.Invoke(counts, [slot]);
    }
}
