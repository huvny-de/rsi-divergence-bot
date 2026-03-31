namespace RSIBot.Models;

public enum PivotType { High, Low }

public sealed record Pivot
{
    public int       Index     { get; init; }
    public decimal   Price     { get; init; }
    public decimal   Rsi       { get; init; }
    public PivotType PivotType { get; init; }
}
