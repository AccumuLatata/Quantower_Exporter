namespace TDSequential.Engine;

/// <summary>
/// Incremental SPEC-1.0 processor. Independent of the oracle: same rules,
/// separate implementation, full snapshot/restore for live-bar rewind.
/// </summary>
public sealed class SequentialEngine
{
    public const string RuleSet = "SPEC-1.0";
    public const string SpecVersion = "SPEC-1.0";
    public const string PineSha256 = "9075036764ffe5c5226456ad3332af8c5b006bcdfe3c1846a892f88103555ff6";

    private readonly List<Bar> _bars = new();
    private readonly EngineOutput _output = new();

    private bool _buyAwaitingFlip = true;
    private bool _sellAwaitingFlip = true;
    private int _buySetup;
    private int _sellSetup;

    private double? _tdstRes;
    private double? _tdstSup;
    private int _tdstResIndex = -1;
    private int _tdstSupIndex = -1;

    private double? _lastBuySetupTR;
    private double? _lastBuySetupTL;
    private double? _lastBuySetupTH;
    private double? _lastSellSetupTR;
    private double? _lastSellSetupTL;
    private double? _lastSellSetupTH;

    private bool _cdBuyActive;
    private int _cdBuyCount;
    private double _cdBuyBar5Close = double.NaN;
    private double _cdBuyBar8Close = double.NaN;
    private double _cdBuyLowestTL = double.NaN;
    private double _cdBuyTRAtMin = double.NaN;

    private bool _cdSellActive;
    private int _cdSellCount;
    private double _cdSellBar5Close = double.NaN;
    private double _cdSellBar8Close = double.NaN;
    private double _cdSellHighestTH = double.NaN;
    private double _cdSellTRAtMax = double.NaN;

    public EngineOutput Output => _output;
    public int Count => _bars.Count;

    public void Reset()
    {
        _bars.Clear();
        ClearOutput();
        ResetState();
    }

    public void ProcessBar(Bar bar)
    {
        _bars.Add(bar);
        ProcessIndex(_bars.Count - 1);
    }

    public EngineState Snapshot() => EngineState.Capture(this);

    public void Restore(EngineState snapshot) => snapshot.Apply(this);

    public static EngineOutput Run(IReadOnlyList<Bar> bars)
    {
        var engine = new SequentialEngine();
        foreach (var bar in bars)
            engine.ProcessBar(bar);
        return engine.Output.Clone();
    }

    private void ProcessIndex(int i)
    {
        double close = CloseAt(i);
        double high = HighAt(i);
        double low = LowAt(i);
        double trueHigh = TrueHigh(i);
        double trueLow = TrueLow(i);
        double trueRange = trueHigh - trueLow;

        ApplyFlips(i, close);
        CountBuySetup(i, close);
        CountSellSetup(i, close);
        CompleteBuySetupIfNeeded(i, close, trueHigh, trueLow, trueRange);
        CompleteSellSetupIfNeeded(i, close, trueHigh, trueLow, trueRange);
        BreakTdstResistance(i, close);
        BreakTdstSupport(i, close);
        AdvanceBuyCountdown(i, close, low, trueLow, trueRange);
        AdvanceSellCountdown(i, close, high, trueHigh, trueRange);
    }

    private void ApplyFlips(int i, double close)
    {
        if (i < 5)
            return;

        bool bearishFlip = close < CloseAt(i - 4) && CloseAt(i - 1) >= CloseAt(i - 5);
        bool bullishFlip = close > CloseAt(i - 4) && CloseAt(i - 1) <= CloseAt(i - 5);
        if (bearishFlip)
        {
            _buyAwaitingFlip = false;
            _buySetup = 0;
        }
        if (bullishFlip)
        {
            _sellAwaitingFlip = false;
            _sellSetup = 0;
        }
    }

    private void CountBuySetup(int i, double close)
    {
        if (_buyAwaitingFlip || i < 4)
            return;

        if (close < CloseAt(i - 4))
        {
            _buySetup++;
            if (_buySetup == 22)
                _output.Recycle[i] = new RecycleMark { Bar = i, Dir = Direction.Buy, Marker = "R" };
        }
        else
        {
            _buySetup = 0;
            _buyAwaitingFlip = true;
        }
    }

    private void CountSellSetup(int i, double close)
    {
        if (_sellAwaitingFlip || i < 4)
            return;

        if (close > CloseAt(i - 4))
        {
            _sellSetup++;
            if (_sellSetup == 22)
                _output.Recycle[i] = new RecycleMark { Bar = i, Dir = Direction.Sell, Marker = "R" };
        }
        else
        {
            _sellSetup = 0;
            _sellAwaitingFlip = true;
        }
    }

    private void CompleteBuySetupIfNeeded(int i, double close, double trueHigh, double trueLow, double trueRange)
    {
        if (_buySetup < 1 || _buySetup > 9)
            return;

        bool perfected = false;
        if (_buySetup == 9)
        {
            perfected = IsBuyPerfected(i);
            var metrics = BuySetupMetrics(i, close, trueHigh, trueLow, trueRange);
            ReplaceTdst(ref _tdstResIndex, i);
            _tdstRes = metrics.MaxTrueHigh;
            _output.Tdst.Add(new TdstMark
            {
                StartBar = i - 8,
                EndBar = null,
                Price = metrics.MaxTrueHigh,
                IsSupport = false
            });
            _tdstResIndex = _output.Tdst.Count - 1;

            _cdSellActive = false;

            bool recycleS = false;
            if (_cdBuyActive && _lastBuySetupTR is double priorTR)
            {
                double ratio = metrics.TrueRange / priorTR;
                bool engulfed = metrics.MinClose >= _lastBuySetupTL && metrics.MaxClose <= _lastBuySetupTH;
                if (!engulfed && ratio >= 1.0 && ratio <= 2.0)
                {
                    recycleS = true;
                    _output.Recycle[i] = new RecycleMark { Bar = i, Dir = Direction.Buy, Marker = "S" };
                }
            }

            if (!_cdBuyActive || recycleS)
                StartBuyCountdown(metrics.MinTrueLow, metrics.TrueRangeAtMinLow);

            _lastBuySetupTR = metrics.TrueRange;
            _lastBuySetupTL = metrics.MinTrueLow;
            _lastBuySetupTH = metrics.MaxTrueHigh;
        }

        _output.Setup[i] = new SetupMark
        {
            Bar = i,
            Dir = Direction.Buy,
            Number = _buySetup,
            Perfected = perfected
        };
    }

    private void CompleteSellSetupIfNeeded(int i, double close, double trueHigh, double trueLow, double trueRange)
    {
        if (_sellSetup < 1 || _sellSetup > 9)
            return;

        bool perfected = false;
        if (_sellSetup == 9)
        {
            perfected = IsSellPerfected(i);
            var metrics = SellSetupMetrics(i, close, trueHigh, trueLow, trueRange);
            ReplaceTdst(ref _tdstSupIndex, i);
            _tdstSup = metrics.MinTrueLow;
            _output.Tdst.Add(new TdstMark
            {
                StartBar = i - 8,
                EndBar = null,
                Price = metrics.MinTrueLow,
                IsSupport = true
            });
            _tdstSupIndex = _output.Tdst.Count - 1;

            _cdBuyActive = false;

            bool recycleS = false;
            if (_cdSellActive && _lastSellSetupTR is double priorTR)
            {
                double ratio = metrics.TrueRange / priorTR;
                bool engulfed = metrics.MinClose >= _lastSellSetupTL && metrics.MaxClose <= _lastSellSetupTH;
                if (!engulfed && ratio >= 1.0 && ratio <= 2.0)
                {
                    recycleS = true;
                    _output.Recycle[i] = new RecycleMark { Bar = i, Dir = Direction.Sell, Marker = "S" };
                }
            }

            if (!_cdSellActive || recycleS)
                StartSellCountdown(metrics.MaxTrueHigh, metrics.TrueRangeAtMaxHigh);

            _lastSellSetupTR = metrics.TrueRange;
            _lastSellSetupTL = metrics.MinTrueLow;
            _lastSellSetupTH = metrics.MaxTrueHigh;
        }

        _output.Setup[i] = new SetupMark
        {
            Bar = i,
            Dir = Direction.Sell,
            Number = _sellSetup,
            Perfected = perfected
        };
    }

    private void BreakTdstResistance(int i, double close)
    {
        if (_tdstRes is not double resistance || close <= resistance)
            return;

        EndTdst(_tdstResIndex, i);
        _tdstRes = null;
        _tdstResIndex = -1;
        _cdBuyActive = false;
    }

    private void BreakTdstSupport(int i, double close)
    {
        if (_tdstSup is not double support || close >= support)
            return;

        EndTdst(_tdstSupIndex, i);
        _tdstSup = null;
        _tdstSupIndex = -1;
        _cdSellActive = false;
    }

    private void AdvanceBuyCountdown(int i, double close, double low, double trueLow, double trueRange)
    {
        if (!_cdBuyActive)
            return;

        if (trueLow < _cdBuyLowestTL)
        {
            _cdBuyLowestTL = trueLow;
            _cdBuyTRAtMin = trueRange;
        }

        if (i < 2 || close > LowAt(i - 2))
            return;

        bool advance = _cdBuyCount switch
        {
            7 => low <= _cdBuyBar5Close,
            12 => low <= _cdBuyBar8Close,
            _ => true
        };

        if (advance)
        {
            _cdBuyCount++;
            if (_cdBuyCount == 5)
                _cdBuyBar5Close = close;
            if (_cdBuyCount == 8)
                _cdBuyBar8Close = close;

            if (_cdBuyCount == 13)
            {
                _cdBuyActive = false;
                _output.Countdown[i] = new CountdownMark { Bar = i, Dir = Direction.Buy, Text = "13" };
                _output.Risk.Add(new RiskMark
                {
                    Bar = i,
                    Dir = Direction.Buy,
                    Price = _cdBuyLowestTL - _cdBuyTRAtMin,
                    EndBar = i + 12
                });
            }
            else
            {
                _output.Countdown[i] = new CountdownMark
                {
                    Bar = i,
                    Dir = Direction.Buy,
                    Text = _cdBuyCount.ToString()
                };
            }
        }
        else if (_cdBuyCount == 12)
        {
            _output.Countdown[i] = new CountdownMark { Bar = i, Dir = Direction.Buy, Text = "+" };
        }
    }

    private void AdvanceSellCountdown(int i, double close, double high, double trueHigh, double trueRange)
    {
        if (!_cdSellActive)
            return;

        if (trueHigh > _cdSellHighestTH)
        {
            _cdSellHighestTH = trueHigh;
            _cdSellTRAtMax = trueRange;
        }

        if (i < 2 || close < HighAt(i - 2))
            return;

        bool advance = _cdSellCount switch
        {
            7 => high >= _cdSellBar5Close,
            12 => high >= _cdSellBar8Close,
            _ => true
        };

        if (advance)
        {
            _cdSellCount++;
            if (_cdSellCount == 5)
                _cdSellBar5Close = close;
            if (_cdSellCount == 8)
                _cdSellBar8Close = close;

            if (_cdSellCount == 13)
            {
                _cdSellActive = false;
                _output.Countdown[i] = new CountdownMark { Bar = i, Dir = Direction.Sell, Text = "13" };
                _output.Risk.Add(new RiskMark
                {
                    Bar = i,
                    Dir = Direction.Sell,
                    Price = _cdSellHighestTH + _cdSellTRAtMax,
                    EndBar = i + 12
                });
            }
            else
            {
                _output.Countdown[i] = new CountdownMark
                {
                    Bar = i,
                    Dir = Direction.Sell,
                    Text = _cdSellCount.ToString()
                };
            }
        }
        else if (_cdSellCount == 12)
        {
            _output.Countdown[i] = new CountdownMark { Bar = i, Dir = Direction.Sell, Text = "+" };
        }
    }

    private bool IsBuyPerfected(int i) =>
        TrueLow(i) <= Math.Min(TrueLow(i - 2), TrueLow(i - 3)) ||
        TrueLow(i - 1) <= Math.Min(TrueLow(i - 2), TrueLow(i - 3));

    private bool IsSellPerfected(int i) =>
        TrueHigh(i) >= Math.Max(TrueHigh(i - 2), TrueHigh(i - 3)) ||
        TrueHigh(i - 1) >= Math.Max(TrueHigh(i - 2), TrueHigh(i - 3));

    private SetupMetrics BuySetupMetrics(int i, double close, double trueHigh, double trueLow, double trueRange)
    {
        double minTL = trueLow;
        double maxTH = trueHigh;
        double minC = close;
        double maxC = close;
        double trAtMin = trueRange;
        for (int k = 0; k <= 8; k++)
        {
            int bar = i - k;
            double tl = TrueLow(bar);
            if (tl < minTL)
            {
                minTL = tl;
                trAtMin = TrueHigh(bar) - TrueLow(bar);
            }
            maxTH = Math.Max(maxTH, TrueHigh(bar));
            minC = Math.Min(minC, CloseAt(bar));
            maxC = Math.Max(maxC, CloseAt(bar));
        }

        return new SetupMetrics(minTL, maxTH, minC, maxC, maxTH - minTL, trAtMin, 0);
    }

    private SetupMetrics SellSetupMetrics(int i, double close, double trueHigh, double trueLow, double trueRange)
    {
        double minTL = trueLow;
        double maxTH = trueHigh;
        double minC = close;
        double maxC = close;
        double trAtMax = trueRange;
        for (int k = 0; k <= 8; k++)
        {
            int bar = i - k;
            double th = TrueHigh(bar);
            if (th > maxTH)
            {
                maxTH = th;
                trAtMax = TrueHigh(bar) - TrueLow(bar);
            }
            minTL = Math.Min(minTL, TrueLow(bar));
            minC = Math.Min(minC, CloseAt(bar));
            maxC = Math.Max(maxC, CloseAt(bar));
        }

        return new SetupMetrics(minTL, maxTH, minC, maxC, maxTH - minTL, 0, trAtMax);
    }

    private void StartBuyCountdown(double minTrueLow, double trueRangeAtMin)
    {
        _cdBuyActive = true;
        _cdBuyCount = 0;
        _cdBuyBar5Close = double.NaN;
        _cdBuyBar8Close = double.NaN;
        _cdBuyLowestTL = minTrueLow;
        _cdBuyTRAtMin = trueRangeAtMin;
    }

    private void StartSellCountdown(double maxTrueHigh, double trueRangeAtMax)
    {
        _cdSellActive = true;
        _cdSellCount = 0;
        _cdSellBar5Close = double.NaN;
        _cdSellBar8Close = double.NaN;
        _cdSellHighestTH = maxTrueHigh;
        _cdSellTRAtMax = trueRangeAtMax;
    }

    private void ReplaceTdst(ref int index, int endBar)
    {
        if (index >= 0)
            EndTdst(index, endBar);
    }

    private void EndTdst(int index, int endBar)
    {
        if (index < 0 || index >= _output.Tdst.Count)
            return;

        var prev = _output.Tdst[index];
        _output.Tdst[index] = new TdstMark
        {
            StartBar = prev.StartBar,
            EndBar = endBar,
            Price = prev.Price,
            IsSupport = prev.IsSupport
        };
    }

    private double CloseAt(int bar) => _bars[bar].Close;
    private double HighAt(int bar) => _bars[bar].High;
    private double LowAt(int bar) => _bars[bar].Low;

    private double TrueLow(int bar)
    {
        double lo = LowAt(bar);
        if (bar > 0)
            lo = Math.Min(lo, CloseAt(bar - 1));
        return lo;
    }

    private double TrueHigh(int bar)
    {
        double hi = HighAt(bar);
        if (bar > 0)
            hi = Math.Max(hi, CloseAt(bar - 1));
        return hi;
    }

    private void ClearOutput()
    {
        _output.Setup.Clear();
        _output.Countdown.Clear();
        _output.Recycle.Clear();
        _output.Tdst.Clear();
        _output.Risk.Clear();
    }

    private void ResetState()
    {
        _buyAwaitingFlip = true;
        _sellAwaitingFlip = true;
        _buySetup = 0;
        _sellSetup = 0;
        _tdstRes = null;
        _tdstSup = null;
        _tdstResIndex = -1;
        _tdstSupIndex = -1;
        _lastBuySetupTR = null;
        _lastBuySetupTL = null;
        _lastBuySetupTH = null;
        _lastSellSetupTR = null;
        _lastSellSetupTL = null;
        _lastSellSetupTH = null;
        _cdBuyActive = false;
        _cdBuyCount = 0;
        _cdBuyBar5Close = double.NaN;
        _cdBuyBar8Close = double.NaN;
        _cdBuyLowestTL = double.NaN;
        _cdBuyTRAtMin = double.NaN;
        _cdSellActive = false;
        _cdSellCount = 0;
        _cdSellBar5Close = double.NaN;
        _cdSellBar8Close = double.NaN;
        _cdSellHighestTH = double.NaN;
        _cdSellTRAtMax = double.NaN;
    }

    private readonly record struct SetupMetrics(
        double MinTrueLow,
        double MaxTrueHigh,
        double MinClose,
        double MaxClose,
        double TrueRange,
        double TrueRangeAtMinLow,
        double TrueRangeAtMaxHigh);

    public sealed class EngineState
    {
        private List<Bar> Bars { get; init; } = new();
        private EngineOutput Output { get; init; } = new();
        private bool BuyAwaitingFlip { get; init; }
        private bool SellAwaitingFlip { get; init; }
        private int BuySetup { get; init; }
        private int SellSetup { get; init; }
        private double? TdstRes { get; init; }
        private double? TdstSup { get; init; }
        private int TdstResIndex { get; init; }
        private int TdstSupIndex { get; init; }
        private double? LastBuySetupTR { get; init; }
        private double? LastBuySetupTL { get; init; }
        private double? LastBuySetupTH { get; init; }
        private double? LastSellSetupTR { get; init; }
        private double? LastSellSetupTL { get; init; }
        private double? LastSellSetupTH { get; init; }
        private bool CdBuyActive { get; init; }
        private int CdBuyCount { get; init; }
        private double CdBuyBar5Close { get; init; }
        private double CdBuyBar8Close { get; init; }
        private double CdBuyLowestTL { get; init; }
        private double CdBuyTRAtMin { get; init; }
        private bool CdSellActive { get; init; }
        private int CdSellCount { get; init; }
        private double CdSellBar5Close { get; init; }
        private double CdSellBar8Close { get; init; }
        private double CdSellHighestTH { get; init; }
        private double CdSellTRAtMax { get; init; }

        internal static EngineState Capture(SequentialEngine engine) => new()
        {
            Bars = new List<Bar>(engine._bars),
            Output = engine._output.Clone(),
            BuyAwaitingFlip = engine._buyAwaitingFlip,
            SellAwaitingFlip = engine._sellAwaitingFlip,
            BuySetup = engine._buySetup,
            SellSetup = engine._sellSetup,
            TdstRes = engine._tdstRes,
            TdstSup = engine._tdstSup,
            TdstResIndex = engine._tdstResIndex,
            TdstSupIndex = engine._tdstSupIndex,
            LastBuySetupTR = engine._lastBuySetupTR,
            LastBuySetupTL = engine._lastBuySetupTL,
            LastBuySetupTH = engine._lastBuySetupTH,
            LastSellSetupTR = engine._lastSellSetupTR,
            LastSellSetupTL = engine._lastSellSetupTL,
            LastSellSetupTH = engine._lastSellSetupTH,
            CdBuyActive = engine._cdBuyActive,
            CdBuyCount = engine._cdBuyCount,
            CdBuyBar5Close = engine._cdBuyBar5Close,
            CdBuyBar8Close = engine._cdBuyBar8Close,
            CdBuyLowestTL = engine._cdBuyLowestTL,
            CdBuyTRAtMin = engine._cdBuyTRAtMin,
            CdSellActive = engine._cdSellActive,
            CdSellCount = engine._cdSellCount,
            CdSellBar5Close = engine._cdSellBar5Close,
            CdSellBar8Close = engine._cdSellBar8Close,
            CdSellHighestTH = engine._cdSellHighestTH,
            CdSellTRAtMax = engine._cdSellTRAtMax
        };

        internal void Apply(SequentialEngine engine)
        {
            engine._bars.Clear();
            engine._bars.AddRange(Bars);
            engine._output.Setup.Clear();
            engine._output.Countdown.Clear();
            engine._output.Recycle.Clear();
            engine._output.Tdst.Clear();
            engine._output.Risk.Clear();
            var copy = Output.Clone();
            foreach (var kv in copy.Setup) engine._output.Setup[kv.Key] = kv.Value;
            foreach (var kv in copy.Countdown) engine._output.Countdown[kv.Key] = kv.Value;
            foreach (var kv in copy.Recycle) engine._output.Recycle[kv.Key] = kv.Value;
            engine._output.Tdst.AddRange(copy.Tdst);
            engine._output.Risk.AddRange(copy.Risk);
            engine._buyAwaitingFlip = BuyAwaitingFlip;
            engine._sellAwaitingFlip = SellAwaitingFlip;
            engine._buySetup = BuySetup;
            engine._sellSetup = SellSetup;
            engine._tdstRes = TdstRes;
            engine._tdstSup = TdstSup;
            engine._tdstResIndex = TdstResIndex;
            engine._tdstSupIndex = TdstSupIndex;
            engine._lastBuySetupTR = LastBuySetupTR;
            engine._lastBuySetupTL = LastBuySetupTL;
            engine._lastBuySetupTH = LastBuySetupTH;
            engine._lastSellSetupTR = LastSellSetupTR;
            engine._lastSellSetupTL = LastSellSetupTL;
            engine._lastSellSetupTH = LastSellSetupTH;
            engine._cdBuyActive = CdBuyActive;
            engine._cdBuyCount = CdBuyCount;
            engine._cdBuyBar5Close = CdBuyBar5Close;
            engine._cdBuyBar8Close = CdBuyBar8Close;
            engine._cdBuyLowestTL = CdBuyLowestTL;
            engine._cdBuyTRAtMin = CdBuyTRAtMin;
            engine._cdSellActive = CdSellActive;
            engine._cdSellCount = CdSellCount;
            engine._cdSellBar5Close = CdSellBar5Close;
            engine._cdSellBar8Close = CdSellBar8Close;
            engine._cdSellHighestTH = CdSellHighestTH;
            engine._cdSellTRAtMax = CdSellTRAtMax;
        }
    }
}
