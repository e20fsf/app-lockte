using Lockte.Hr.Data;
using Lockte.SharedKernel;
using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Hr;

public sealed record MissedScanDto(int Id, DateOnly Date, int EmployeeId, string EmployeeCode, string EmployeeName, string? Time, string? Remark,
    byte[] RowVersion);

public sealed record MissedScanInput(int? Id, DateOnly? Date, int? EmployeeId, string? Time, string? Remark, byte[]? RowVersion);

/// <summary>One employee's line of the report: every missed scan of the range, in date order.</summary>
public sealed record MissedScanReportLine(string EmployeeCode, string EmployeeName, IReadOnlyList<MissedScanEntry> Entries);

public sealed record MissedScanEntry(DateOnly Date, string? Time)
{
    /// <summary>"4/12/2569 ( 12.00 )" as the Excel sheet wrote it; only the date when no time was typed.</summary>
    public string Text => Time is null ? ThaiDate.Format(Date) : $"{ThaiDate.Format(Date)} ( {Time} )";
}

/// <summary>
/// รายงานพนักงานสแกนนิ้วไม่ติดหรือไม่ได้สแกนนิ้ว (แก้ครั้งที่ 18): one line per employee, by รหัส. The title names the month when the range is
/// one whole calendar month ("สรุปไม่สแกนนิ้วประจำเดือน ธันวาคม 2569", as the Excel sheet), otherwise the range is printed under it.
/// </summary>
public sealed record MissedScanReport(DateOnly From, DateOnly To, string? EmployeeCode, IReadOnlyList<MissedScanReportLine> Lines)
{
    public const string BaseTitle = "สรุปไม่สแกนนิ้ว";

    public bool IsWholeMonth => From.Day == 1 && To == From.AddMonths(1).AddDays(-1);

    public string Title => IsWholeMonth
        ? $"{BaseTitle}ประจำเดือน {ThaiDate.Culture.DateTimeFormat.GetMonthName(From.Month)} {From.Year + 543}"
        : BaseTitle;

    public int Count => Lines.Sum(l => l.Entries.Count);
}

/// <summary>
/// บันทึก/แก้/ลบ สแกนนิ้วไม่ติด (แก้ครั้งที่ 18). A date and an employee are required; เวลา is free text (no format check, as asked).
/// Edits and deletes carry the rowversion the screen loaded.
/// </summary>
public sealed class MissedScanRegistry(HrDbContext db)
{
    public const int TimeLength = 20;
    public const int RemarkLength = 255;

    public async Task<ServiceResult> SaveAsync(MissedScanInput input)
    {
        var time = string.IsNullOrWhiteSpace(input.Time) ? null : input.Time.Trim();
        var remark = string.IsNullOrWhiteSpace(input.Remark) ? null : input.Remark.Trim();
        if (input.Date is not { } date) return ServiceResult.Fail("กรุณากรอกวันที่");
        if (input.EmployeeId is not { } employeeId) return ServiceResult.Fail("กรุณาเลือกพนักงาน");
        if (time?.Length > TimeLength) return ServiceResult.Fail($"เวลายาวได้ไม่เกิน {TimeLength} ตัว");
        if (remark?.Length > RemarkLength) return ServiceResult.Fail($"หมายเหตุยาวได้ไม่เกิน {RemarkLength} ตัว");
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == employeeId);
        if (employee is null) return ServiceResult.Fail("ไม่พบพนักงานที่เลือก");

        MissedScan? row;
        if (input.Id is { } id)
        {
            row = await LoadAsync(id, input.RowVersion);
            if (row is null) return ServiceResult.Fail("ไม่พบรายการนี้ อาจถูกลบไปแล้ว");
        }
        else
        {
            row = db.MissedScans.Add(new MissedScan()).Entity;
        }
        row.Date = date;
        row.Employee = employee;
        row.Time = time;
        row.Remark = remark;
        await db.SaveChangesAsync();
        return ServiceResult.Ok(row.Id);
    }

    /// <summary>Deleting a row that is already gone succeeds.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, byte[] loadedRowVersion)
    {
        if (await LoadAsync(id, loadedRowVersion) is not { } row) return ServiceResult.Ok();
        db.MissedScans.Remove(row);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<MissedScan?> LoadAsync(int id, byte[]? loadedRowVersion)
    {
        var row = await db.MissedScans.Include(m => m.Employee).FirstOrDefaultAsync(m => m.Id == id);
        row?.ExpectRowVersion(loadedRowVersion
            ?? throw new ArgumentException("Editing needs the rowversion the screen loaded.", nameof(loadedRowVersion)));
        return row;
    }
}

/// <summary>The read side of สแกนนิ้วไม่ติด: the rows of a range for the screen, and the report.</summary>
public sealed class MissedScanDirectory(HrDbContext db)
{
    /// <summary>Rows dated in the range (both ends included), by date, รหัส, then the order they were keyed.</summary>
    public async Task<IReadOnlyList<MissedScanDto>> ListAsync(DateOnly from, DateOnly to, int? employeeId = null)
    {
        var rows = await db.MissedScans.AsNoTracking()
            .Where(m => m.Date >= from && m.Date <= to && (employeeId == null || m.EmployeeId == employeeId))
            .Select(m => new MissedScanDto(m.Id, m.Date, m.EmployeeId, m.Employee.Code, m.Employee.Name, m.Time, m.Remark, m.RowVersion))
            .ToListAsync();
        return rows.OrderBy(r => r.Date).ThenBy(r => r.EmployeeCode, StringComparer.Ordinal).ThenBy(r => r.Id).ToList();
    }

    public async Task<MissedScanReport> GetReportAsync(DateOnly from, DateOnly to, int? employeeId)
    {
        var rows = await ListAsync(from, to, employeeId);
        var lines = rows.GroupBy(r => (r.EmployeeCode, r.EmployeeName))
            .OrderBy(g => g.Key.EmployeeCode, StringComparer.Ordinal)
            .Select(g => new MissedScanReportLine(g.Key.EmployeeCode, g.Key.EmployeeName, g.Select(r => new MissedScanEntry(r.Date, r.Time)).ToList()))
            .ToList();
        var code = employeeId is { } id ? await db.Employees.Where(e => e.Id == id).Select(e => e.Code).FirstOrDefaultAsync() : null;
        return new MissedScanReport(from, to, code, lines);
    }
}
