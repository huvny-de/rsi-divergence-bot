namespace RSIBot.Models;

public sealed record Candle
{
    public DateTime Time  { get; init; }
    public decimal  Open  { get; init; }
    public decimal  High  { get; init; }
    public decimal  Low   { get; init; }
    public decimal  Close { get; init; }

    public bool IsBullish => Close >= Open;
    public bool IsBearish => Close <  Open;
}
