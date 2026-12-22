namespace TDSequential.Engine;

public readonly record struct Bar(double Open, double High, double Low, double Close);

public enum Direction
{
    None,
    Buy,
    Sell
}

public sealed class SetupMark
{
    public int Bar { get; init; }
    public Direction Dir { get; init; }
    public int Number { get; init; }
    public bool Perfected { get; init; }
}

public sealed class CountdownMark
{
    public int Bar { get; init; }
    public Direction Dir { get; init; }
    public string Text { get; init; } = "";
}

public sealed class RecycleMark
{
    public int Bar { get; init; }
    public Direction Dir { get; init; }
    public string Marker { get; init; } = "";
}

public sealed class TdstMark
{
    public int StartBar { get; init; }
    public int? EndBar { get; init; }
    public double Price { get; init; }
    public bool IsSupport { get; init; }
}

public sealed class RiskMark
{
    public int Bar { get; init; }
    public Direction Dir { get; init; }
    public double Price { get; init; }
    public int EndBar { get; init; }
}

public sealed class EngineOutput
{
    public Dictionary<int, SetupMark> Setup { get; } = new();
    public Dictionary<int, CountdownMark> Countdown { get; } = new();
    public Dictionary<int, RecycleMark> Recycle { get; } = new();
    public List<TdstMark> Tdst { get; } = new();
    public List<RiskMark> Risk { get; } = new();

    public EngineOutput Clone()
    {
        var copy = new EngineOutput();
        foreach (var kv in Setup) copy.Setup[kv.Key] = kv.Value;
        foreach (var kv in Countdown) copy.Countdown[kv.Key] = kv.Value;
        foreach (var kv in Recycle) copy.Recycle[kv.Key] = kv.Value;
        copy.Tdst.AddRange(Tdst);
        copy.Risk.AddRange(Risk);
        return copy;
    }

    public BarOutput OutputAt(int bar) => new()
    {
        Bar = bar,
        Setup = Setup.TryGetValue(bar, out var setup) ? setup : null,
        Countdown = Countdown.TryGetValue(bar, out var countdown) ? countdown : null,
        Recycle = Recycle.TryGetValue(bar, out var recycle) ? recycle : null,
        TdstStarted = Tdst.Where(t => t.StartBar == bar).ToList(),
        Risk = Risk.FirstOrDefault(r => r.Bar == bar)
    };
}

/// <summary>
/// Per-bar view of engine output. Accumulated history lives in <see cref="EngineOutput"/>.
/// </summary>
public sealed class BarOutput
{
    public int Bar { get; init; }
    public SetupMark? Setup { get; init; }
    public CountdownMark? Countdown { get; init; }
    public RecycleMark? Recycle { get; init; }
    public IReadOnlyList<TdstMark> TdstStarted { get; init; } = Array.Empty<TdstMark>();
    public RiskMark? Risk { get; init; }
}
