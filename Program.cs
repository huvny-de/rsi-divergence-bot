using RSIBot.Config;
using RSIBot.Feed;
using RSIBot.Infrastructure;
using RSIBot.Notifications;

var builder = Host.CreateApplicationBuilder(args);

// ── Run as a Windows Service (no-op on other OS) ──────────────────────────────
builder.Services.AddWindowsService(opts => opts.ServiceName = "RSI Divergence Bot");

// ── Configuration bindings ────────────────────────────────────────────────────
builder.Services.Configure<BotOptions>      (builder.Configuration.GetSection(BotOptions.Section));
builder.Services.Configure<TelegramOptions> (builder.Configuration.GetSection(TelegramOptions.Section));
builder.Services.Configure<HeartbeatOptions>(builder.Configuration.GetSection(HeartbeatOptions.Section));

// ── HTTP clients ──────────────────────────────────────────────────────────────
builder.Services.AddHttpClient<TelegramNotifier>();
builder.Services.AddHttpClient<HeartbeatService>();

// ── Core services ─────────────────────────────────────────────────────────────
builder.Services.AddSingleton<EngineRouter>();
builder.Services.AddSingleton<BinanceWebSocketClient>();
builder.Services.AddSingleton<INotifier, TelegramNotifier>();

// ── Hosted services ───────────────────────────────────────────────────────────
builder.Services.AddHostedService<HeartbeatService>();
builder.Services.AddHostedService<DivergenceWorker>();

var host = builder.Build();
await host.RunAsync();
