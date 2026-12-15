using Lockte.Hr.Data;
using Lockte.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Hr;

/// <summary>The read side of การลา (SCR-30). Writes go through <see cref="LeaveRegistry"/>.</summary>
public sealed class LeaveDirectory(HrDbContext db, TimeProvider clock, IPayAccess pay)
{
    /// <summary>
    /// The จำนวนวัน of the leave screen (<see cref="LeaveDayCounter"/>) from the dates, the times and the calendar's
    /// วันหยุดประจำสัปดาห์ and นักขัตฤกษ์ between them; null while the dates are missing or in the wrong order.
    /// ลาคลอด counts those holidays as leave days too.
    /// </summary>
    public async Task<double?> CalculateDaysAsync(DateOnly? from, DateOnly? to, TimeOnly? fromTime, TimeOnly? toTime, string? type = null)
    {
        if (from is not { } start || to is not { } end || start > end) return null;
        if (type?.Trim() == LeaveTypes.Maternity) return LeaveDayCounter.Count(start, end, fromTime, toTime, new HashSet<DateOnly>());
        var weekly = await db.WeeklyHolidays.AsNoTracking().Where(h => h.Date >= start && h.Date <= end).Select(h => h.Date).ToListAsync();
        var holidays = await db.PublicHolidays.AsNoTracking().Where(h => h.Date >= start && h.Date <= end).Select(h => h.Date).ToListAsync();
        return LeaveDayCounter.Count(start, end, fromTime, toTime, weekly.Concat(holidays).ToHashSet());
    }

    /// <summary>
    /// 15/12/2569: why a range counts 0 days — its dates are all วันหยุด (<see cref="LeaveDayCounter.HolidayNote"/>); null otherwise and
    /// for ลาคลอด, which counts holidays.
    /// </summary>
    public async Task<string?> HolidayNoteAsync(DateOnly? from, DateOnly? to, string? type = null)
    {
        if (from is not { } start || to is not { } end || start > end || type?.Trim() == LeaveTypes.Maternity) return null;
        var weekly = await db.WeeklyHolidays.AsNoTracking().Where(h => h.Date >= start && h.Date <= end).Select(h => h.Date).ToListAsync();
        var holidays = await db.PublicHolidays.AsNoTracking().Where(h => h.Date >= start && h.Date <= end).Select(h => new { h.Date, h.Name }).ToListAsync();
        return LeaveDayCounter.HolidayNote(start, end, weekly.ToHashSet(), holidays.GroupBy(h => h.Date).ToDictionary(g => g.Key, g => g.First().Name));
    }

    /// <summary>
    /// One employee's rows whose FROM_D is in <paramref name="year"/>, by FROM_D then entry — subform LEAVE1 of SCR-30
    /// (OrderBy FROM_D, id), which showed the legacy LEAVE table of the current year (one table for every year, #41).
    /// </summary>
    /// <remarks>UAT 10: a row moved by ย้ายข้อมูลการลางาน is not shown (the legacy's LEAVE_ADD), see <see cref="CountMovedOfEmployeeAsync"/>.</remarks>
    public async Task<IReadOnlyList<LeaveDto>> ListOfEmployeeAsync(int employeeId, int year)
        => await ToDtos(OfYear(db.Leaves.AsNoTracking(), employeeId, year).Where(l => !l.Moved));

    /// <summary>The rows of the year that ย้ายข้อมูลการลางาน moved out of <see cref="ListOfEmployeeAsync"/>.</summary>
    public Task<int> CountMovedOfEmployeeAsync(int employeeId, int year)
        => OfYear(db.Leaves.AsNoTracking(), employeeId, year).CountAsync(l => l.Moved);

    /// <summary>
    /// ลบข้อมูลการลางาน (SCR-31, UAT 10): the rows <see cref="LeaveRegistry.DeleteRangeAsync"/> would delete — the employee's rows not
    /// moved whose FROM_D is from <paramref name="from"/> to <paramref name="to"/>, by FROM_D.
    /// </summary>
    public async Task<IReadOnlyList<LeaveDto>> ListToDeleteAsync(int employeeId, DateOnly from, DateOnly to)
        => await ToDtos(LeaveRegistry.ToDelete(db.Leaves.AsNoTracking(), employeeId, from, to));

    /// <summary>ย้ายข้อมูลการลางาน (SCR-60, UAT 10): how many rows of every employee whose FROM_D is in the range are not moved yet / moved.</summary>
    public async Task<MoveCount> CountForMoveAsync(DateOnly from, DateOnly to)
    {
        var counts = await db.Leaves.AsNoTracking().Where(l => l.FromDate >= from && l.FromDate <= to)
            .GroupBy(l => l.Moved).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        return new(counts.FirstOrDefault(c => !c.Key)?.Count ?? 0, counts.FirstOrDefault(c => c.Key)?.Count ?? 0);
    }

    private Task<List<LeaveDto>> ToDtos(IQueryable<Leave> leaves)
    {
        var canViewPay = pay.CanViewPay; // #277: ค่าแรง/วัน and จำนวนเงิน are ข้อมูลค่าจ้าง
        return leaves
            .OrderBy(l => l.FromDate).ThenBy(l => l.Id)
            .Select(l => new LeaveDto(l.Id, l.EmployeeId, l.Employee.Code, l.RecordedOn, l.FromDate, l.ToDate, l.FromTime, l.ToTime,
                l.Days, l.Type, l.Paid, l.Remark, canViewPay ? l.DailyWage : 0, canViewPay ? l.Pay : 0, l.RowVersion))
            .ToListAsync();
    }

    /// <summary>
    /// สรุปการลา (คิวรี สรุปการลา6 / subform สรุปการลา subform1): the ได้ค่าแรง days by SR of the calendar year, their
    /// total and Σ PAY, and each BR-020 limit with what is used (every leave, ได้ค่าแรง or not) and why there is no right at all (อายุงาน to today, SEX).
    /// </summary>
    public async Task<LeaveSummary> GetSummaryAsync(int employeeId, int year)
    {
        var byType = await PaidOfYear(db.Leaves.AsNoTracking(), employeeId, year)
            .GroupBy(l => l.Type)
            .Select(g => new { g.Key, Days = g.Sum(l => l.Days), Pay = g.Sum(l => l.Pay) })
            .ToListAsync();
        var employee = await db.Employees.AsNoTracking().Where(e => e.Id == employeeId)
            .Select(e => new { e.Sex, e.StartDate }).FirstAsync();
        var days = byType.ToDictionary(t => t.Key, t => t.Days);
        // every leave uses its limit, ได้ค่าแรง or not
        var used = await OfYear(db.Leaves.AsNoTracking(), employeeId, year)
            .GroupBy(l => l.Type)
            .Select(g => new { g.Key, Days = g.Sum(l => l.Days) })
            .ToDictionaryAsync(g => g.Key, g => g.Days);
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var hasVacation = LeaveQuota.HasVacation(employee.StartDate, today);
        // ลาคลอด is per birth: the latest one that reaches into the year shown, or that a leave of that year could still continue —
        // one keyed today in this year, one on 1 ม.ค. in another year
        var continuesFrom = year == today.Year ? today : new DateOnly(year, 1, 1);
        // rows of later years are not counted back into the year shown
        var births = LeaveQuota.MaternitySpells((await MaternityRows(db.Leaves.AsNoTracking(), employeeId)).Where(r => r.Start.Year <= year));
        var birth = births.LastOrDefault(b => b.End.Year >= year || continuesFrom.DayNumber - b.End.DayNumber <= LeaveQuota.SameBirthGapDays);
        used[LeaveTypes.Maternity] = birth?.Days ?? 0;
        // UAT 10: the สิทธิ์วันลา of the year shown — of today in this year, of its last day in a year gone, its first day in one to come
        var entitlement = await new LeaveEntitlementRegistry(db).OnAsync(year == today.Year ? today
            : year < today.Year ? new DateOnly(year, 12, 31) : new DateOnly(year, 1, 1));
        var quotas = LeaveQuota.Limits.Select(l => new LeaveQuotaLine(l.Name, l.Used(used), l.Types[0] switch
        {
            "1" => LeaveQuota.PersonalLimit(employee.StartDate, today, entitlement), // 3 until a year is worked (#347)
            "6" => LeaveQuota.VacationEntitlement(employee.StartDate, today, entitlement),
            var first => entitlement.LimitOf(first),
        }, l.Types[0] switch
        {
            "6" when !hasVacation => "ยังไม่มีพักร้อน",
            "4" when employee.Sex != "F" => "เพศชายลาคลอดไม่ได้",
            _ => null,
        })).ToList();
        // ลาคลอด has two figures: every day of the birth against the days allowed, and the ได้ค่าแรง part of them
        var at = quotas.FindIndex(l => l.Name == "ลาคลอด");
        var maternity = quotas[at];
        quotas[at] = maternity with { Name = "ลาคลอด (ลาได้ทั้งหมด)", Limit = entitlement.MaternityTotal };
        if (maternity.Note is null)
            quotas.Insert(at + 1, new("ในจำนวนนี้ได้ค่าแรง", birth?.PaidDays ?? 0, entitlement.Maternity, null, PartOfAbove: true));
        return new LeaveSummary(year, days, byType.Sum(t => t.Days), pay.CanViewPay ? byType.Sum(t => t.Pay) : 0, quotas);
    }

    internal static async Task<List<MaternitySpell>> MaternityRows(IQueryable<Leave> leaves, int employeeId, int? exceptId = null)
        => (await leaves.Where(l => l.EmployeeId == employeeId && l.Type == LeaveTypes.Maternity && (exceptId == null || l.Id != exceptId))
                .Select(l => new { l.FromDate, l.ToDate, l.Days, l.Paid }).ToListAsync())
            .Select(l => new MaternitySpell(l.FromDate, l.ToDate, l.Days, l.Paid == true ? l.Days : 0)).ToList();

    internal static IQueryable<Leave> OfYear(IQueryable<Leave> leaves, int employeeId, int year)
        => leaves.Where(l => l.EmployeeId == employeeId && l.FromDate >= new DateOnly(year, 1, 1) && l.FromDate <= new DateOnly(year, 12, 31));

    /// <summary>The ได้ค่าแรง (SAL = Y) rows of a year, for the paid days and pay of สรุปการลา.</summary>
    internal static IQueryable<Leave> PaidOfYear(IQueryable<Leave> leaves, int employeeId, int year)
        => OfYear(leaves, employeeId, year).Where(l => l.Paid == true);
}
