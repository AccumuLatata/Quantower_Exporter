using System.Text.Json;
using Exporter.Core;
using Xunit;

namespace ElliottWave
{

public static class HoldLabel
{
    public const string Proposal = "Proposal";
    public const string Held = "Held";
    public const string NeedsReview = "Held, needs review";
    public const string Complete = "Held, complete";
    public const string Scenario = "Scenario";

    // Mirrors EW: public static string? Name(CountSet counts) — typed to this assembly's CountSet stand-in.
    public static string? Name(FakeCountSet counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        return counts.Label;
    }

    public static string? Name(object counts)
    {
        object? label = counts.GetType().GetProperty("Label")?.GetValue(counts);
        return label as string ?? Proposal;
    }
}

public enum CountSlot
{
    Primary,
    Alternate,
}

public sealed class FakePattern
{
    public string? Family { get; set; }
    public string? Direction { get; set; }
    public string? Degree { get; set; }
    public string? Phase { get; set; }
    public string? Status { get; set; }
    public double InvalidationPrice { get; set; }
    public string? InvalidationRule { get; set; }
}

public sealed class FakeHeld
{
    public DateTime HoldTimeUtc { get; set; }
}

public sealed class FakeCountSet
{
    public string Label { get; set; } = HoldLabel.Proposal;
    public FakePattern? Primary { get; set; }
    public FakePattern? Alternate { get; set; }
    public FakeHeld? Held { get; set; }
    public FakePattern? HeldPattern { get; set; }
    public FakePattern? ScenarioPattern { get; set; }
    public bool ScenarioHeld { get; set; }
    public bool HoldNeedsReview { get; set; }
    public string? SelectedScenarioId { get; set; }

    public FakePattern? Choose(string? choice) => choice == "Alternate" ? Alternate : Primary;

    public FakePattern? Choose(CountSlot slot) => slot == CountSlot.Alternate ? Alternate : Primary;

    public FakePattern? Shown(string? choice) => ScenarioPattern ?? (Held is not null ? HeldPattern : Choose(choice));

    public FakePattern? Shown(CountSlot slot) => ScenarioPattern ?? (Held is not null ? HeldPattern : Choose(slot));
}

/// <summary>
/// Shown returns the hold while Choose and the flag fields point at Primary.
/// Proves the resolver calls Shown instead of reimplementing the chart ternary.
/// </summary>
public sealed class ShownHoldChoosePrimaryCountSet
{
    public string Label { get; set; } = HoldLabel.Held;
    public FakePattern? Primary { get; set; }
    public FakePattern? HeldPattern { get; set; }
    public FakeHeld? Held { get; set; }
    public FakePattern? ScenarioPattern { get; set; }
    public bool ScenarioHeld { get; set; }
    public bool HoldNeedsReview { get; set; }

    public FakePattern? Choose(string? choice) => Primary;

    public FakePattern? Shown(string? choice) => HeldPattern;
}

public sealed class ChooseOnlyCountSet
{
    public FakePattern? Primary { get; set; }

    public FakePattern? Choose(string? choice) => choice == "Alternate" ? null : Primary;
}
}

namespace Exporter.Core.Tests
{

public class ElliottShownResolverTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [Fact]
    public void Resolver_calls_Shown_not_Choose_when_scenario_held_and_proposal_differ()
    {
        var proposal = Impulse("Primary", 100);
        var held = Impulse("HeldImpulse", 90);
        var scenario = Zigzag("ScenarioZigzag", 80);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Scenario",
            Primary = proposal,
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc) },
            HeldPattern = held,
            ScenarioPattern = scenario,
            SelectedScenarioId = "scenario-1"
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.True(resolved.UsedShown);
        Assert.Same(scenario, resolved.Pattern);
        Assert.NotSame(proposal, resolved.Pattern);
        Assert.NotSame(held, resolved.Pattern);
        Assert.Equal(ElliottContract.ShownV1, resolved.Contract);
        Assert.Equal(ElliottContract.SourceScenario, resolved.Source);
        Assert.Equal("Scenario", resolved.HoldLabel);
        Assert.True(resolved.Frozen);
        Assert.Equal("scenario-1", resolved.ScenarioId);
    }

    [Fact]
    public void Shown_returning_held_is_used_when_Choose_returns_primary()
    {
        var primary = Impulse("Primary", 100);
        var held = Impulse("HeldImpulse", 90);
        var counts = new ElliottWave.ShownHoldChoosePrimaryCountSet
        {
            Label = "Held",
            Primary = primary,
            ScenarioPattern = primary,
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc) },
            HeldPattern = held
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.True(resolved.UsedShown);
        Assert.Same(held, resolved.Pattern);
        Assert.NotSame(primary, resolved.Pattern);
        Assert.Equal(ElliottContract.ShownV1, resolved.Contract);
        Assert.Equal(ElliottContract.SourceHeld, resolved.Source);
        Assert.Equal("Held", resolved.HoldLabel);
        Assert.Null(resolved.Frozen);
    }

    [Fact]
    public void After_hold_ends_published_counts_return_the_proposal()
    {
        var proposal = Impulse("Primary", 100);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Proposal",
            Primary = proposal
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.True(resolved.UsedShown);
        Assert.Same(proposal, resolved.Pattern);
        Assert.Equal(ElliottContract.SourceProposal, resolved.Source);
        Assert.Null(resolved.Frozen);
        Assert.Null(resolved.HeldSince);
        Assert.False(ElliottContract.IsShownSample(new ElliottSlice { Published = true }));
        Assert.True(ElliottContract.IsShownSample(ToSlice(resolved, proposal)));
    }

    [Fact]
    public void Scenario_selected_while_a_different_count_is_held()
    {
        var held = Impulse("HeldImpulse", 90);
        var scenario = Zigzag("ScenarioZigzag", 80);
        var since = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Scenario",
            Primary = Impulse("Primary", 100),
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = since },
            HeldPattern = held,
            ScenarioPattern = scenario,
            ScenarioHeld = false,
            SelectedScenarioId = "other-origin"
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.Same(scenario, resolved.Pattern);
        Assert.Equal(ElliottContract.SourceScenario, resolved.Source);
        Assert.True(resolved.Frozen);
        Assert.Null(resolved.ScenarioHeld);
        Assert.Equal(since, resolved.HeldSince);
        Assert.NotEqual(ElliottContract.SourceHeld, resolved.Source);
    }

    [Fact]
    public void Frozen_hold_uses_HeldPattern_and_marks_review()
    {
        var held = Impulse("HeldImpulse", 90);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Held, needs review",
            Primary = Impulse("Primary", 100),
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc) },
            HeldPattern = held,
            HoldNeedsReview = true
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.Same(held, resolved.Pattern);
        Assert.NotSame(counts.Primary, resolved.Pattern);
        Assert.Equal(ElliottContract.SourceHeld, resolved.Source);
        Assert.True(resolved.Frozen);
        Assert.True(resolved.HoldNeedsReview);
        Assert.Equal("Held, needs review", resolved.HoldLabel);
    }

    [Fact]
    public void Held_complete_is_held_source_and_not_frozen()
    {
        var held = Impulse("HeldImpulse", 90);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Held, complete",
            Primary = Impulse("Primary", 100),
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc) },
            HeldPattern = held
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.Same(held, resolved.Pattern);
        Assert.Equal(ElliottContract.SourceHeld, resolved.Source);
        Assert.Equal("Held, complete", resolved.HoldLabel);
        Assert.Null(resolved.Frozen);
        Assert.Null(resolved.HoldNeedsReview);
    }

    [Fact]
    public void Held_without_HeldPattern_is_not_published_and_does_not_stamp_shown_v1()
    {
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Held, needs review",
            Primary = Impulse("Primary", 100),
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc) },
            HeldPattern = null,
            HoldNeedsReview = true
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.True(resolved.UsedShown);
        Assert.Null(resolved.Pattern);
        Assert.Null(resolved.Contract);
        Assert.Null(resolved.Source);
        Assert.False(ElliottContract.IsShownSample(ToSlice(resolved, null)));
        Assert.False(HubComplete(ToSlice(resolved, null), published: false));
    }

    [Fact]
    public void No_count_leaves_the_row_unpublished()
    {
        var counts = new ElliottWave.FakeCountSet { Label = "Proposal" };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.True(resolved.UsedShown);
        Assert.Null(resolved.Pattern);
        Assert.Null(resolved.Contract);
        Assert.False(HubComplete(ToSlice(resolved, null), published: false));
    }

    [Fact]
    public void Proposal_only_keeps_the_old_keys_and_adds_shown_v1()
    {
        var proposal = Impulse("Primary", 100);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Proposal",
            Primary = proposal
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);
        ElliottSlice shown = ToSlice(resolved, proposal);
        shown.Reading = "Primary";
        shown.Published = true;

        var chooseOnly = new ElliottSlice
        {
            Published = true,
            Reading = "Primary",
            Family = proposal.Family,
            Direction = proposal.Direction,
            Degree = proposal.Degree,
            Phase = proposal.Phase,
            Status = proposal.Status,
            InvalidationPrice = proposal.InvalidationPrice,
            InvalidationRule = proposal.InvalidationRule
        };

        JsonElement shownJson = ElliottJson(shown);
        JsonElement gold = ElliottJson(chooseOnly);
        foreach (string key in new[] { "family", "direction", "degree", "phase", "status", "invalidationPrice", "invalidationRule", "reading" })
            Assert.True(JsonElement.DeepEquals(gold.GetProperty(key), shownJson.GetProperty(key)), key);

        Assert.Equal(ElliottContract.ShownV1, shownJson.GetProperty("contract").GetString());
        Assert.Equal(ElliottContract.SourceProposal, shownJson.GetProperty("source").GetString());
        Assert.Same(proposal, resolved.Pattern);
    }

    [Fact]
    public void Choose_fallback_does_not_stamp_shown_v1()
    {
        var proposal = Impulse("Primary", 100);
        var counts = new ElliottWave.ChooseOnlyCountSet { Primary = proposal };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);
        ElliottSlice slice = ToSlice(resolved, proposal);
        slice.Published = true;

        Assert.False(resolved.UsedShown);
        Assert.Same(proposal, resolved.Pattern);
        Assert.Null(resolved.Contract);
        Assert.Null(resolved.Source);
        Assert.False(ElliottContract.IsShownSample(slice));
        JsonElement json = ElliottJson(slice);
        Assert.False(json.TryGetProperty("contract", out _));
        Assert.False(json.TryGetProperty("source", out _));
        Assert.True(HubComplete(slice, published: true));
    }

    [Fact]
    public void Shown_slot_overload_selects_alternate_when_lattice_id_is_empty()
    {
        var primary = Impulse("Primary", 100);
        var alternate = Zigzag("AlternateZigzag", 70);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Proposal",
            Primary = primary,
            Alternate = alternate
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, null, ElliottWave.CountSlot.Alternate);

        Assert.True(resolved.UsedShown);
        Assert.Same(alternate, resolved.Pattern);
        Assert.NotSame(primary, resolved.Pattern);
        Assert.Equal(ElliottContract.SourceProposal, resolved.Source);
    }

    [Fact]
    public void Source_comes_from_HoldLabel_Name_not_from_count_flags()
    {
        var held = Impulse("HeldImpulse", 90);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Scenario",
            Primary = Impulse("Primary", 100),
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc) },
            HeldPattern = held,
            ScenarioPattern = null,
            ScenarioHeld = false
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);

        Assert.Same(held, resolved.Pattern);
        Assert.Equal(ElliottContract.SourceScenario, resolved.Source);
        Assert.Equal("Scenario", resolved.HoldLabel);
        Assert.True(resolved.Frozen);
    }

    [Fact]
    public void Hub_complete_does_not_require_shown_v1()
    {
        var hub = new SnapshotHub();
        var t0 = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);
        hub.PublishRjbo(new RjboSlice
        {
            ClosedBarOpenUtc = t0,
            InstanceFound = true,
            ContractReady = true,
            TradeCount = 4
        });
        hub.PublishTrend(new TrendSlice { ClosedBarOpenUtc = t0 });
        hub.PublishElliott(new ElliottSlice { ClosedBarOpenUtc = t0, Published = true, InvalidationPrice = 90 });

        CombinedRow row = hub.Build(ChartRole.Rjbo1m, t0, 100, "BTCUSDT_SWAP", t0.AddMinutes(1));
        Assert.True(row.Complete);
        Assert.False(ElliottContract.IsShownSample(row.Elliott));
    }

    [Fact]
    public void Writer_omits_new_keys_and_never_writes_frozen_false()
    {
        string path = Path.Combine(Path.GetTempPath(), "exporter-shown-" + Guid.NewGuid().ToString("N") + ".jsonl");
        try
        {
            var writer = new JsonlWriter(path);
            writer.Append(new CombinedRow
            {
                Elliott = new ElliottSlice
                {
                    Published = true,
                    Family = "Impulse"
                }
            });
            writer.Append(new CombinedRow
            {
                Elliott = new ElliottSlice
                {
                    Published = true,
                    Family = "Impulse",
                    Contract = ElliottContract.ShownV1,
                    Source = ElliottContract.SourceProposal,
                    Frozen = true,
                    HeldSince = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc)
                }
            });

            string[] lines = File.ReadAllLines(path);
            JsonElement first = JsonDocument.Parse(lines[0]).RootElement.GetProperty("elliott");
            Assert.False(first.TryGetProperty("contract", out _));
            Assert.False(first.TryGetProperty("source", out _));
            Assert.False(first.TryGetProperty("holdLabel", out _));
            Assert.False(first.TryGetProperty("frozen", out _));
            Assert.False(first.TryGetProperty("holdNeedsReview", out _));
            Assert.False(first.TryGetProperty("scenarioHeld", out _));
            Assert.False(first.TryGetProperty("scenarioId", out _));
            Assert.False(first.TryGetProperty("heldSince", out _));
            Assert.DoesNotContain("\"frozen\":false", lines[0], StringComparison.Ordinal);

            JsonElement second = JsonDocument.Parse(lines[1]).RootElement.GetProperty("elliott");
            Assert.Equal(ElliottContract.ShownV1, second.GetProperty("contract").GetString());
            Assert.Equal(ElliottContract.SourceProposal, second.GetProperty("source").GetString());
            Assert.True(second.GetProperty("frozen").GetBoolean());
            Assert.Equal("2026-06-01T14:00:00Z", second.GetProperty("heldSince").GetString());
        }
        finally
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void Scenario_held_maps_to_held_source()
    {
        var held = Impulse("HeldImpulse", 90);
        var counts = new ElliottWave.FakeCountSet
        {
            Label = "Held",
            Primary = Impulse("Primary", 100),
            Held = new ElliottWave.FakeHeld { HoldTimeUtc = new DateTime(2026, 6, 1, 14, 0, 0, DateTimeKind.Utc) },
            HeldPattern = held,
            ScenarioPattern = held,
            ScenarioHeld = true,
            SelectedScenarioId = "live-hold"
        };

        ElliottShownResolution resolved = ElliottShownResolver.Resolve(counts, "Primary", null);
        Assert.Same(held, resolved.Pattern);
        Assert.Equal(ElliottContract.SourceHeld, resolved.Source);
        Assert.True(resolved.ScenarioHeld);
        Assert.Equal("live-hold", resolved.ScenarioId);
        Assert.Null(resolved.Frozen);
    }

    private static ElliottWave.FakePattern Impulse(string family, double invalidation) => new()
    {
        Family = family,
        Direction = "Bullish",
        Degree = "Minor",
        Phase = "Wave3",
        Status = "Confirmed",
        InvalidationPrice = invalidation,
        InvalidationRule = "Extreme of wave 1"
    };

    private static ElliottWave.FakePattern Zigzag(string family, double invalidation) => new()
    {
        Family = family,
        Direction = "Bearish",
        Degree = "Minor",
        Phase = "Complete",
        Status = "Confirmed",
        InvalidationPrice = invalidation,
        InvalidationRule = "Origin of A"
    };

    private static bool HubComplete(ElliottSlice elliott, bool published)
    {
        var hub = new SnapshotHub();
        var t0 = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc);
        hub.PublishRjbo(new RjboSlice
        {
            ClosedBarOpenUtc = t0,
            InstanceFound = true,
            ContractReady = true,
            TradeCount = 4
        });
        hub.PublishTrend(new TrendSlice { ClosedBarOpenUtc = t0 });
        elliott.ClosedBarOpenUtc = t0;
        elliott.Published = published;
        hub.PublishElliott(elliott);
        return hub.Build(ChartRole.Rjbo1m, t0, 100, "BTCUSDT_SWAP", t0.AddMinutes(1)).Complete;
    }

    private static ElliottSlice ToSlice(ElliottShownResolution resolved, ElliottWave.FakePattern? pattern)
    {
        var slice = new ElliottSlice();
        ElliottShownResolver.ApplyMetadata(slice, resolved);
        if (pattern is not null)
        {
            slice.Family = pattern.Family;
            slice.Direction = pattern.Direction;
            slice.Degree = pattern.Degree;
            slice.Phase = pattern.Phase;
            slice.Status = pattern.Status;
            slice.InvalidationPrice = pattern.InvalidationPrice;
            slice.InvalidationRule = pattern.InvalidationRule;
        }
        return slice;
    }

    private static JsonElement ElliottJson(ElliottSlice slice)
    {
        string json = JsonSerializer.Serialize(new CombinedRow { Elliott = slice }, JsonOptions);
        return JsonDocument.Parse(json).RootElement.GetProperty("elliott");
    }
}
}
