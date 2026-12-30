using System.Reflection;

namespace Exporter.Core;

public sealed class ElliottShownResolution
{
    public object? Pattern { get; init; }
    public bool UsedShown { get; init; }
    public string? Contract { get; init; }
    public string? Source { get; init; }
    public string? HoldLabel { get; init; }
    public bool? Frozen { get; init; }
    public bool? HoldNeedsReview { get; init; }
    public bool? ScenarioHeld { get; init; }
    public string? ScenarioId { get; init; }
    public DateTime? HeldSince { get; init; }
}

/// <summary>
/// Calls CountSet.Shown when it exists. Source comes only from HoldLabel.Name.
/// Choose is a fallback for DLLs without Shown and never stamps shown-v1.
/// </summary>
public static class ElliottShownResolver
{
    public static ElliottShownResolution Resolve(object? counts, string? latticeId, object? slot)
    {
        if (counts is null)
            return new ElliottShownResolution();

        bool usedShown = TryShown(counts, latticeId, slot, out object? pattern);
        if (!usedShown)
            return new ElliottShownResolution { Pattern = Choose(counts, latticeId, slot) };

        if (pattern is null)
            return new ElliottShownResolution { UsedShown = true };

        string? holdLabel = ReadHoldLabel(counts);
        string? source = MapSource(holdLabel);
        if (source is null)
            return new ElliottShownResolution { Pattern = pattern, UsedShown = true, HoldLabel = holdLabel };

        bool holdNeedsReview = ReadBool(counts, "HoldNeedsReview");
        bool scenarioHeld = ReadBool(counts, "ScenarioHeld");
        bool frozen = (source == ElliottContract.SourceHeld && holdNeedsReview)
            || source == ElliottContract.SourceScenario;

        return new ElliottShownResolution
        {
            Pattern = pattern,
            UsedShown = true,
            Contract = ElliottContract.ShownV1,
            Source = source,
            HoldLabel = holdLabel,
            Frozen = frozen ? true : null,
            HoldNeedsReview = holdNeedsReview ? true : null,
            ScenarioHeld = scenarioHeld ? true : null,
            ScenarioId = ReadText(counts, "SelectedScenarioId"),
            HeldSince = ReadHeldSince(counts)
        };
    }

    public static void ApplyMetadata(ElliottSlice slice, ElliottShownResolution resolved)
    {
        slice.Contract = resolved.Contract;
        slice.Source = resolved.Source;
        slice.HoldLabel = resolved.HoldLabel;
        slice.Frozen = resolved.Frozen;
        slice.HoldNeedsReview = resolved.HoldNeedsReview;
        slice.ScenarioHeld = resolved.ScenarioHeld;
        slice.ScenarioId = resolved.ScenarioId;
        slice.HeldSince = resolved.HeldSince;
    }

    internal static string? MapSource(string? holdLabel)
    {
        if (string.IsNullOrWhiteSpace(holdLabel))
            return null;
        if (holdLabel == "Scenario")
            return ElliottContract.SourceScenario;
        if (holdLabel == "Proposal")
            return ElliottContract.SourceProposal;
        return ElliottContract.SourceHeld;
    }

    private static bool TryShown(object counts, string? latticeId, object? slot, out object? pattern)
    {
        pattern = null;
        Type type = counts.GetType();
        MethodInfo? shownByString = FindShown(type, typeof(string));
        MethodInfo? shownBySlot = slot is null ? null : FindShown(type, slot.GetType());
        if (shownByString is null && shownBySlot is null)
            return false;

        if (!string.IsNullOrWhiteSpace(latticeId) && shownByString is not null)
            pattern = shownByString.Invoke(counts, [latticeId]);
        else if (slot is not null && shownBySlot is not null)
            pattern = shownBySlot.Invoke(counts, [slot]);
        else if (shownByString is not null)
            pattern = shownByString.Invoke(counts, [latticeId]);
        else
            pattern = shownBySlot!.Invoke(counts, [slot]);
        return true;
    }

    private static object? Choose(object counts, string? latticeId, object? slot)
    {
        if (!string.IsNullOrWhiteSpace(latticeId))
        {
            MethodInfo? byChoice = counts.GetType().GetMethod("Choose", [typeof(string)]);
            return byChoice?.Invoke(counts, [latticeId]);
        }

        if (slot is null)
            return counts.GetType().GetProperty("Primary")?.GetValue(counts);

        MethodInfo? bySlot = counts.GetType().GetMethods()
            .FirstOrDefault(method => method.Name == "Choose"
                && method.GetParameters().Length == 1
                && method.GetParameters()[0].ParameterType == slot.GetType());
        return bySlot?.Invoke(counts, [slot]);
    }

    private static MethodInfo? FindShown(Type type, Type argument)
    {
        MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(method => method.Name == "Shown" && method.GetParameters().Length == 1)
            .ToArray();
        return methods.FirstOrDefault(method => method.GetParameters()[0].ParameterType == argument)
            ?? methods.FirstOrDefault(method => method.GetParameters()[0].ParameterType.IsAssignableFrom(argument));
    }

    private static string? ReadHoldLabel(object counts)
    {
        Type? holdLabelType = counts.GetType().Assembly.GetType("ElliottWave.HoldLabel");
        if (holdLabelType is null)
            return null;

        Type countsType = counts.GetType();
        MethodInfo[] names = holdLabelType.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.Name == "Name" && method.GetParameters().Length == 1)
            .ToArray();
        MethodInfo? name = names.FirstOrDefault(method => method.GetParameters()[0].ParameterType == countsType)
            ?? names.FirstOrDefault(method => method.GetParameters()[0].ParameterType.IsAssignableFrom(countsType));
        object? label = name?.Invoke(null, [counts]);
        return label as string;
    }

    private static bool ReadBool(object target, string property)
    {
        object? value = target.GetType().GetProperty(property)?.GetValue(target);
        return value is true;
    }

    private static string? ReadText(object target, string property)
    {
        string? text = target.GetType().GetProperty(property)?.GetValue(target) as string;
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static DateTime? ReadHeldSince(object counts)
    {
        object? held = counts.GetType().GetProperty("Held")?.GetValue(counts);
        if (held is null)
            return null;
        object? value = held.GetType().GetProperty("HoldTimeUtc")?.GetValue(held);
        if (value is not DateTime time)
            return null;
        if (time == default)
            return null;
        return time.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(time, DateTimeKind.Utc)
            : time.ToUniversalTime();
    }
}
