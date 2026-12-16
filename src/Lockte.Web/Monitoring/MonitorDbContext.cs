using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Monitoring;

/// <summary>
/// Schema <c>monitor</c>: what /admin/monitor keeps over time — one sample a minute (graphs) and every login attempt with its IP
/// (security). Not business data: neither is audited, and both are pruned (<see cref="MonitorSampler"/>).
/// </summary>
public sealed class MonitorDbContext(DbContextOptions<MonitorDbContext> options) : ModuleDbContext(options, Schema)
{
    public const string Schema = "monitor";

    public DbSet<MonitorSample> Samples => Set<MonitorSample>();
    public DbSet<LoginAttempt> LoginAttempts => Set<LoginAttempt>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MonitorSample>(s => s.HasIndex(x => x.At));
        modelBuilder.Entity<LoginAttempt>(a =>
        {
            a.Property(x => x.UserName).HasMaxLength(256);
            a.Property(x => x.Ip).HasMaxLength(64);
            a.Property(x => x.Reason).HasMaxLength(200);
            a.HasIndex(x => x.At);
        });
    }
}

/// <summary>The server and the app at one minute (null = could not be read then).</summary>
public sealed class MonitorSample
{
    public long Id { get; set; }
    public DateTimeOffset At { get; set; }
    public double? CpuPercent { get; set; }
    public double? MemoryPercent { get; set; }
    public double? DiskPercent { get; set; }
    public double? Load1 { get; set; }
    public long? DatabaseBytes { get; set; }
    public int? Connections { get; set; }
    public int OnlineUsers { get; set; }
    public long AppMemoryBytes { get; set; }
}

/// <summary>One try at the login page: who, from where, and the outcome.</summary>
public sealed class LoginAttempt
{
    public long Id { get; set; }
    public DateTimeOffset At { get; set; }
    public string UserName { get; set; } = "";
    public string? Ip { get; set; }
    public bool Succeeded { get; set; }
    public string? Reason { get; set; }
}

/// <summary>Writes <see cref="LoginAttempt"/>s for <see cref="Accounts.AccountService"/>.</summary>
public sealed class LoginAttemptLog(MonitorDbContext db, TimeProvider clock)
{
    public async Task RecordAsync(string userName, string? ip, bool succeeded, string? reason)
    {
        db.LoginAttempts.Add(new LoginAttempt
        {
            At = clock.GetUtcNow(), UserName = Cut(userName, 256), Ip = ip is null ? null : Cut(ip, 64),
            Succeeded = succeeded, Reason = string.IsNullOrEmpty(reason) ? null : Cut(reason, 200),
        });
        await db.SaveChangesAsync();
    }

    private static string Cut(string value, int length) => value.Length <= length ? value : value[..length];
}

public static class MonitorDataRegistration
{
    public static IServiceCollection AddMonitorData(this IServiceCollection services, string connectionString)
    {
        services.AddModuleDbContext<MonitorDbContext>(connectionString, MonitorDbContext.Schema);
        services.AddScoped<LoginAttemptLog>();
        return services;
    }
}
