namespace RSIBot.Config;

public sealed class BotOptions
{
    public const string Section = "Bot";
    public string[] Symbols    { get; init; } = ["BTCUSDT", "ETHUSDT"];
    public string[] Timeframes { get; init; } = ["15m", "1h", "4h", "1d"];
}

public sealed class TelegramOptions
{
    public const string Section = "Telegram";
    public string BotToken { get; init; } = string.Empty;
    public string ChatId   { get; init; } = string.Empty;
}

public sealed class HeartbeatOptions
{
    public const string Section = "Heartbeat";

    /// <summary>
    /// Healthchecks.io (or BetterStack) ping URL.
    /// Leave empty to disable the heartbeat.
    /// </summary>
    public string PingUrl       { get; init; } = string.Empty;
    public int    IntervalHours { get; init; } = 4;
}
