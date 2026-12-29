using Lockte.SharedKernel.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Lockte.Web.Accounts;

/// <summary>
/// ผู้ใช้ระบบ (#39): ชื่อ user ตั้งเอง + ชื่อที่แสดง ไม่ผูกทะเบียนพนักงาน ไม่มี role (มีเพียงธง "ดูข้อมูลค่าจ้างได้" ต่อ user, #277,
/// และสิทธิ์เข้าโปรแกรมต่อ user, ADR 0005).
/// Deactivated, or deleted by the admin; the change history keeps the user name as text either way.
/// </summary>
public sealed class AppUser : IdentityUser, IAudited
{
    public const string AdminUserName = "admin";

    public string DisplayName { get; set; } = "";

    /// <summary>ผู้ดูแลระบบ: sees only the administration pages. The account <see cref="AdminUserName"/> is always one.</summary>
    public bool IsAdmin { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// #277 ดูข้อมูลค่าจ้างได้ — set per user by the admin. The admin account never sees ข้อมูลค่าจ้าง whatever this says
    /// (see <see cref="AccountClaims.CanViewPay"/>). New users start without it; users that existed before #277 got it.
    /// </summary>
    public bool CanViewPay { get; set; }

    /// <summary>
    /// ADR 0005 เข้าโปรแกรมได้: the program keys this user may open, comma-separated (<see cref="ProgramAccess"/>).
    /// New users start with none; users that existed before ADR 0005 got all. The admin account opens no program whatever this says.
    /// </summary>
    public string Programs { get; set; } = "";

    /// <summary>
    /// ดูอย่างเดียว: the keys among <see cref="Programs"/> in which the user looks and prints but changes nothing;
    /// stored the same way. Never the admin.
    /// </summary>
    public string ReadOnlyPrograms { get; set; } = "";

    /// <summary>Set by a temporary password; the user must choose a new one before using the system.</summary>
    public bool MustChangePassword { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => UserName ?? "";
}
