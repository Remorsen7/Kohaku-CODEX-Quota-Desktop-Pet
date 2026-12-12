using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CodexQuotaTitle.AppServer;
using CodexQuotaTitle.Quotas;

namespace CodexQuotaPet;

public sealed class QuotaService : IDisposable
{
    readonly CancellationTokenSource stop = new();
    readonly SemaphoreSlim refresh = new(0, 1);
    readonly Func<CancellationToken, Task<PetQuota>> readOnce;
    readonly Task worker;
    readonly object refreshLock = new();
    readonly TimeSpan refreshInterval;
    bool refreshPending;
    bool manualPending;
    bool automatic;
    long lastRequest;

    public event Action<PetQuota?, string?>? Changed;

    public QuotaService() : this(ReadOnceAsync, startAutomatic: false) { }

    internal QuotaService(Func<CancellationToken, Task<PetQuota>> readOnce, TimeSpan? interval = null,
        bool startAutomatic = false)
    {
        this.readOnce = readOnce;
        refreshInterval = interval ?? TimeSpan.FromMinutes(1);
        automatic = startAutomatic;
        worker = Task.Run(RunAsync);
    }

    public void Refresh()
    {
        lock (refreshLock)
        {
            if (!refreshPending)
            {
                manualPending = true;
                QueueRefresh();
            }
        }
    }

    public void SetAutomatic(bool active)
    {
        lock (refreshLock)
        {
            automatic = active;
            if (active && (lastRequest == 0 || Stopwatch.GetElapsedTime(lastRequest) >= refreshInterval))
                QueueRefresh();
        }
    }

    void QueueRefresh()
    {
        if (stop.IsCancellationRequested || refreshPending) return;
        refreshPending = true;
        refresh.Release();
    }

    public static string ResolveCodex()
    {
        // Query only the active MSIX desktop installation. Never search the
        // old per-user CLI cache or PATH for another backend.
        var processes = Process.GetProcessesByName("ChatGPT");
        try
        {
            foreach (var process in processes)
            {
                try
                {
                    var app = process.MainModule?.FileName;
                    if (app is null) continue;
                    var appDir = Path.GetDirectoryName(app);
                    if (appDir is null) continue;
                    var package = Directory.GetParent(appDir);
                    if (package is null || !package.Name.StartsWith("OpenAI.Codex_", StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(package.Parent?.Name, "WindowsApps", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var exe = Path.Combine(appDir, "resources", "codex.exe");
                    if (File.Exists(exe)) return exe;
                }
                catch (Exception error) when (error is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // A renderer can exit while enumerating. Try the next process.
                }
            }
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }

        throw new FileNotFoundException("请先打开 Codex 桌面版，再点「刷新额度」。");
    }

    async Task RunAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                var manuallyRequested = await refresh.WaitAsync(refreshInterval, stop.Token);
                lock (refreshLock)
                {
                    if (!manuallyRequested)
                    {
                        if (!refresh.Wait(0) && !automatic) continue;
                        refreshPending = true;
                    }
                    if (!manualPending && !automatic)
                    {
                        refreshPending = false;
                        continue;
                    }
                    manualPending = false;
                    lastRequest = Stopwatch.GetTimestamp();
                }
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(25));
                var quota = await readOnce(timeout.Token);
                lock (refreshLock) refreshPending = false;
                Changed?.Invoke(quota, null);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                lock (refreshLock) refreshPending = false;
                if (!stop.IsCancellationRequested)
                    Changed?.Invoke(null, error is FileNotFoundException
                        ? error.Message
                        : "暂时无法读取额度，下次会再试。");
            }
        }
    }

    static async Task<PetQuota> ReadOnceAsync(CancellationToken cancellationToken)
    {
        var codexHome = Environment.GetEnvironmentVariable("CODEX_HOME") ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
        await using var client = await CodexAppServerClient.StartAsync(new CodexAppServerOptions(
            Executable: ResolveCodex(), ClientName: "codex_quota_pet", ClientTitle: "Codex 额度桌宠",
            ClientVersion: typeof(QuotaService).Assembly.GetName().Version?.ToString(3) ?? "1.2.4",
            CodexHome: codexHome), cancellationToken);
        var result = await client.ReadRateLimitsAsync(cancellationToken);
        var json = JsonSerializer.SerializeToElement(new
        {
            rateLimits = result.RateLimits is null ? null : Map(result.RateLimits),
            rateLimitsByLimitId = result.RateLimitsByLimitId.ToDictionary(x => x.Key, x => Map(x.Value))
        });
        return QuotaView.Parse(json, DateTimeOffset.UtcNow);
    }

    static object Map(QuotaSnapshot snapshot)
    {
        static object? Window(RateLimitWindow? window) => window is null ? null : new
        {
            usedPercent = window.UsedPercent,
            windowDurationMins = window.WindowDurationMins,
            resetsAt = window.ResetsAt?.ToUnixTimeSeconds()
        };

        return new { limitId = snapshot.LimitId, primary = Window(snapshot.Primary), secondary = Window(snapshot.Secondary) };
    }

    public void Dispose()
    {
        stop.Cancel();
        worker.GetAwaiter().GetResult();
        stop.Dispose();
        refresh.Dispose();
    }
}


