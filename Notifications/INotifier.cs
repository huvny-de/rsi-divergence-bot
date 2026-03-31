using RSIBot.Models;

namespace RSIBot.Notifications;

/// <summary>
/// Abstraction for sending divergence signal notifications.
/// Swap implementation without touching engine code.
/// </summary>
public interface INotifier
{
    Task SendSignalAsync(DivergenceSignal signal, string label, CancellationToken ct = default);
    Task SendTextAsync(string message,            CancellationToken ct = default);
}
