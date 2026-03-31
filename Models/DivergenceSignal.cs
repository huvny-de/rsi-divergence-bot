namespace RSIBot.Models;

public enum SignalType { Bullish, Bearish }

public sealed record DivergenceSignal
{
    public SignalType SignalType { get; init; }
    public Pivot      Pivot1     { get; init; } = null!;
    public Pivot      Pivot2     { get; init; } = null!;
    public DateTime   Time       { get; init; }
    public decimal    Price      { get; init; }
    public decimal    Rsi        { get; init; }
}
