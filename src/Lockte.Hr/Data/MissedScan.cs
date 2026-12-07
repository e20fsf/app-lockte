using System.Globalization;
using Lockte.SharedKernel.Persistence;

namespace Lockte.Hr.Data;

/// <summary>
/// สแกนนิ้วไม่ติดหรือไม่ได้สแกนนิ้ว (แก้ครั้งที่ 18, new in the web system — the legacy kept it in a monthly Excel sheet): one time an
/// employee's scan is missing on a day. An employee may have several on one day (เข้า and ออก), so nothing is unique.
/// </summary>
internal sealed class MissedScan : IAudited
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    /// <summary>เวลา as typed ("12.00", "07.45", "เช้า"): free text on purpose — the user asked for no format lock.</summary>
    public string? Time { get; set; }
    public string? Remark { get; set; }

    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];

    string IHasBusinessKey.BusinessKey => $"{Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} {Employee?.Code} {Time}";
}
