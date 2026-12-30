namespace Exporter.Core;

public static class ElliottContract
{
    public const string ShownV1 = "shown-v1";
    public const string SourceProposal = "proposal";
    public const string SourceHeld = "held";
    public const string SourceScenario = "scenario";

    public static bool IsShownSample(ElliottSlice? slice) =>
        slice is { Contract: ShownV1 }
        && slice.Source is SourceProposal or SourceHeld or SourceScenario;
}
