using System.Text.Json.Serialization;

namespace Exporter.Core;

public sealed class RjboSlice
{
    public DateTime ClosedBarOpenUtc { get; set; }
    public double Close { get; set; }
    public string? Contract { get; set; }
    public bool ContractReady { get; set; }
    public double? S1Score { get; set; }
    public double? S2Score { get; set; }
    public double? ZoneActive { get; set; }
    public double? Confidence { get; set; }
    public double? DiagnosticScore { get; set; }
    public double? PhaseActive { get; set; }
    public double? BreakoutScore { get; set; }
    public string? Decision { get; set; }
    public string? Phase { get; set; }
    public string? Boundary { get; set; }
    public string? DecisionMarker { get; set; }
    public string? EvidenceQuality { get; set; }
    public bool InstanceFound { get; set; }
    public int TradeCount { get; set; }
    public double BuyVolume { get; set; }
    public double SellVolume { get; set; }
    public double Delta => BuyVolume - SellVolume;
    public bool HasOrderflow => TradeCount > 0;
    public string? MissingReason { get; set; }
}

public sealed class TrendSlice
{
    public DateTime ClosedBarOpenUtc { get; set; }
    public double Close { get; set; }
    public int ClosedBarIndex { get; set; }
    public string? SetupDirection { get; set; }
    public int? SetupNumber { get; set; }
    public bool SetupPerfected { get; set; }
    public string? CountdownDirection { get; set; }
    public string? CountdownText { get; set; }
    public string? RecycleMarker { get; set; }
    public double? ActiveTdstSupport { get; set; }
    public double? ActiveTdstResistance { get; set; }
    public double? RiskPrice { get; set; }
    public string? RiskDirection { get; set; }
    public double? ActiveRiskBuy { get; set; }
    public double? ActiveRiskSell { get; set; }
}

public sealed class ElliottSlice
{
    public DateTime ClosedBarOpenUtc { get; set; }
    public double Close { get; set; }
    public bool Published { get; set; }
    public string? Reading { get; set; }
    public string? Family { get; set; }
    public string? Direction { get; set; }
    public string? Degree { get; set; }
    public string? Phase { get; set; }
    public string? Status { get; set; }
    public double? InvalidationPrice { get; set; }
    public string? InvalidationRule { get; set; }
    public long Version { get; set; }
    public string? MissingReason { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Contract { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Source { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? HoldLabel { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Frozen { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? HoldNeedsReview { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ScenarioHeld { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ScenarioId { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? HeldSince { get; set; }
}

public sealed class CombinedRow
{
    public DateTime WrittenUtc { get; set; }
    public string Trigger { get; set; } = "";
    public DateTime TriggerClosedBarOpenUtc { get; set; }
    public string Symbol { get; set; } = "";
    public double TriggerClose { get; set; }
    public RjboSlice? Rjbo { get; set; }
    public TrendSlice? Trend { get; set; }
    public ElliottSlice? Elliott { get; set; }
    public bool RjboStale { get; set; }
    public bool TrendStale { get; set; }
    public bool ElliottStale { get; set; }
    public bool Complete { get; set; }
}
