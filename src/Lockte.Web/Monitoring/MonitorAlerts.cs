using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;

namespace Lockte.Web.Monitoring;

/// <summary>Settings <c>Monitor:Alerts</c>: where alerts go (e-mail, Telegram — either, both or none) and when they fire.</summary>
public sealed class AlertOptions
{
    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public bool SmtpSsl { get; set; } = true;
    public string? SmtpUser { get; set; }
    public string? SmtpPassword { get; set; }
    public string? From { get; set; }
    /// <summary>One or more addresses, separated by commas.</summary>
    public string? To { get; set; }
    public string? TelegramBotToken { get; set; }
    public string? TelegramChatId { get; set; }

    public double DiskPercent { get; set; } = 85;
    public double MemoryPercent { get; set; } = 90;
    /// <summary>CPU busy on average over the last 10 minutes.</summary>
    public double CpuPercent { get; set; } = 90;
    public int FailedLoginsPerHour { get; set; } = 20;
    /// <summary>The clock may be this far off before it alerts.</summary>
    public double ClockSeconds { get; set; } = 5;
    /// <summary>While a problem lasts, it is sent again after this long.</summary>
    public int RepeatHours { get; set; } = 6;

    public bool EmailConfigured => !string.IsNullOrWhiteSpace(SmtpHost) && !string.IsNullOrWhiteSpace(From) && !string.IsNullOrWhiteSpace(To);
    public bool TelegramConfigured => !string.IsNullOrWhiteSpace(TelegramBotToken) && !string.IsNullOrWhiteSpace(TelegramChatId);
}

public sealed record AlertEvent(DateTimeOffset At, string Key, bool Problem, string Message, string Result);

public sealed record ActiveAlert(string Key, string Message, DateTimeOffset Since);

/// <summary>Sends one message to every channel that is set up.</summary>
public sealed class AlertSender(MonitorOptions options, IHttpClientFactory http, ILogger<AlertSender> logger)
{
    public AlertOptions Settings => options.Alerts;

    /// <summary>"ส่งแล้ว: e-mail, Telegram" / "ยังไม่ได้ตั้งช่องทาง" / the errors.</summary>
    public async Task<string> SendAsync(string subject, string body, CancellationToken cancel = default)
    {
        var results = new List<string>();
        if (Settings.EmailConfigured)
            results.Add(await TryAsync("e-mail", () => EmailAsync(subject, body, cancel)));
        if (Settings.TelegramConfigured)
            results.Add(await TryAsync("Telegram", () => TelegramAsync($"{subject}\n{body}", cancel)));
        return results.Count == 0 ? "ยังไม่ได้ตั้งช่องทางแจ้งเตือน" : string.Join(", ", results);
    }

    private async Task<string> TryAsync(string channel, Func<Task> send)
    {
        try
        {
            await send();
            return $"{channel} ส่งแล้ว";
        }
        catch (Exception e) when (e is SmtpException or HttpRequestException or InvalidOperationException or FormatException or TaskCanceledException)
        {
            logger.LogWarning(e, "Monitor alert: {Channel} failed", channel);
            return $"{channel} ส่งไม่ได้: {e.Message}";
        }
    }

    private async Task EmailAsync(string subject, string body, CancellationToken cancel)
    {
        using var client = new SmtpClient(Settings.SmtpHost, Settings.SmtpPort) { EnableSsl = Settings.SmtpSsl };
        if (!string.IsNullOrWhiteSpace(Settings.SmtpUser)) client.Credentials = new NetworkCredential(Settings.SmtpUser, Settings.SmtpPassword);
        using var message = new MailMessage { From = new MailAddress(Settings.From!), Subject = subject, Body = body };
        foreach (var to in Settings.To!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) message.To.Add(to);
        await client.SendMailAsync(message, cancel);
    }

    private async Task TelegramAsync(string text, CancellationToken cancel)
    {
        using var client = http.CreateClient();
        using var response = await client.PostAsync($"https://api.telegram.org/bot{Settings.TelegramBotToken}/sendMessage",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["chat_id"] = Settings.TelegramChatId!, ["text"] = text }), cancel);
        response.EnsureSuccessStatusCode();
    }
}

/// <summary>
/// The problems found each minute (<see cref="MonitorSampler"/>): a new problem is sent at once, again every
/// <see cref="AlertOptions.RepeatHours"/> while it lasts, and once more when it is over. Kept in memory: a restart sends
/// the problems still there again.
/// </summary>
public sealed class MonitorAlerts(AlertSender sender, ILogger<MonitorAlerts> logger)
{
    private readonly ConcurrentDictionary<string, (ActiveAlert Alert, DateTimeOffset LastSent)> active = new();
    private readonly ConcurrentQueue<AlertEvent> events = new();

    public IReadOnlyList<ActiveAlert> Active => active.Values.Select(v => v.Alert).OrderBy(a => a.Since).ToList();
    public IReadOnlyList<AlertEvent> Recent => events.Reverse().Take(50).ToList();
    public AlertOptions Settings => sender.Settings;

    /// <summary>The problems now, by key → message. Keys not in it are over.</summary>
    public async Task UpdateAsync(IReadOnlyDictionary<string, string> problems, string hostName, DateTimeOffset now, CancellationToken cancel)
    {
        foreach (var (key, message) in problems)
        {
            if (active.TryGetValue(key, out var known))
            {
                if (now - known.LastSent < TimeSpan.FromHours(Math.Max(1, Settings.RepeatHours))) continue;
                active[key] = (known.Alert with { Message = message }, now);
                await SendAsync(key, true, $"⚠️ LOCKTE {hostName}: ยังมีปัญหา", message, now, cancel);
            }
            else
            {
                active[key] = (new ActiveAlert(key, message, now), now);
                await SendAsync(key, true, $"⚠️ LOCKTE {hostName}: {message}", message, now, cancel);
            }
        }
        foreach (var key in active.Keys.Except(problems.Keys).ToList())
            if (active.TryRemove(key, out var over))
                await SendAsync(key, false, $"✅ LOCKTE {hostName}: กลับเป็นปกติ", over.Alert.Message, now, cancel);
    }

    public async Task<string> SendTestAsync(string hostName, string admin)
    {
        var result = await sender.SendAsync($"LOCKTE {hostName}: ทดสอบการแจ้งเตือน", $"ส่งจากหน้า /admin/monitor โดย {admin}");
        Remember(new AlertEvent(DateTimeOffset.UtcNow, "test", false, "ทดสอบการแจ้งเตือน", result));
        return result;
    }

    private async Task SendAsync(string key, bool problem, string subject, string message, DateTimeOffset now, CancellationToken cancel)
    {
        var result = await sender.SendAsync(subject, problem ? message : $"หายแล้ว: {message}", cancel);
        logger.LogInformation("Monitor alert {Key} {State}: {Message} ({Result})", key, problem ? "problem" : "over", message, result);
        Remember(new AlertEvent(now, key, problem, message, result));
    }

    private void Remember(AlertEvent e)
    {
        events.Enqueue(e);
        while (events.Count > 100 && events.TryDequeue(out _)) { }
    }

    /// <summary>The rules: what in a snapshot counts as a problem now.</summary>
    public static Dictionary<string, string> Problems(
        AlertOptions o, MonitorSnapshot s, double? cpuTenMinutes, int failedLoginsLastHour, ClockCheck? clock, DateTimeOffset now)
    {
        var p = new Dictionary<string, string>();
        if (s.Disk is { } disk && disk.UsedPercent >= o.DiskPercent) p["disk"] = $"ดิสก์ใช้ไป {disk.UsedPercent:0}% (เกิน {o.DiskPercent:0}%)";
        if (s.Memory is { } mem && mem.UsedPercent >= o.MemoryPercent) p["memory"] = $"RAM ใช้ไป {mem.UsedPercent:0}% (เกิน {o.MemoryPercent:0}%)";
        if (cpuTenMinutes >= o.CpuPercent) p["cpu"] = $"CPU เฉลี่ย 10 นาที {cpuTenMinutes:0}% (เกิน {o.CpuPercent:0}%)";
        if (s.Database is null) p["database"] = $"ต่อฐานข้อมูลไม่ได้: {s.DatabaseError}";
        switch (s.Backup.State)
        {
            case BackupState.Missing: p["backup"] = "ไม่พบไฟล์ backup"; break;
            case BackupState.Stale: p["backup"] = $"backup ล่าสุดเก่ากว่า {BackupStatus.StaleAfter.TotalHours:0} ชั่วโมง"; break;
        }
        if (s.Backup.LastRun is { Ok: false } run) p["backup-run"] = $"backup ครั้งล่าสุดล้มเหลว: {run.Error}";
        if (s.Backup.LastRestoreTest is { } test)
        {
            if (!test.Ok) p["restore-test"] = $"ทดสอบกู้คืน backup ไม่ผ่าน: {test.Error ?? test.Mismatches}";
            else if (now - test.At > BackupStatus.RestoreTestStaleAfter) p["restore-test"] = "ไม่ได้ทดสอบกู้คืน backup เกิน 8 วัน";
        }
        foreach (var copy in s.Backup.Copies)
        {
            var name = copy.Key switch { "nas" => "สำรองไป NAS", "vm" => "สำรอง VM", _ => "สำรองไป Google Drive" };
            var problem = copy.State(now) switch
            {
                CopyState.NoResult => $"{name}: ยังไม่เคยมีผลการสำรอง",
                CopyState.Failed => $"{name}ล้มเหลว: {copy.Error}",
                CopyState.Stale => $"{name}: ไม่มีผลสำเร็จใหม่เกิน {(copy.StaleAfter.TotalDays >= 2 ? $"{copy.StaleAfter.TotalDays:0} วัน" : $"{copy.StaleAfter.TotalHours:0} ชั่วโมง")}",
                _ => null,
            };
            if (problem is not null) p["copy-" + copy.Key] = problem;
        }
        if (failedLoginsLastHour >= o.FailedLoginsPerHour) p["logins"] = $"login ไม่สำเร็จ {failedLoginsLastHour} ครั้งใน 1 ชั่วโมง";
        if (clock?.Offset is { } offset && Math.Abs(offset.TotalSeconds) > o.ClockSeconds) p["clock"] = $"นาฬิกาเครื่องคลาดไป {offset.TotalSeconds:0.0} วินาที";
        return p;
    }
}
