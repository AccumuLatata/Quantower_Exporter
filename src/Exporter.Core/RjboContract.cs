namespace Exporter.Core;

public static class RjboContract
{
    public const string Legacy = "rjbo-v5";
    public const string Rjbo2 = "rjbo2";

    public static void Apply(RjboSlice slice, IReadOnlyList<string> lineNames, Func<int, double?> readLine)
    {
        string? line0 = NameAt(lineNames, 0);
        string? line5 = NameAt(lineNames, 5);
        string? line6 = NameAt(lineNames, 6);

        if (IsRjbo2(line0, line6))
        {
            ApplyRjbo2(slice, lineNames, readLine);
            return;
        }

        if (IsLegacy(line0, line5))
        {
            ApplyLegacy(slice, readLine);
            return;
        }

        slice.ContractReady = false;
        slice.MissingReason = "RJBO-Linienvertrag ist unbekannt. Linie 0 und Linie 5 oder 6 tragen nicht die erwarteten Namen.";
    }

    private static void ApplyLegacy(RjboSlice slice, Func<int, double?> readLine)
    {
        slice.Contract = Legacy;
        slice.S1Score = readLine(0);
        slice.S2Score = readLine(1);
        slice.ZoneActive = readLine(5);
        if (slice.S1Score is null || slice.S2Score is null || slice.ZoneActive is null)
        {
            slice.ContractReady = false;
            slice.MissingReason = "Alter RJBO-Vertrag: S1 Score, S2 Score oder Zone Active fehlt.";
            return;
        }

        slice.ContractReady = true;
    }

    private static void ApplyRjbo2(RjboSlice slice, IReadOnlyList<string> lineNames, Func<int, double?> readLine)
    {
        slice.Contract = Rjbo2;
        slice.Confidence = readLine(0);
        slice.DiagnosticScore = readLine(1);
        slice.PhaseActive = readLine(5);
        slice.BreakoutScore = readLine(6);

        if (slice.Confidence is null || slice.DiagnosticScore is null || slice.PhaseActive is null || slice.BreakoutScore is null)
        {
            slice.ContractReady = false;
            slice.MissingReason = "RJBO2: Confidence, Diagnostic Score, Phase Active oder Breakout Score fehlt.";
            return;
        }

        if (!HasDecisionLines(lineNames))
        {
            slice.ContractReady = false;
            slice.MissingReason = "RJBO2 veroeffentlicht Decision, Phase, Boundary, Marker und EvidenceQuality noch nicht auf den Linien 7 bis 11.";
            return;
        }

        if (!TryCode(readLine(7), 0, 3, out int decision)
            || !TryCode(readLine(8), 0, 4, out int phase)
            || !TryCode(readLine(9), 0, 2, out int boundary)
            || !TryCode(readLine(10), 0, 5, out int marker)
            || !TryCode(readLine(11), 0, 2, out int evidence))
        {
            slice.ContractReady = false;
            slice.MissingReason = "RJBO2: Linie 7 bis 11 ist kein erlaubter Code.";
            return;
        }

        slice.Decision = DecisionName(decision);
        slice.Phase = PhaseName(phase);
        slice.Boundary = BoundaryName(boundary);
        slice.DecisionMarker = MarkerName(marker);
        slice.EvidenceQuality = EvidenceName(evidence);

        if (phase == 0 && decision != 0)
        {
            slice.ContractReady = false;
            slice.MissingReason = "RJBO2: Idle traegt eine Decision.";
            return;
        }

        slice.ContractReady = true;
    }

    private static bool IsRjbo2(string? line0, string? line6)
    {
        return string.Equals(line0, "Decision Confidence", StringComparison.Ordinal)
            || string.Equals(line6, "Breakout Score", StringComparison.Ordinal);
    }

    private static bool IsLegacy(string? line0, string? line5)
    {
        return string.Equals(line0, "S1 Score", StringComparison.Ordinal)
            && string.Equals(line5, "Zone Active", StringComparison.Ordinal);
    }

    private static bool HasDecisionLines(IReadOnlyList<string> lineNames)
    {
        return string.Equals(NameAt(lineNames, 7), "Decision", StringComparison.Ordinal)
            && string.Equals(NameAt(lineNames, 8), "Phase", StringComparison.Ordinal)
            && string.Equals(NameAt(lineNames, 9), "Boundary", StringComparison.Ordinal)
            && string.Equals(NameAt(lineNames, 10), "Decision Marker", StringComparison.Ordinal)
            && string.Equals(NameAt(lineNames, 11), "Evidence Quality", StringComparison.Ordinal);
    }

    private static string? NameAt(IReadOnlyList<string> lineNames, int index)
    {
        if (index < 0 || index >= lineNames.Count)
            return null;
        return lineNames[index];
    }

    private static bool TryCode(double? value, int min, int max, out int code)
    {
        code = 0;
        if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            return false;
        double rounded = Math.Round(value.Value);
        if (Math.Abs(value.Value - rounded) > 0.001)
            return false;
        code = (int)rounded;
        return code >= min && code <= max;
    }

    private static string DecisionName(int code) => code switch
    {
        0 => "None",
        1 => "Rotation",
        2 => "Breakout",
        _ => "Unresolved"
    };

    private static string PhaseName(int code) => code switch
    {
        0 => "Idle",
        1 => "Approach",
        2 => "Probe",
        3 => "Break",
        _ => "Run"
    };

    private static string BoundaryName(int code) => code switch
    {
        1 => "Upper",
        2 => "Lower",
        _ => "None"
    };

    private static string MarkerName(int code) => code switch
    {
        1 => "ROT",
        2 => "BRK",
        3 => "RUN",
        4 => "UNC",
        5 => "NRG",
        _ => "None"
    };

    private static string EvidenceName(int code) => code switch
    {
        1 => "Partial",
        2 => "Full",
        _ => "Insufficient"
    };
}
