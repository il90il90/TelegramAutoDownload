using System;
using System.Collections.Generic;
using BasePlugins;
using TelegramClient;
using TelegramClient.Models;

namespace TelegramAutoDownload.Models
{
    public class ConfigParams
    {
        // Telegram client credentials — stored in config.txt; fall back to .env on first run
        public int AppId { get; set; } = int.TryParse(EnvVars.Get("APP_ID"), out var id) ? id : 0;
        public string ApiHash { get; set; } = EnvVars.Get("API_HASH") ?? string.Empty;

        // Notification bot credentials — stored in config.txt; fall back to .env on first run
        public string BotToken { get; set; } = EnvVars.Get("BOT_TOKEN") ?? string.Empty;
        public string ChatId { get; set; } = EnvVars.Get("CHAT_ID") ?? string.Empty;

        public int DownloadThreads { get; set; } = 3;

        /// <summary>Minimum free bytes to keep on the download volume (default 1 GiB).</summary>
        public long DownloadFreeSpaceSafetyMarginBytes { get; set; } = DownloadLimits.DefaultFreeSpaceSafetyMarginBytes;

        /// <summary>Maximum single-file download size in bytes; 0 = unlimited.</summary>
        public long MaxDownloadFileSizeBytes { get; set; }

        /// <summary>Pushes disk/size limits into <see cref="DownloadLimits"/> for the download pipeline.</summary>
        public void ApplyDownloadLimits()
        {
            DownloadLimits.MaxDownloadFileSizeBytes = MaxDownloadFileSizeBytes;
            DownloadLimits.FreeSpaceSafetyMarginBytes = DownloadFreeSpaceSafetyMarginBytes > 0
                ? DownloadFreeSpaceSafetyMarginBytes
                : DownloadLimits.DefaultFreeSpaceSafetyMarginBytes;
        }

        // Headless rate-limit settings (used by Phase 3 TokenBucketRateLimiter).
        // Defaults are conservative: 1 history request / second, burst of 5.
        // Old configs that lack these properties pick up the defaults.
        public double ScannerApiCapacity { get; set; } = 5.0;
        public double ScannerApiRefillPerSecond { get; set; } = 1.0;

        /// <summary>
        /// When false (default), at most one bootstrap history scan runs globally.
        /// When true, up to <see cref="MaxParallelBootstraps"/> may run concurrently
        /// (all share the same API token bucket).
        /// </summary>
        public bool AllowParallelBootstrap { get; set; } = false;

        /// <summary>Cap when <see cref="AllowParallelBootstrap"/> is enabled (1–10).</summary>
        public int MaxParallelBootstraps { get; set; } = 3;

        /// <summary>
        /// When true, the download orchestrator does not pick new queued rows.
        /// Persisted so pause survives container restarts.
        /// </summary>
        public bool DownloadsPaused { get; set; } = false;

        /// <summary>
        /// Periodic history sync (bootstrap) for monitored chats, in minutes.
        /// <c>0</c> disables. Default 30.
        /// </summary>
        public int AutoSyncMonitoredIntervalMinutes { get; set; } = 30;

        // Notification preferences — which events should trigger a Telegram bot message
        public bool NotifyOnStartup { get; set; } = true;
        public bool NotifyOnProgress { get; set; } = true;
        public bool NotifyOnComplete { get; set; } = true;
        public bool NotifyOnError { get; set; } = true;

        /// <summary>When true, completed downloads are removed from the UI list after a few seconds.</summary>
        public bool AutoCleanDownloads { get; set; } = true;
        public List<ChatDto> Chats { get; set; } = [];
        public string PathSaveFile { get; set; }

        /// <summary>
        /// Default folder layout when a chat has no custom <see cref="ChatDto.FolderTemplate"/>.
        /// </summary>
        public FolderLayoutMode FolderLayout { get; set; } = FolderLayoutMode.TypeFirst;

        /// <summary>
        /// Per-chat yt-dlp quality UI was removed; every chat always uses best video+audio.
        /// Call after deserializing config or importing settings so legacy JSON values are overwritten.
        /// </summary>
        public void NormalizeYtDlpQualityForAllChats()
        {
            foreach (var chat in Chats)
                chat.YtdlpQuality = YtdlpFormatHelper.HighestVideoQuality;
        }
    }
}
