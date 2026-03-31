namespace RSIBot.Engine;

/// <summary>
/// Incremental RSI calculator using Wilder's Smoothed Moving Average.
/// Feed one closing price at a time via <see cref="AddClose"/>.
/// </summary>
public sealed class RSICalculator
{
    private readonly int _period;
    private readonly decimal _alpha;          // 1 / period

    private readonly Queue<decimal> _warmup;   // collects first `period` closes
    private bool    _isReady;
    private decimal _avgGain;
    private decimal _avgLoss;
    private decimal _prevClose;

    public RSICalculator(int period)
    {
        if (period < 2) throw new ArgumentOutOfRangeException(nameof(period));
        _period  = period;
        _alpha   = 1m / period;
        _warmup  = new Queue<decimal>(period + 1);
    }

    /// <summary>True once enough data has been fed to produce a valid RSI.</summary>
    public bool IsReady => _isReady;

    /// <summary>Latest RSI value. Only meaningful when <see cref="IsReady"/> is true.</summary>
    public decimal Value { get; private set; }

    /// <summary>Feed the closing price of the latest closed candle.</summary>
    public void AddClose(decimal close)
    {
        if (!_isReady)
        {
            _warmup.Enqueue(close);

            if (_warmup.Count < _period + 1)
                return;

            // We now have `period + 1` prices → `period` changes
            InitialiseWilder();
            return;
        }

        // Incremental Wilder update
        decimal change = close - _prevClose;
        decimal gain   = change > 0 ? change : 0m;
        decimal loss   = change < 0 ? -change : 0m;

        _avgGain = _avgGain * (1m - _alpha) + gain * _alpha;
        _avgLoss = _avgLoss * (1m - _alpha) + loss * _alpha;

        _prevClose = close;
        Value      = ComputeRsi(_avgGain, _avgLoss);
    }

    // ── Private ──────────────────────────────────────────────────────────────

    private void InitialiseWilder()
    {
        decimal sumGain = 0m, sumLoss = 0m;
        decimal prev    = _warmup.Dequeue();

        foreach (decimal price in _warmup)
        {
            decimal change = price - prev;
            if (change > 0) sumGain += change;
            else            sumLoss -= change;
            prev = price;
        }

        _avgGain   = sumGain / _period;
        _avgLoss   = sumLoss / _period;
        _prevClose = prev;
        _isReady   = true;
        Value      = ComputeRsi(_avgGain, _avgLoss);

        _warmup.Clear();
    }

    private static decimal ComputeRsi(decimal avgGain, decimal avgLoss)
    {
        if (avgLoss == 0m) return 100m;
        decimal rs = avgGain / avgLoss;
        return 100m - 100m / (1m + rs);
    }
}
