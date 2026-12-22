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

        Assembly? core = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == "ElliottWave.Core");
        if (core is null)
        {
            slice.MissingReason = "ElliottWave.Core ist in diesem Prozess nicht geladen.";
            return slice;
        }

        Type? sharedCounts = core.GetType("ElliottWave.SharedCounts");
        MethodInfo? read = sharedCounts?.GetMethod("Read", BindingFlags.Public | BindingFlags.Static);
        object? shared = read?.Invoke(null, [symbol, period]);
        if (shared is null)
        {
            slice.MissingReason = "Kein veroeffentlichter Elliott-Stand fuer dieses Symbol und diese Periode.";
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
