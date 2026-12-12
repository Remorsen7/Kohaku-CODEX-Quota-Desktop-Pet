using System.Diagnostics;
using System.Runtime.InteropServices;
using CodexQuotaPet;

var cli = QuotaService.ResolveCodex();
if (!cli.Contains(@"\WindowsApps\OpenAI.Codex_", StringComparison.OrdinalIgnoreCase))
    throw new Exception($"Expected desktop Codex, selected {cli}");
Console.WriteLine("PASS desktop CLI selection");

var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
var calls = 0;
using (var test = new QuotaService(async token =>
{
    Interlocked.Increment(ref calls);
    started.TrySetResult();
    await release.Task.WaitAsync(token);
    return new PetQuota(null, null, DateTimeOffset.UtcNow, "test");
}))
{
    test.Changed += (quota, _) => { if (quota is not null) completed.TrySetResult(); };
    await Task.Delay(500);
    if (calls != 0) throw new Exception("Idle service made a request");
    test.Refresh();
    await started.Task.WaitAsync(TimeSpan.FromSeconds(3));
    for (var i = 0; i < 10; i++) test.Refresh();
    release.TrySetResult();
    await completed.Task.WaitAsync(TimeSpan.FromSeconds(3));
    await Task.Delay(500);
    if (calls != 1) throw new Exception("Refresh clicks started additional requests");
}
Console.WriteLine("PASS idle service and overlapping refresh clicks");

var automaticCalls = 0;
var twoAutomatic = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
using (var scheduler = new QuotaService(token =>
{
    if (Interlocked.Increment(ref automaticCalls) == 2) twoAutomatic.TrySetResult();
    return Task.FromResult(new PetQuota(null, null, DateTimeOffset.UtcNow, "test"));
}, TimeSpan.FromMilliseconds(200), startAutomatic: true))
{
    if (automaticCalls != 0) throw new Exception("Must wait until the first interval");
    await twoAutomatic.Task.WaitAsync(TimeSpan.FromSeconds(3));
}
if (automaticCalls != 2) throw new Exception("Expected exactly two scheduled reads");
Console.WriteLine("PASS automatic repeat with delay");

var cardCalls = 0;
var cardRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
using (var onDemand = new QuotaService(_ =>
{
    Interlocked.Increment(ref cardCalls);
    return Task.FromResult(new PetQuota(null, null, DateTimeOffset.UtcNow, "test"));
}, TimeSpan.FromMilliseconds(300)))
{
    onDemand.Changed += (_, _) => cardRead.TrySetResult();
    await Task.Delay(400);
    if (cardCalls != 0) throw new Exception("A closed card scheduled a request");
    onDemand.SetAutomatic(true);
    await cardRead.Task.WaitAsync(TimeSpan.FromSeconds(3));
    onDemand.SetAutomatic(false);
    await Task.Delay(450);
    if (cardCalls != 1) throw new Exception("Closing the card did not stop automatic refresh");
}
Console.WriteLine("PASS closed-card silence and opening/closing the card");
if (!args.Contains("--live")) return;
using var http = new HttpClient(new HttpClientHandler { UseProxy = false });
async Task<long> NodeBytes()
{
    using var j = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("http://127.0.0.1:7788/api/summary"));
    if (!j.RootElement.GetProperty("alive").GetBoolean()) throw new Exception("POLICEMAN not collecting");
    return j.RootElement.GetProperty("totals").GetProperty("nodeDown").GetInt64();
}
var replies = System.Threading.Channels.Channel.CreateUnbounded<PetQuota>();
var initial = await NodeBytes();
var previous = initial;
var timer = Stopwatch.StartNew();
using (var service = new QuotaService())
{
    service.Changed += (quota, error) =>
    {
        if (quota is not null) replies.Writer.TryWrite(quota);
        else if (error is not null) replies.Writer.TryComplete(new Exception(error));
    };
    service.SetAutomatic(true);
    for (var i = 1; i <= 2; i++)
    {
        var quota = await replies.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(95));
        if (quota.FiveHour is null || quota.Weekly is null) throw new Exception("Expected both quota windows");
        foreach (var pid in Native.Children((uint)Environment.ProcessId))
        {
            try
            {
                using var p = Process.GetProcessById((int)pid);
                if (!p.HasExited && p.ProcessName.Equals("codex", StringComparison.OrdinalIgnoreCase))
                    throw new Exception("A query left a Codex child running");
            }
            catch (ArgumentException) { }
        }
        await Task.Delay(2500);
        var bytes = await NodeBytes();
        if (bytes < previous || bytes - previous > 10 * 1024 * 1024)
            throw new Exception($"Unexpected whole-machine node download delta: {bytes - previous} bytes");
        Console.WriteLine($"PASS real scheduled query {i}; elapsed={timer.Elapsed.TotalSeconds:F1}s; whole-machine node download={bytes - previous} bytes; no leftover Codex child");
        previous = bytes;
    }
}
Console.WriteLine($"PASS two real cycles; whole-machine node download total={previous - initial} bytes");

static class Native
{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Entry
    {
        public uint Size,Usage,Pid;public nuint Heap;public uint Module,Threads,Parent;public int Priority;public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Exe;
    }
    [DllImport("kernel32.dll")]static extern nint CreateToolhelp32Snapshot(uint flags,uint pid);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32First(nint snapshot,ref Entry entry);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32Next(nint snapshot,ref Entry entry);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(nint handle);
    public static List<uint> Children(uint parent)
    {
        var list=new List<uint>();var snap=CreateToolhelp32Snapshot(2,0);if(snap==-1)throw new Exception("Process snapshot failed");
        try{var e=new Entry{Size=(uint)Marshal.SizeOf<Entry>()};if(Process32First(snap,ref e))do{if(e.Parent==parent)list.Add(e.Pid);}while(Process32Next(snap,ref e));}
        finally{CloseHandle(snap);}return list;
    }
}

