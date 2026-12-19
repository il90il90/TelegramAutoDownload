using System.Collections.Concurrent;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace TelegramAutoDownload.Headless.Scanning;

/// <summary>
/// Periodically runs history sync (bootstrap) for monitored chats so the queue
/// does not depend on manual Sync/Bootstrap clicks.
/// </summary>
public sealed class MonitoredChatAutoSyncService : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(1);

    private readonly HeadlessHost _host;
    private readonly BootstrapManager _mgr;
    private readonly ConcurrentDictionary<long, DateTimeOffset> _lastStarted = new();

    public MonitoredChatAutoSyncService(HeadlessHost host, BootstrapManager mgr)
    {
        _host = host;
        _mgr = mgr;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        Log.Information("MonitoredChatAutoSyncService started");
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TickInterval, stop).ConfigureAwait(false);
                await TryRunCycleAsync(stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                break;
            }
        }

        Log.Information("MonitoredChatAutoSyncService stopped");
    }

    private async Task TryRunCycleAsync(CancellationToken stop)
    {
        var cfg = _host.ReadConfig();
        var intervalMin = cfg.AutoSyncMonitoredIntervalMinutes;
        if (intervalMin <= 0) return;

        if (_host.Telegram is not { IsConnected: true }) return;

        var interval = TimeSpan.FromMinutes(intervalMin);
        var now = DateTimeOffset.UtcNow;

        foreach (var chat in cfg.Chats.Where(c => c.Selected))
        {
            if (stop.IsCancellationRequested) break;

            if (_mgr.Get(chat.Id) is { Done: false }) continue;

            if (_lastStarted.TryGetValue(chat.Id, out var last) && now - last < interval)
                continue;

            try
            {
                _mgr.Start(chat);
                _lastStarted[chat.Id] = now;
                Log.Information("Auto-sync: started history sync for monitored chat {ChatName} ({ChatId})",
                    chat.Name, chat.Id);
            }
            catch (BootstrapConflictException)
            {
                // Another bootstrap is running — try remaining chats on the next tick.
                break;
            }
            catch (InvalidOperationException ex)
            {
                Log.Warning(ex, "Auto-sync failed to start for chat {ChatId}", chat.Id);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(2), stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                break;
            }
        }
    }
}