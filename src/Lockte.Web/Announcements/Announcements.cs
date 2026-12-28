using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Announcements;

/// <summary>ประกาศจากแอดมิน, shown under the top bar from <see cref="FromDate"/> to <see cref="ToDate"/> (both included).</summary>
public sealed class Announcement : IAudited
{
    public const int MessageLength = 500;

    public int Id { get; set; }
    public string Message { get; set; } = "";
    /// <summary>สำคัญ: red, and nobody can close it.</summary>
    public bool Important { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => Message.Length <= 60 ? Message : Message[..60];
}

/// <summary>Schema <c>notice</c>.</summary>
public sealed class AnnouncementDbContext(DbContextOptions<AnnouncementDbContext> options) : ModuleDbContext(options, Schema)
{
    public const string Schema = "notice";

    public DbSet<Announcement> Announcements => Set<Announcement>();

    protected override void ConfigureModel(ModelBuilder modelBuilder)
        => modelBuilder.Entity<Announcement>(a =>
        {
            a.Property(x => x.Message).HasMaxLength(Announcement.MessageLength);
            a.HasIndex(x => x.ToDate);
        });
}

/// <summary><paramref name="Id"/> null = a new one.</summary>
public sealed record AnnouncementInput(int? Id, string Message, bool Important, DateOnly FromDate, DateOnly ToDate);

/// <summary><paramref name="Version"/> changes with every edit, so a closed announcement that was edited shows again.</summary>
public sealed record AnnouncementRow(int Id, string Message, bool Important, DateOnly FromDate, DateOnly ToDate, string Version);

public sealed class AnnouncementService(AnnouncementDbContext db)
{
    public Task<List<AnnouncementRow>> ActiveAsync(DateOnly today)
        => ReadAsync(db.Announcements.Where(a => a.FromDate <= today && a.ToDate >= today)
            .OrderByDescending(a => a.Important).ThenByDescending(a => a.FromDate).ThenByDescending(a => a.Id));

    public Task<List<AnnouncementRow>> AllAsync()
        => ReadAsync(db.Announcements.OrderByDescending(a => a.FromDate).ThenByDescending(a => a.Id));

    /// <summary>Null when saved, otherwise what is wrong, for the screen.</summary>
    public async Task<string?> SaveAsync(AnnouncementInput input)
    {
        var message = input.Message.Trim();
        if (message.Length == 0) return "ใส่ข้อความประกาศ";
        if (message.Length > Announcement.MessageLength) return $"ข้อความยาวเกิน {Announcement.MessageLength} ตัวอักษร";
        if (input.ToDate < input.FromDate) return "วันสิ้นสุดต้องไม่ก่อนวันเริ่ม";

        var row = input.Id is { } id ? await db.Announcements.FirstOrDefaultAsync(a => a.Id == id) : null;
        if (input.Id is not null && row is null) return "ประกาศนี้ถูกลบไปแล้ว";
        if (row is null) db.Announcements.Add(row = new Announcement());
        (row.Message, row.Important, row.FromDate, row.ToDate) = (message, input.Important, input.FromDate, input.ToDate);
        await db.SaveChangesAsync();
        return null;
    }

    public async Task DeleteAsync(int id)
    {
        if (await db.Announcements.FirstOrDefaultAsync(a => a.Id == id) is not { } row) return;
        db.Announcements.Remove(row);
        await db.SaveChangesAsync();
    }

    private static async Task<List<AnnouncementRow>> ReadAsync(IQueryable<Announcement> query)
        => [.. (await query.AsNoTracking().ToListAsync()).Select(a =>
            new AnnouncementRow(a.Id, a.Message, a.Important, a.FromDate, a.ToDate, $"{a.Id}-{a.UpdatedAt.ToUnixTimeMilliseconds()}"))];
}

public static class AnnouncementRegistration
{
    public static IServiceCollection AddAnnouncements(this IServiceCollection services, string connectionString)
    {
        services.AddModuleDbContext<AnnouncementDbContext>(connectionString, AnnouncementDbContext.Schema);
        services.AddScoped<AnnouncementService>();
        return services;
    }
}
