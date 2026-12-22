namespace TDSequential.Engine;

public enum PaintSize
{
    Small,
    Normal
}

public sealed class PaintLabel
{
    public int Bar { get; init; }
    public Direction Dir { get; init; }
    public string Text { get; init; } = "";
    public PaintSize Size { get; init; }
    public bool Perfected { get; init; }
}

public sealed class PaintLine
{
    public int StartBar { get; init; }
    public int? EndBar { get; init; }
    public double Price { get; init; }
    public bool IsSupport { get; init; }
    public Direction Dir { get; init; }
}

/// <summary>
/// Chart objects derived only from engine output. No Quantower or drawing APIs.
/// </summary>
public sealed class ChartPaintModel
{
    public List<PaintLabel> Setup { get; } = new();
    public List<PaintLabel> Countdown { get; } = new();
    public List<PaintLabel> Recycle { get; } = new();
    public List<PaintLine> Tdst { get; } = new();
    public List<PaintLine> Risk { get; } = new();

    public static ChartPaintModel From(EngineOutput output)
    {
        var model = new ChartPaintModel();

        foreach (var mark in output.Setup.Values.OrderBy(x => x.Bar))
        {
            model.Setup.Add(new PaintLabel
            {
                Bar = mark.Bar,
                Dir = mark.Dir,
                Text = mark.Number.ToString(),
                Size = mark.Number == 9 ? PaintSize.Normal : PaintSize.Small,
                Perfected = mark.Perfected
            });
        }

        foreach (var mark in output.Countdown.Values.OrderBy(x => x.Bar))
        {
            model.Countdown.Add(new PaintLabel
            {
                Bar = mark.Bar,
                Dir = mark.Dir,
                Text = mark.Text,
                Size = mark.Text == "13" ? PaintSize.Normal : PaintSize.Small
            });
        }

        foreach (var mark in output.Recycle.Values.OrderBy(x => x.Bar))
        {
            model.Recycle.Add(new PaintLabel
            {
                Bar = mark.Bar,
                Dir = mark.Dir,
                Text = mark.Marker,
                Size = PaintSize.Small
            });
        }

        foreach (var line in output.Tdst)
        {
            model.Tdst.Add(new PaintLine
            {
                StartBar = line.StartBar,
                EndBar = line.EndBar,
                Price = line.Price,
                IsSupport = line.IsSupport,
                Dir = line.IsSupport ? Direction.Sell : Direction.Buy
            });
        }

        foreach (var line in output.Risk)
        {
            model.Risk.Add(new PaintLine
            {
                StartBar = line.Bar,
                EndBar = line.EndBar,
                Price = line.Price,
                Dir = line.Dir
            });
        }

        return model;
    }
}
