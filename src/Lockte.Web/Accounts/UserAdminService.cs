using Lockte.SharedKernel.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Web.Accounts;

/// <summary>
/// หน้าจัดการ user ของบัญชี admin (#39): เพิ่ม, ปิดใช้งาน, ลบออกจากระบบ, ตั้งรหัสชั่วคราว — plus the server-side admin reset.
/// Changes that came from a list the admin loaded carry its rowversion; a newer save by someone else
/// throws <see cref="ConcurrencyConflictException"/>.
/// </summary>
public sealed class UserAdminService(UserManager<AppUser> users, AccountsDbContext db, TimeProvider clock, ICurrentUser currentUser)
{
    public const string AdminDisplayName = "ผู้ดูแลระบบ";
    public const int DisplayNameLength = 100;

    /// <summary>ชื่อที่แสดง as it is kept: trimmed, English letters in capitals (Thai has none).</summary>
    public static string NormalizeDisplayName(string displayName) => displayName.Trim().ToUpperInvariant();

    public async Task<IReadOnlyList<UserSummary>> ListAsync()
    {
        var now = clock.GetUtcNow();
        var rows = await db.Users.AsNoTracking().OrderByDescending(u => u.IsAdmin).ThenBy(u => u.UserName).ToListAsync();
        return rows.Select(u => new UserSummary(
            u.Id, u.UserName!, u.DisplayName, u.IsAdmin, u.IsActive, u.MustChangePassword, u.CanViewPay,
            u.IsAdmin ? [] : ProgramAccess.Parse(u.Programs),
            u.IsAdmin ? [] : ProgramAccess.Parse(u.ReadOnlyPrograms),
            u.LockoutEnd > now ? u.LockoutEnd : null,
            u.CreatedBy, u.CreatedAt, u.UpdatedBy, u.UpdatedAt, u.RowVersion)).ToList();
    }

    /// <summary>
    /// New user starts with a temporary password and must change it at first login; it may open only the
    /// <paramref name="programs"/> given (none when omitted, ADR 0005).
    /// </summary>
    public async Task<AccountResult> CreateAsync(string userName, string displayName, string temporaryPassword, bool canViewPay = false,
        IEnumerable<string>? programs = null, IEnumerable<string>? readOnlyPrograms = null, bool isAdmin = false)
    {
        userName = userName.Trim();
        displayName = NormalizeDisplayName(displayName);
        if (userName.Length == 0) return AccountResult.Fail("กรุณากรอกชื่อ user");
        if (displayName.Length == 0) return AccountResult.Fail("กรุณากรอกชื่อที่แสดง");
        if (string.Equals(userName, AppUser.AdminUserName, StringComparison.OrdinalIgnoreCase))
            return AccountResult.Fail($"ชื่อ user '{AppUser.AdminUserName}' สงวนไว้สำหรับผู้ดูแลระบบ");

        var user = new AppUser { UserName = userName, DisplayName = displayName, MustChangePassword = true };
        Grant(user, isAdmin, programs, readOnlyPrograms, canViewPay);
        return AccountResult.From(await users.CreateAsync(user, temporaryPassword));
    }

    /// <summary>
    /// <c>seed-users</c>: creates each user of <paramref name="sheet"/> that does not exist yet, all with the same temporary
    /// password. A user that exists (by user name) is left exactly as it is, so the command can run again safely.
    /// </summary>
    public async Task<SeedUsersResult> CreateMissingAsync(IEnumerable<InitialUser> sheet, string temporaryPassword)
    {
        var created = new List<string>();
        var skipped = new List<string>();
        var errors = new List<string>();
        foreach (var entry in sheet)
        {
            if (await users.FindByNameAsync(entry.UserName) is not null)
            {
                skipped.Add(entry.UserName);
                continue;
            }
            var result = await CreateAsync(entry.UserName, entry.DisplayName, temporaryPassword, canViewPay: false, entry.Programs);
            if (result.Succeeded) created.Add(entry.UserName);
            else errors.AddRange(result.Errors.Select(e => $"{entry.UserName}: {e}"));
        }
        return new SeedUsersResult(created, skipped, errors);
    }

    /// <summary>ปิดใช้งาน / เปิดใช้งาน. A deactivated user can no longer log in and open sessions end at the next revalidation.</summary>
    public async Task<AccountResult> SetActiveAsync(string userId, bool active, byte[] loadedRowVersion)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Fail("ไม่พบผู้ใช้");
        if (!active && IsMainAdmin(user)) return AccountResult.Fail("ปิดใช้งานบัญชี admin ไม่ได้");
        if (!active && IsSelf(user)) return AccountResult.Fail("ปิดใช้งานบัญชีของตัวเองไม่ได้");

        user.ExpectRowVersion(loadedRowVersion);
        user.IsActive = active;
        return AccountResult.From(await users.UpdateSecurityStampAsync(user));
    }

    /// <summary>
    /// ลบออกจากระบบ: the account and its preferences are gone and its open sessions end at the next revalidation. What the user
    /// recorded, and the change history (which keeps the user name as text, the deletion included), stay. The admin account cannot
    /// be deleted. Deleting a user already gone succeeds.
    /// </summary>
    public async Task<AccountResult> DeleteAsync(string userId, byte[] loadedRowVersion)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Ok;
        if (IsMainAdmin(user)) return AccountResult.Fail("ลบบัญชี admin ไม่ได้");
        if (IsSelf(user)) return AccountResult.Fail("ลบบัญชีของตัวเองไม่ได้");

        user.ExpectRowVersion(loadedRowVersion);
        return AccountResult.From(await users.DeleteAsync(user));
    }

    /// <summary>
    /// แก้ชื่อที่แสดง (UAT 2026-11-24, e.g. the spare users สำรอง given to a person). In the change history; the user's open
    /// sessions are not ended — the app bar shows the new name from the next login.
    /// </summary>
    public async Task<AccountResult> SetDisplayNameAsync(string userId, string displayName, byte[] loadedRowVersion)
    {
        displayName = NormalizeDisplayName(displayName);
        if (displayName.Length == 0) return AccountResult.Fail("กรุณากรอกชื่อที่แสดง");
        if (displayName.Length > DisplayNameLength) return AccountResult.Fail($"ชื่อที่แสดงยาวได้ไม่เกิน {DisplayNameLength} ตัว");
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Fail("ไม่พบผู้ใช้");

        user.ExpectRowVersion(loadedRowVersion);
        if (user.DisplayName == displayName) return AccountResult.Ok;
        user.DisplayName = displayName;
        return AccountResult.From(await users.UpdateAsync(user));
    }

    /// <summary>
    /// #277 ดูข้อมูลค่าจ้างได้. The change is in the change history like any other edit; the new security stamp ends the
    /// user's open sessions so the next login carries the new right (the login cookie holds it as a claim).
    /// The admin account has no such right whatever is stored.
    /// </summary>
    public async Task<AccountResult> SetCanViewPayAsync(string userId, bool canViewPay, byte[] loadedRowVersion)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Fail("ไม่พบผู้ใช้");
        if (user.IsAdmin) return AccountResult.Fail("บัญชี admin ดูข้อมูลค่าจ้างไม่ได้");

        user.ExpectRowVersion(loadedRowVersion);
        user.CanViewPay = canViewPay;
        return AccountResult.From(await users.UpdateSecurityStampAsync(user));
    }

    /// <summary>
    /// แก้สิทธิ์: name, type, programs and pay right in one save. In the change history; a change of rights ends the user's
    /// open sessions so the next login carries them. The account <c>admin</c> and one's own account stay what they are.
    /// </summary>
    public async Task<AccountResult> SaveAccessAsync(string userId, UserAccess access, byte[] loadedRowVersion)
    {
        var displayName = NormalizeDisplayName(access.DisplayName);
        if (displayName.Length == 0) return AccountResult.Fail("กรุณากรอกชื่อที่แสดง");
        if (displayName.Length > DisplayNameLength) return AccountResult.Fail($"ชื่อที่แสดงยาวได้ไม่เกิน {DisplayNameLength} ตัว");
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Fail("ไม่พบผู้ใช้");
        if (access.IsAdmin != user.IsAdmin && (IsMainAdmin(user) || IsSelf(user)))
            return AccountResult.Fail("เปลี่ยนประเภทของบัญชี admin หรือของตัวเองไม่ได้");

        user.ExpectRowVersion(loadedRowVersion);
        var before = (user.IsAdmin, user.Programs, user.ReadOnlyPrograms, user.CanViewPay);
        user.DisplayName = displayName;
        Grant(user, access.IsAdmin, access.Programs, access.ReadOnlyPrograms, access.CanViewPay);
        return AccountResult.From(before == (user.IsAdmin, user.Programs, user.ReadOnlyPrograms, user.CanViewPay)
            ? await users.UpdateAsync(user)
            : await users.UpdateSecurityStampAsync(user));
    }

    private static void Grant(AppUser user, bool isAdmin, IEnumerable<string>? programs, IEnumerable<string>? readOnlyPrograms, bool canViewPay)
    {
        user.IsAdmin = isAdmin;
        user.Programs = isAdmin ? "" : ProgramAccess.Format(programs);
        var given = ProgramAccess.Parse(user.Programs);
        user.ReadOnlyPrograms = ProgramAccess.Format((readOnlyPrograms ?? []).Where(given.Contains));
        user.CanViewPay = !isAdmin && canViewPay;
    }

    private static bool IsMainAdmin(AppUser user)
        => string.Equals(user.UserName, AppUser.AdminUserName, StringComparison.OrdinalIgnoreCase);

    private bool IsSelf(AppUser user) => string.Equals(user.UserName, currentUser.UserName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// ADR 0005 เข้าโปรแกรมได้. Like <see cref="SetCanViewPayAsync"/>: in the change history, and the new security stamp
    /// ends the user's open sessions so the next login carries the new programs.
    /// </summary>
    public async Task<AccountResult> SetProgramsAsync(string userId, IEnumerable<string> programs, byte[] loadedRowVersion)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Fail("ไม่พบผู้ใช้");
        if (user.IsAdmin) return AccountResult.Fail("บัญชี admin เข้าโปรแกรมงานไม่ได้");

        user.ExpectRowVersion(loadedRowVersion);
        user.Programs = ProgramAccess.Format(programs);
        var given = ProgramAccess.Parse(user.Programs);
        user.ReadOnlyPrograms = ProgramAccess.Format(ProgramAccess.Parse(user.ReadOnlyPrograms).Where(given.Contains));
        return AccountResult.From(await users.UpdateSecurityStampAsync(user));
    }

    /// <summary>Sets a temporary password for a user who forgot theirs; also lifts a lockout.</summary>
    public async Task<AccountResult> SetTemporaryPasswordAsync(string userId, string temporaryPassword, byte[] loadedRowVersion)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Fail("ไม่พบผู้ใช้");

        user.ExpectRowVersion(loadedRowVersion);
        return await ApplyTemporaryPasswordAsync(user, temporaryPassword);
    }

    /// <summary>Lifts a lockout (too many wrong passwords) now instead of when it runs out; the password stays (/admin/monitor).</summary>
    public async Task<AccountResult> UnlockAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return AccountResult.Fail("ไม่พบผู้ใช้");
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        return AccountResult.From(await users.UpdateAsync(user));
    }

    /// <summary>
    /// The server command <c>Lockte.Web reset-admin</c>: creates the admin account if missing, otherwise
    /// re-enables and unlocks it. Either way the password is temporary.
    /// </summary>
    public async Task<AccountResult> ResetAdminAsync(string password)
    {
        var admin = await users.FindByNameAsync(AppUser.AdminUserName);
        if (admin is null)
        {
            admin = new AppUser
            {
                UserName = AppUser.AdminUserName, DisplayName = AdminDisplayName, IsAdmin = true, MustChangePassword = true,
            };
            return AccountResult.From(await users.CreateAsync(admin, password));
        }

        admin.IsAdmin = true;
        admin.IsActive = true;
        return await ApplyTemporaryPasswordAsync(admin, password);
    }

    private async Task<AccountResult> ApplyTemporaryPasswordAsync(AppUser user, string password)
    {
        var errors = new List<string>();
        foreach (var validator in users.PasswordValidators)
        {
            var check = await validator.ValidateAsync(users, user, password);
            errors.AddRange(check.Errors.Select(e => e.Description));
        }
        if (errors.Count > 0) return new AccountResult(false, errors);

        user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
        user.MustChangePassword = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        // New stamp also ends the user's open sessions; saved in one update with the fields above.
        return AccountResult.From(await users.UpdateSecurityStampAsync(user));
    }
}
