using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace Lockte.Web.Monitoring;

public sealed record ClockCheck(string Server, TimeSpan? Offset, string? Error);

public sealed record TlsCheck(string Endpoint, string? Subject, string? Issuer, DateTimeOffset? NotAfter, string? Error);

/// <summary>OS updates as Ubuntu's login message counts them, and whether a newer kernel waits for a restart.</summary>
public sealed record HostUpdates(int? Pending, int? Security, string? RunningKernel, string? NewestKernel)
{
    public bool? RebootForKernel => RunningKernel is null || NewestKernel is null ? null : RunningKernel != NewestKernel;
}

/// <summary>Checks of the server that are not in <c>/proc</c>: clock, HTTPS certificate, OS updates, df.</summary>
public static partial class HostChecks
{
    /// <summary>SNTP (RFC 4330): the server's clock against a time server; positive = this clock is behind.</summary>
    public static async Task<ClockCheck> ClockAsync(string server, CancellationToken cancel)
    {
        try
        {
            using var udp = new UdpClient();
            udp.Connect(server, 123);
            var request = new byte[48];
            request[0] = 0x1B; // LI 0, version 3, mode 3 (client)
            var sent = DateTimeOffset.UtcNow;
            await udp.SendAsync(request, cancel);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));
            var reply = (await udp.ReceiveAsync(timeout.Token)).Buffer;
            var received = DateTimeOffset.UtcNow;
            if (reply.Length < 48) return new(server, null, "คำตอบสั้นเกินไป");
            var serverReceive = NtpTime(reply, 32);
            var serverTransmit = NtpTime(reply, 40);
            var offset = ((serverReceive - sent) + (serverTransmit - received)) / 2;
            return new(server, offset, null);
        }
        catch (Exception e) when (e is SocketException or OperationCanceledException)
        {
            return new(server, null, cancel.IsCancellationRequested ? "ยกเลิก" : "ติดต่อ time server ไม่ได้");
        }
    }

    private static DateTimeOffset NtpTime(byte[] data, int at)
    {
        ulong seconds = (ulong)data[at] << 24 | (ulong)data[at + 1] << 16 | (ulong)data[at + 2] << 8 | data[at + 3];
        ulong fraction = (ulong)data[at + 4] << 24 | (ulong)data[at + 5] << 16 | (ulong)data[at + 6] << 8 | data[at + 7];
        var ms = seconds * 1000 + fraction * 1000 / 0x1_0000_0000UL;
        return new DateTimeOffset(1900, 1, 1, 0, 0, 0, TimeSpan.Zero).AddMilliseconds(ms);
    }

    /// <summary>The certificate the HTTPS proxy shows (<c>host:port</c>); not validated — Caddy's own CA is trusted only by the PCs.</summary>
    public static async Task<TlsCheck> TlsAsync(string endpoint, CancellationToken cancel)
    {
        try
        {
            var colon = endpoint.LastIndexOf(':');
            var host = colon > 0 ? endpoint[..colon] : endpoint;
            var port = colon > 0 && int.TryParse(endpoint[(colon + 1)..], out var p) ? p : 443;
            using var tcp = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            await tcp.ConnectAsync(host, port, timeout.Token);
            await using var ssl = new SslStream(tcp.GetStream(), false, (_, _, _, _) => true);
            // No SNI: Caddy answers with default_sni, the certificate the PCs get when they type the IP.
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = "" }, timeout.Token);
            if (ssl.RemoteCertificate is not { } remote) return new(endpoint, null, null, null, "ไม่มีใบรับรอง");
            using var cert = new X509Certificate2(remote);
            return new(endpoint, cert.GetNameInfo(X509NameType.SimpleName, false) is { Length: > 0 } n ? n : cert.Subject,
                cert.GetNameInfo(X509NameType.SimpleName, true), new DateTimeOffset(cert.NotAfter.ToUniversalTime(), TimeSpan.Zero), null);
        }
        catch (Exception e) when (e is SocketException or IOException or OperationCanceledException or System.Security.Authentication.AuthenticationException)
        {
            return new(endpoint, null, null, null, e.Message);
        }
    }

    /// <summary>
    /// <paramref name="updateNotifier"/> = the server's <c>/var/lib/update-notifier</c>, <paramref name="boot"/> = its <c>/boot</c>
    /// (both mounted read-only into the container); <paramref name="runningKernel"/> from <c>/proc/sys/kernel/osrelease</c>.
    /// </summary>
    public static HostUpdates Updates(string? updateNotifier, string? boot, string? runningKernel)
    {
        int? pending = null, security = null;
        if (!string.IsNullOrWhiteSpace(updateNotifier) && Directory.Exists(updateNotifier))
        {
            var file = Path.Combine(updateNotifier, "updates-available");
            if (File.Exists(file)) (pending, security) = ParseUpdatesAvailable(File.ReadAllText(file));
        }
        string? newest = null;
        if (!string.IsNullOrWhiteSpace(boot) && Directory.Exists(boot))
            newest = NewestKernel(Directory.GetFiles(boot, "vmlinuz-*").Select(Path.GetFileName).OfType<string>());
        return new(pending, security, runningKernel?.Trim(), newest);
    }

    /// <summary>"7 updates can be applied immediately." / "3 of these updates are standard security updates."</summary>
    public static (int? Pending, int? Security) ParseUpdatesAvailable(string text)
    {
        int? pending = UpdatesRegex().Match(text) is { Success: true } u ? int.Parse(u.Groups[1].Value) : null;
        int? security = SecurityRegex().Match(text) is { Success: true } s ? int.Parse(s.Groups[1].Value) : pending is null ? null : 0;
        return (pending, security);
    }

    /// <summary>The highest version among <c>vmlinuz-6.8.0-45-generic</c>-style names, without the prefix.</summary>
    public static string? NewestKernel(IEnumerable<string> files)
        => files.Select(f => f["vmlinuz-".Length..])
            .OrderBy(v => v, Comparer<string>.Create(CompareVersions))
            .LastOrDefault();

    private static int CompareVersions(string a, string b)
    {
        var x = NumberRegex().Matches(a).Select(m => long.Parse(m.Value)).ToArray();
        var y = NumberRegex().Matches(b).Select(m => long.Parse(m.Value)).ToArray();
        for (var i = 0; i < Math.Min(x.Length, y.Length); i++)
            if (x[i] != y[i]) return x[i].CompareTo(y[i]);
        return x.Length.CompareTo(y.Length);
    }

    /// <summary>Runs a short command (df) and returns its output, or null when it is not there (Windows) or fails.</summary>
    public static async Task<string?> RunAsync(string file, string arguments, CancellationToken cancel)
    {
        if (!OperatingSystem.IsLinux()) return null;
        try
        {
            using var process = Process.Start(new ProcessStartInfo(file, arguments) { RedirectStandardOutput = true, UseShellExecute = false });
            if (process is null) return null;
            var output = await process.StandardOutput.ReadToEndAsync(cancel);
            await process.WaitForExitAsync(cancel);
            return output;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { return null; }
    }

    [GeneratedRegex(@"(\d+) updates? can be applied immediately")]
    private static partial Regex UpdatesRegex();

    [GeneratedRegex(@"(\d+) of these updates (?:is a|are) (?:standard )?security updates?")]
    private static partial Regex SecurityRegex();

    [GeneratedRegex(@"\d+")]
    private static partial Regex NumberRegex();
}
