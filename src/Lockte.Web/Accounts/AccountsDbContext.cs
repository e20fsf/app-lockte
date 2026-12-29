using Lockte.SharedKernel.Persistence;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Accounts;

/// <summary>
/// Login accounts, schema <c>auth</c>, owned by the web host (ADR 0002: one login for the whole app).
/// No roles (#39), so the role tables are not created. Must derive from Identity, so it repeats what
/// <see cref="ModuleDbContext"/> does.
/// </summary>
public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options) : IdentityUserContext<AppUser>(options), IAlwaysWritable
{
    public const string Schema = "auth";

    public DbSet<UserLastProgram> LastPrograms => Set<UserLastProgram>();

    public DbSet<EditLock> EditLocks => Set<EditLock>();

    public DbSet<UserTheme> Themes => Set<UserTheme>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema);
        builder.Entity<AppUser>(user =>
        {
            user.HasAuditName("ผู้ใช้");
            user.Property(u => u.UserName).HasAuditName("ชื่อ user");
            user.Property(u => u.DisplayName).HasMaxLength(UserAdminService.DisplayNameLength).IsRequired().HasAuditName("ชื่อที่แสดง");
            user.Property(u => u.IsActive).HasAuditName("ใช้งาน");
            user.Property(u => u.IsAdmin).HasAuditName("admin");
            user.Property(u => u.CanViewPay).HasAuditName("ดูข้อมูลค่าจ้างได้");
            user.Property(u => u.ReadOnlyPrograms).HasAuditName("ดูอย่างเดียว");
            user.Property(u => u.Programs).HasMaxLength(100).IsRequired().HasAuditName("เข้าโปรแกรมได้");
            user.Property(u => u.MustChangePassword).HasAuditName("ต้องเปลี่ยนรหัส");
            user.Property(u => u.PasswordHash).HasAuditName("รหัสผ่าน").IsSecret();
            // Written by every login attempt, derived copies, or Identity features this system does not use.
            user.Property(u => u.AccessFailedCount).IsBookkeeping();
            user.Property(u => u.LockoutEnd).IsBookkeeping();
            user.Property(u => u.LockoutEnabled).IsBookkeeping();
            user.Property(u => u.SecurityStamp).IsBookkeeping();
            user.Property(u => u.NormalizedUserName).IsBookkeeping();
            user.Property(u => u.NormalizedEmail).IsBookkeeping();
            user.Property(u => u.EmailConfirmed).IsBookkeeping();
            user.Property(u => u.PhoneNumberConfirmed).IsBookkeeping();
            user.Property(u => u.TwoFactorEnabled).IsBookkeeping();
        });
        builder.Entity<UserLastProgram>(p =>
        {
            p.HasKey(x => x.UserId);
            p.Property(x => x.Program).HasMaxLength(UserLastProgram.ProgramLength);
            p.HasOne<AppUser>().WithOne().HasForeignKey<UserLastProgram>(x => x.UserId);
        });
        builder.Entity<UserTheme>(t =>
        {
            t.HasKey(x => x.UserId);
            t.Property(x => x.Theme).HasMaxLength(UserTheme.ThemeLength);
            t.HasOne<AppUser>().WithOne().HasForeignKey<UserTheme>(x => x.UserId);
        });
        builder.Entity<EditLock>(l =>
        {
            l.Property(x => x.Key).HasMaxLength(EditLock.KeyLength).IsRequired();
            l.HasIndex(x => x.Key).IsUnique();
            l.Property(x => x.UserName).HasMaxLength(256).IsRequired();
            l.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
        });
        builder.ApplyLockteConventions();
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
        => DbContextConcurrencyExtensions.SaveWithConflictCheck(() => base.SaveChanges(acceptAllChangesOnSuccess));

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        => DbContextConcurrencyExtensions.SaveWithConflictCheckAsync(() => base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken));
}
