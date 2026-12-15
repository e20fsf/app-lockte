using Lockte.Hr.Data;
using Lockte.SharedKernel;
using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Hr;

/// <summary>
/// The writes of การลา (SCR-30/31). Hand entry on one person: every change, also ลบตามช่วงวัน, is kept row by row in
/// the history. Edits and deletes of one row carry the rowversion the screen loaded; a newer save by someone else
/// throws <see cref="ConcurrencyConflictException"/>.
/// </summary>
public sealed class LeaveRegistry(HrDbContext db, TimeProvider clock, IPayAccess pay)
{
    public const string LeaveTable = "การลา";
    /// <summary>T-LEAVE.REMARK size.</summary>
    public const int RemarkLength = 28;
    public static readonly TimeOnly DefaultFromTime = new(8, 0);
    public static readonly TimeOnly DefaultToTime = new(17, 0);

    /// <summary>
    /// บันทึก/แก้ทีละแถว. BR-020 runs when ได้ค่าแรง is chosen — a new row with Y/N or a saved row whose Y/N changed (#41) —
    /// and, since แก้ครั้งที่ 19 (the legacy did not), when a saved row changes its จำนวนวัน, ประเภท or วันเริ่มลา. A failed check
    /// saves nothing. แก้ครั้งที่ 19 also: a row keyed or changed past what is left of a limited type is refused whatever ได้ค่าแรง
    /// says (the legacy let N through). A saved row already over its limit can still have the rest (เหตุผล, วันที่บันทึก, times)
    /// edited, or be changed to N. "ใช้ไปแล้ว" = the employee's other rows, ได้ค่าแรง or not, whose FROM_D is in
    /// the calendar year of this row's FROM_D (Q-27, instead of the legacy LEAVE table emptied once a year).
    /// BR-021: a ได้ค่าแรง row whose PAY is still 0 gets PAY = SUM_D × SALA_DAY (ไม่ปัด) × <see cref="LeaveTypes.PayRate"/> (50% for SR 17, #346).
    /// แก้ครั้งที่ 19: PAY is worked out again when จำนวนวัน or ประเภท changes, and cleared when the row stops being ได้ค่าแรง; otherwise it stays.
    /// Unlike the legacy, a row needs dates in order, SUM_D above 0 and an SR of T-ประเภทการลางาน.
    /// </summary>
    public async Task<LeaveSaveResult> SaveAsync(LeaveInput input)
    {
        if (await ValidateAsync(input) is { } error) return new(error, null);
        var (employeeId, from, days, type) = (input.EmployeeId!.Value, input.FromDate!.Value, input.Days!.Value, input.Type!.Trim());
        var employee = await db.Employees.FirstAsync(e => e.Id == employeeId);

        Leave? row = null;
        if (input.Id is { } id)
        {
            row = await LoadAsync(id, input.RowVersion);
            if (row is null) return new(ServiceResult.Fail("ไม่พบรายการนี้ อาจถูกลบไปแล้ว"), null);
        }

        var paidChanged = row is null || row.Paid != input.Paid;
        var amountChanged = row is not null && (row.Days != days || row.Type != type);
        LeaveQuotaCheck? quota = null;
        var (to, fromTime, toTime) = (input.ToDate!.Value, input.FromTime ?? DefaultFromTime, input.ToTime ?? DefaultToTime);
        var keyedChanged = row is null || amountChanged || row.FromDate != from || row.ToDate != to || row.FromTime != fromTime || row.ToTime != toTime;
        if (keyedChanged && await OverAsync(employee, from, to, fromTime, toTime, days, type, row?.Id, input.Paid == true) is { } over)
            return new(ServiceResult.Fail(over.Message!), over);
        if (input.Paid is { } paid && (paidChanged || (paid && keyedChanged)))
        {
            // taking ได้ค่าแรง off a saved ลาคลอด is how a row over its right is put straight: never refused
            quota = type == LeaveTypes.Maternity && !paid && !keyedChanged
                ? new(true, LeaveQuota.SaveMessage)
                : await CheckAsync(employee, from, to, days, type, paid, row?.Id);
            if (!quota.CanSave) return new(ServiceResult.Fail(quota.Message!), quota);
        }

        if (row is null)
        {
            // #277: without the right to see ค่าแรง, the screen's wage is masked: take it from the register.
            // #354: the wage is whole baht before PAY is worked out from it, as it will be when read back
            row = db.Leaves.Add(new Leave { DailyWage = Rounding.RndA(pay.CanViewPay ? input.DailyWage ?? employee.DailyWage : employee.DailyWage) }).Entity;
        }
        else if (pay.CanViewPay && input.DailyWage is { } wage)
        {
            row.DailyWage = Rounding.RndA(wage);
        }
        row.Employee = employee;
        row.RecordedOn = input.RecordedOn ?? (row.Id == 0 ? Today : row.RecordedOn);
        row.FromDate = from;
        row.ToDate = input.ToDate!.Value;
        row.FromTime = input.FromTime ?? DefaultFromTime;
        row.ToTime = input.ToTime ?? DefaultToTime;
        row.Days = days;
        row.Type = type;
        row.Paid = input.Paid;
        row.Remark = string.IsNullOrWhiteSpace(input.Remark) ? null : input.Remark.Trim();
        if (row.Paid != true && paidChanged) row.Pay = 0;
        else if (row.Paid == true && (row.Pay == 0 || amountChanged)) row.Pay = row.Days * row.DailyWage * LeaveTypes.PayRate(row.Type);
        await db.SaveChangesAsync();
        return new(ServiceResult.Ok(row.Id), quota);
    }

    /// <summary>
    /// แก้ครั้งที่ 19: the warning shown while the row is keyed, before ได้ค่าแรง is chosen — why saving it would be refused: the days
    /// or the hours of the times pass what is left of a limited type. Null when it fits, the type has no limit, or something is not
    /// keyed yet. Writes nothing.
    /// </summary>
    /// <param name="exceptId">The saved row being edited, whose own days do not count.</param>
    public async Task<LeaveQuotaCheck?> WarnOverAsync(int employeeId, DateOnly? from, double? days, string? type, int? exceptId,
        DateOnly? to = null, TimeOnly? fromTime = null, TimeOnly? toTime = null)
    {
        if (from is not { } start || days is not > 0 || string.IsNullOrWhiteSpace(type)) return null;
        var code = type.Trim();
        if (await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == employeeId) is not { } employee) return null;
        var end = to is { } t && t >= start ? t : start;
        return await OverAsync(employee, start, end, fromTime ?? DefaultFromTime, toTime ?? DefaultToTime, days.Value, code, exceptId, asPaid: true);
    }

    /// <summary>
    /// The ได้ค่าแรง a new row starts with: Y while Y would be taken; N for ลาคลอด whose paid days are used up while the days
    /// still fit, and (15/12/2569) N for any other limited type past its right — ลาเกินสิทธิ์ ไม่ได้ค่าแรง; otherwise blank (also while
    /// something is not keyed yet). Writes nothing.
    /// </summary>
    public async Task<bool?> DefaultPaidAsync(int employeeId, DateOnly? from, double? days, string? type, DateOnly? to = null)
    {
        if (from is not { } start || days is not > 0 || string.IsNullOrWhiteSpace(type)) return null;
        if (await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == employeeId) is not { } employee) return null;
        var (code, end) = (type.Trim(), to is { } t && t >= start ? t : start);
        if ((await CheckAsync(employee, start, end, days.Value, code, true, null)).CanSave) return true;
        if (code != LeaveTypes.Maternity && LeaveQuota.Limits.Any(l => l.Types.Contains(code))) return false;
        if (code != LeaveTypes.Maternity || !(await CheckAsync(employee, start, end, days.Value, code, false, null)).CanSave) return null;
        var birth = await BirthAsync(employeeId, start, end, null);
        return birth.PaidDays >= (await new LeaveEntitlementRegistry(db).OnAsync(birth.Start)).Maternity ? false : null;
    }

    /// <summary>
    /// The refusal of a limited type (ลาคลอด: its days in all, paid or not) whose จำนวนวัน would pass what is left, or whose time would: the days worked out from the
    /// dates and times (<see cref="LeaveDayCounter"/>, 1 ชม. = 0.125 วัน), so a smaller จำนวนวัน typed over them does not get
    /// more hours through. Null when it fits or the type has no limit.
    /// </summary>
    /// <param name="asPaid">15/12/2569: a row keyed ไม่ได้ค่าแรง (N) past the right is kept — ลาเกินสิทธิ์ ไม่ได้ค่าแรง; only ลาคลอด's days in all stay a hard limit.</param>
    private async Task<LeaveQuotaCheck?> OverAsync(Employee employee, DateOnly from, DateOnly to, TimeOnly fromTime, TimeOnly toTime,
        double days, string type, int? exceptId, bool asPaid)
    {
        if (!LeaveQuota.Limits.Any(l => l.Types.Contains(type))) return null;
        if (type != LeaveTypes.Maternity && !asPaid)
        {
            // past the right is fine as N, but ลาพักร้อน before the first year has no right at all, Y or N
            var right = await CheckAsync(employee, from, to, days, type, true, exceptId);
            return right.Message == LeaveQuota.NoVacationMessage ? right : null;
        }
        var paid = type != LeaveTypes.Maternity; // ลาคลอด past its paid days may still be taken unpaid
        var check = await CheckAsync(employee, from, to, days, type, paid, exceptId);
        if (!check.CanSave) return check;
        var timed = await new LeaveDirectory(db, clock, pay).CalculateDaysAsync(from, to, fromTime, toTime, type);
        if (timed is not { } hours || hours <= days) return null;
        var byTime = await CheckAsync(employee, from, to, hours, type, paid, exceptId);
        return byTime.CanSave ? null : byTime with { Message = $"{byTime.Message}\n{LeaveQuota.ByTimeNote(fromTime, toTime, hours, days)}" };
    }

    private async Task<LeaveQuotaCheck> CheckAsync(Employee employee, DateOnly from, DateOnly to, double days, string type, bool paid, int? exceptId)
    {
        var used = await UsedDaysAsync(employee.Id, from.Year, exceptId);
        var on = from;
        var paidMaternityDays = 0.0;
        if (type == LeaveTypes.Maternity)
        {
            // per birth, across years: the other rows of the birth this leave belongs to
            var birth = await BirthAsync(employee.Id, from, to, exceptId);
            (used[type], paidMaternityDays) = (birth.Days, birth.PaidDays);
            on = birth.Start;
        }
        var entitlement = await new LeaveEntitlementRegistry(db).OnAsync(on); // UAT 10: the สิทธิ์วันลา of the leave's date
        return LeaveQuota.Check(type, paid, days, used, employee.Sex, LeaveQuota.HasVacation(employee.StartDate, Today),
            LeaveQuota.PersonalLimit(employee.StartDate, from, entitlement), LeaveQuota.VacationEntitlement(employee.StartDate, from, entitlement),
            entitlement, paidMaternityDays);
    }

    /// <summary>The birth a ลาคลอด from <paramref name="from"/> to <paramref name="to"/> belongs to, counting the other saved rows of it.</summary>
    private async Task<MaternitySpell> BirthAsync(int employeeId, DateOnly from, DateOnly to, int? exceptId)
    {
        var rows = await LeaveDirectory.MaternityRows(db.Leaves, employeeId, exceptId);
        return LeaveQuota.MaternitySpells(rows.Append(new(from, to, 0))).Single(b => b.Start <= from && from <= b.End);
    }

    /// <summary>ลบทีละแถว. Deleting a row that is already gone succeeds.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, byte[] loadedRowVersion)
    {
        if (await LoadAsync(id, loadedRowVersion) is not { } row) return ServiceResult.Ok();
        db.Leaves.Remove(row);
        await db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    /// <summary>
    /// ลบข้อมูลการลางาน (SCR-31, BR-022): the employee's rows whose FROM_D is from <paramref name="from"/> to
    /// <paramref name="to"/> (both included), wherever TO_D is. <see cref="ServiceResult.Id"/> = rows deleted.
    /// UAT 10: a row moved by ย้ายข้อมูลการลางาน is not deleted, as the legacy deleted from LEAVE only (not LEAVE_ADD).
    /// </summary>
    public async Task<ServiceResult> DeleteRangeAsync(int employeeId, DateOnly from, DateOnly to)
    {
        if (from > to) return ServiceResult.Fail(DateRangeRule.Message);
        var rows = await ToDelete(db.Leaves.Include(l => l.Employee), employeeId, from, to).ToListAsync();
        db.Leaves.RemoveRange(rows);
        await db.SaveChangesAsync();
        return ServiceResult.Ok(rows.Count);
    }

    internal static IQueryable<Leave> ToDelete(IQueryable<Leave> leaves, int employeeId, DateOnly from, DateOnly to)
        => leaves.Where(l => l.EmployeeId == employeeId && l.FromDate >= from && l.FromDate <= to && !l.Moved);

    /// <summary>
    /// ย้ายข้อมูลการลางาน / ย้ายข้อมูลกลับ (SCR-60, BR-040, UAT 10): every employee's rows whose FROM_D is from <paramref name="from"/>
    /// to <paramref name="to"/> are moved out of the edit screen (<paramref name="moved"/> true) or back. Only the flag changes: the
    /// quota, the pay and the reports count them as before. Each row is kept in the history. <see cref="ServiceResult.Id"/> = rows changed.
    /// </summary>
    public async Task<ServiceResult> MoveAsync(DateOnly from, DateOnly to, bool moved)
    {
        if (from > to) return ServiceResult.Fail(DateRangeRule.Message);
        var rows = await db.Leaves.Include(l => l.Employee)
            .Where(l => l.FromDate >= from && l.FromDate <= to && l.Moved != moved)
            .ToListAsync();
        foreach (var row in rows) row.Moved = moved;
        await db.SaveChangesAsync();
        return ServiceResult.Ok(rows.Count);
    }

    private async Task<ServiceResult?> ValidateAsync(LeaveInput input)
    {
        if (input.EmployeeId is not { } employeeId) return ServiceResult.Fail("กรุณาเลือกพนักงาน");
        if (input.FromDate is not { } from || input.ToDate is not { } to) return ServiceResult.Fail("กรุณากรอกวันที่ลา");
        if (from > to) return ServiceResult.Fail(DateRangeRule.Message);
        if (input.Days is not { } days) return ServiceResult.Fail("กรุณากรอกจำนวนวัน");
        if (days <= 0) return ServiceResult.Fail("จำนวนวันต้องมากกว่า 0");
        if (string.IsNullOrWhiteSpace(input.Type)) return ServiceResult.Fail("กรุณาเลือกประเภทการลา");
        if (!LeaveTypes.Names.ContainsKey(input.Type.Trim())) return ServiceResult.Fail("ไม่พบประเภทการลานี้");
        // #346: ลากิจฉุกเฉิน / ลาอื่นๆ are no longer keyed; a saved row of those types can still be edited as it is (its type unchanged).
        if (LeaveTypes.Retired.Contains(input.Type.Trim()) && !await KeepsRetiredTypeAsync(input))
            return ServiceResult.Fail($"ประเภท {LeaveTypes.Names[input.Type.Trim()]} เลิกใช้แล้ว ใช้ {LeaveTypes.Names[input.Type.Trim() == "9" ? "17" : "18"]} แทน");
        if (input.Remark?.Trim().Length > RemarkLength) return ServiceResult.Fail($"เหตุผลยาวได้ไม่เกิน {RemarkLength} ตัวอักษร");
        if (!await db.Employees.AnyAsync(e => e.Id == employeeId)) return ServiceResult.Fail("ไม่พบพนักงานที่เลือก");
        return null;
    }

    private async Task<bool> KeepsRetiredTypeAsync(LeaveInput input)
        => input.Id is { } id && await db.Leaves.AnyAsync(l => l.Id == id && l.Type == input.Type!.Trim());

    /// <summary>ใช้ไปแล้ว of BR-020 by SR: every leave of the employee in the calendar year, ได้ค่าแรง or not, without the row being saved.</summary>
    private async Task<Dictionary<string, double>> UsedDaysAsync(int employeeId, int year, int? exceptId)
        => await LeaveDirectory.OfYear(db.Leaves, employeeId, year)
            .Where(l => l.Id != exceptId)
            .GroupBy(l => l.Type)
            .Select(g => new { g.Key, Days = g.Sum(l => l.Days) })
            .ToDictionaryAsync(g => g.Key, g => g.Days);

    /// <summary>With the employee, whose code is part of the row's รหัสรายการ in the history.</summary>
    private async Task<Leave?> LoadAsync(int id, byte[]? loadedRowVersion)
    {
        var row = await db.Leaves.Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == id);
        row?.ExpectRowVersion(loadedRowVersion
            ?? throw new ArgumentException("Editing needs the rowversion the screen loaded.", nameof(loadedRowVersion)));
        return row;
    }

    private DateOnly Today => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
