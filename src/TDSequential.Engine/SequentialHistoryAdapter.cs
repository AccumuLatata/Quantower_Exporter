namespace TDSequential.Engine;

/// <summary>
/// Incremental history feeder for the engine. Quantower offset conversion stays
/// outside this type; callers supply absolute bars.
/// </summary>
public sealed class SequentialHistoryAdapter
{
    private SequentialEngine.EngineState? _snapshotBeforeLastBar;
    private bool _hasSnapshot;

    public SequentialEngine Engine { get; } = new();

    public EngineOutput Output => Engine.Output;

    public void Reset()
    {
        Engine.Reset();
        _snapshotBeforeLastBar = null;
        _hasSnapshot = false;
    }

    /// <summary>
    /// Bring the engine in line with the current history.
    /// If the last bar was already processed, restore the pre-bar snapshot
    /// and reprocess that bar with the latest prices.
    /// </summary>
    public void Apply(int count, Func<int, Bar> readBar)
    {
        if (count <= 0)
        {
            Reset();
            return;
        }

        if (Engine.Count > count)
            Reset();

        while (Engine.Count < count - 1)
            Engine.ProcessBar(readBar(Engine.Count));

        if (Engine.Count == count)
        {
            if (_hasSnapshot && _snapshotBeforeLastBar != null)
            {
                Engine.Restore(_snapshotBeforeLastBar);
            }
            else
            {
                Reset();
                while (Engine.Count < count - 1)
                    Engine.ProcessBar(readBar(Engine.Count));
            }
        }

        _snapshotBeforeLastBar = Engine.Snapshot();
        _hasSnapshot = true;
        Engine.ProcessBar(readBar(count - 1));
    }
}
