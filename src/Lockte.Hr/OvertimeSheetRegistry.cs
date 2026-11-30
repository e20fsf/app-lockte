using Lockte.Hr.Data;
using Lockte.Org;
using Lockte.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Lockte.Hr;

/// <summary>
/// ใบขออนุมัติทำ OT (SCR-14, BR-012). The legacy staging table T-OT is not kept (#41: one-row/staging tables become
/// service parameters): the screen holds the sheet and <see cref="PrintAsync"/> takes it whole. Not kept either: BR-012
/// #1–2, which cleared every working employee's GRED_2 (เกรดประเมินครั้งที่ 2) to flag who is ไม่มาทำงาน — the flag is
/// read by nothing in the form; <see cref="GetChoicesAsync"/> marks those employees instead.
/// </summary>
public sealed class OvertimeSheetRegistry(HrDbContext db, OrgDirectory org)
{
    /// <summary>T-OT.MEMO size.</summary>
    public const int MemoLength = 255;

    /// <summary>
    /// แก้ครั้งที่ 13: the เวลาเข้า the box offers, as the user listed them (they replace the shifts' OT times and the extras of #356);
    /// the one place these are listed. The box still takes any other time typed.
    /// </summary>
    public static IReadOnlyList<TimeOnly> StartTimes { get; } = Times(
        "06:00", "07:00", "08:00", "09:00", "10:00", "11:00", "15:00", "15:20", "16:00", "16:20", "17:00", "17:20");

    /// <summary>แก้ครั้งที่ 13: the เวลาออก the box offers, as the user listed them; see <see cref="StartTimes"/>.</summary>
    public static IReadOnlyList<TimeOnly> EndTimes { get; } = Times(
        "15:00", "15:20", "16:00", "17:00", "17:20", "18:00", "18:20", "19:00", "19:20", "20:00", "20:20", "21:00", "21:20", "22:00", "22:20", "23:20");

    private static IReadOnlyList<TimeOnly> Times(params string[] times)
        => [.. times.Select(t => TimeOnly.ParseExact(t, "HH:mm", System.Globalization.CultureInfo.InvariantCulture)).Order()];

    /// <summary>
    /// #411: the แผนก the master data calls "ทั่วไป" (everyone, no one แผนก) is offered and printed as "แผนกรวม" on this sheet; the name of the
    /// แผนก itself is not changed.
    /// </summary>
    public static string DepartmentLabel(string name) => name == "ทั่วไป" ? "แผนกรวม" : name;

    public async Task<OvertimeSheetChoices> GetChoicesAsync(DateOnly date)
    {
        var dayBefore = date.AddDays(-1);
        var absent = (await db.Absences.AsNoTracking()
                .Where(a => (a.Date == date && a.WorkIn < AbsenceDirectory.NightShiftAfter)
                            || (a.Date == dayBefore && a.WorkIn > AbsenceDirectory.NightShiftAfter))
                .Select(a => a.EmployeeId)
                .ToListAsync())
            .ToHashSet();
        var departments = (await org.GetDepartmentsAsync()).ToDictionary(d => d.Id, d => d.Name);
        var employees = (await db.Employees.AsNoTracking().Where(e => e.ResignDate == null)
                .Select(e => new { e.Id, e.Code, e.Name, e.DepartmentId, e.Duty })
                .ToListAsync())
            .OrderBy(e => e.Code, StringComparer.Ordinal)
            .Select(e => new OvertimeSheetEmployee(e.Id, e.Code, e.Name,
                e.DepartmentId is { } d ? departments.GetValueOrDefault(d) : null, e.Duty, absent.Contains(e.Id)))
            .ToList();
        return new OvertimeSheetChoices(employees, StartTimes, EndTimes);
    }

    /// <summary>
    /// มาโคร ขออนุมัติทำ OT (BR-012 #4): drop the lines without an employee, add one เวลาทำงาน row per line (DATE, ID,
    /// W_IN, W_OUT, TYPE, REST_T) and return what RPT-16 prints. Rows are hand entry, so the history keeps each one.
    /// แก้ครั้งที่ 12: each row keeps the sheet's แผนก and the line's หมายเหตุ (<see cref="OvertimeSheetEntry"/>), and the sheet returned is the
    /// day's OT as <see cref="GetDayLinesAsync(OvertimeDayFilter)"/> lists it for <see cref="OvertimeSheetInput.List"/> (null = the date
    /// and the sheet's แผนก, null = ทุกแผนก) — every ช่วงเวลา on one sheet, as the legacy's T-OT kept the earlier ones after หลายกะ. Only the lines given are saved:
    /// the screen sends only the new ones, so a line on the sheet before is not saved twice (the legacy copied it again). The same employee twice
    /// in the lines given still adds two rows (⚠ kept, BR-013). Without new lines nothing is saved and the sheet prints again (D-6: "ไม่มีข้อมูล"
    /// when there is none). The sheet's เวลาเริ่ม/เลิก are only for lines without their own.
    /// ⚠ OT is recorded when the sheet is printed, before the manager signs it (Q-25).
    /// </summary>
    public async Task<OvertimeSheetOutcome> PrintAsync(OvertimeSheetInput input)
    {
        var type = string.IsNullOrWhiteSpace(input.Type) ? null : input.Type.Trim().ToUpperInvariant();
        if (input.Date is not { } date) return Refused("กรุณากรอกวันที่");
        if (type is null) return Refused("กรุณาเลือกประเภท");
        if (!WorkTypes.Codes.Contains(type)) return Refused($"ประเภทต้องเป็น {string.Join(", ", WorkTypes.Codes)}");
        var keyed = input.Lines.Where(l => l.EmployeeId is not null).ToList();
        if (keyed.Any(l => (l.WorkIn ?? input.WorkIn) is null || (l.WorkOut ?? input.WorkOut) is null)) return Refused("กรุณากรอกเวลาเริ่มและเวลาเลิก");
        if (input.RestMinutes < 0) return Refused("นาทีพักต้องไม่ติดลบ");
        if (input.Lines.Any(l => l.RestMinutes < 0)) return Refused("นาทีพักต้องไม่ติดลบ");

        var departmentName = AllDepartmentsLabel;
        if (input.DepartmentId is { } departmentId)
        {
            if (await org.GetDepartmentAsync(departmentId) is not { } department) return Refused("ไม่พบแผนกที่เลือก");
            departmentName = DepartmentLabel(department.Name);
        }

        // #411: a line has its own times, rest and type, or the sheet's
        var lines = new List<(int EmployeeId, string? Memo, TimeOnly WorkIn, TimeOnly WorkOut, int RestMinutes, string Type)>();
        foreach (var l in keyed)
        {
            var lineType = string.IsNullOrWhiteSpace(l.Type) ? type : l.Type.Trim().ToUpperInvariant();
            if (!WorkTypes.Codes.Contains(lineType)) return Refused($"ประเภทต้องเป็น {string.Join(", ", WorkTypes.Codes)}");
            lines.Add((l.EmployeeId!.Value, string.IsNullOrWhiteSpace(l.Memo) ? null : l.Memo.Trim(), (l.WorkIn ?? input.WorkIn)!.Value,
                (l.WorkOut ?? input.WorkOut)!.Value, l.RestMinutes ?? input.RestMinutes, lineType));
        }
        if (lines.Any(l => l.Memo?.Length > MemoLength)) return Refused($"หมายเหตุยาวได้ไม่เกิน {MemoLength} ตัวอักษร");
        var ids = lines.Select(l => l.EmployeeId).Distinct().ToList();
        var employees = await db.Employees.Where(e => ids.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        if (employees.Count != ids.Count) return Refused("ไม่พบพนักงานที่เลือก");

        var rows = new List<WorkTime>();
        foreach (var line in lines)
        {
            var row = new WorkTime
            {
                Date = date, Employee = employees[line.EmployeeId], Type = line.Type,
                WorkIn = line.WorkIn, WorkOut = line.WorkOut, RestMinutes = line.RestMinutes,
            };
            db.WorkTimes.Add(row);
            rows.Add(row);
            db.OvertimeSheetEntries.Add(new OvertimeSheetEntry { WorkTime = row, DepartmentId = input.DepartmentId, Memo = line.Memo });
        }
        await db.SaveChangesAsync();

        // แก้ครั้งที่ 14: the lines just saved are on the sheet whatever the list's filters (people added at 15:20 and at 17:20 print together)
        var saved = rows.Select(r => r.Id).ToHashSet();
        var sheet = new OvertimeSheet(date, departmentName, type,
            await GetDayLinesAsync(input.List ?? new OvertimeDayFilter(date, input.DepartmentId), saved));
        return new OvertimeSheetOutcome(ServiceResult.Ok(lines.Count), sheet);
    }

    /// <summary>แก้ครั้งที่ 12: the แผนก printed on a sheet of ทุกแผนก.</summary>
    public const string AllDepartmentsLabel = "แผนกรวม";

    /// <summary>The OT types (O1, O2, O3): the เวลาทำงาน rows of a day the sheet lists, besides any row a sheet saved.</summary>
    public static IReadOnlyList<string> OvertimeTypes { get; } = [WorkTypes.Overtime, WorkTypes.SundayOvertime, WorkTypes.HolidayOvertime];

    /// <summary>
    /// แก้ครั้งที่ 12: who works OT on <paramref name="date"/> — every OT เวลาทำงาน row of the day (keyed here, in เวลาทำงาน, or moved from Access)
    /// and every row a sheet saved, whatever its type — in <paramref name="departmentId"/> (null = ทุกแผนก) starting at <paramref name="workIn"/>
    /// (null = เวลาทั้งหมด), by code then as saved. A row's แผนก is its sheet's, else the employee's; its หมายเหตุ is the sheet's, else the
    /// employee's หน้าที่ (what the legacy form filled in when the รหัส was picked; เวลาทำงาน itself has no หมายเหตุ).
    /// </summary>
    public Task<IReadOnlyList<OvertimeSheetLine>> GetDayLinesAsync(DateOnly date, int? departmentId = null, TimeOnly? workIn = null)
        => GetDayLinesAsync(new OvertimeDayFilter(date, departmentId, workIn));

    /// <summary>
    /// แก้ครั้งที่ 12 (ค้นหา): <see cref="GetDayLinesAsync(DateOnly, int?, TimeOnly?)"/> with every filter of <paramref name="filter"/>; the
    /// รหัส matches from its start and the หมายเหตุ anywhere, both ignoring case.
    /// </summary>
    public Task<IReadOnlyList<OvertimeSheetLine>> GetDayLinesAsync(OvertimeDayFilter filter) => GetDayLinesAsync(filter, null);

    /// <summary>The day's lines of <paramref name="filter"/>, and the เวลาทำงาน rows <paramref name="alsoIds"/> whatever the filter.</summary>
    private async Task<IReadOnlyList<OvertimeSheetLine>> GetDayLinesAsync(OvertimeDayFilter filter, IReadOnlySet<int>? alsoIds)
    {
        var (date, departmentId, workIn) = (filter.Date, filter.DepartmentId, filter.WorkIn);
        var code = string.IsNullOrWhiteSpace(filter.EmployeeCode) ? null : filter.EmployeeCode.Trim();
        var memo = string.IsNullOrWhiteSpace(filter.Memo) ? null : filter.Memo.Trim();
        var type = string.IsNullOrWhiteSpace(filter.Type) ? null : filter.Type.Trim().ToUpperInvariant();
        var types = OvertimeTypes.ToList();
        var rows = await (
                from w in db.WorkTimes.AsNoTracking()
                join s in db.OvertimeSheetEntries.AsNoTracking() on w.Id equals s.WorkTimeId into sheets
                from s in sheets.DefaultIfEmpty()
                where w.Date == date && (s != null || types.Contains(w.Type!))
                select new
                {
                    w.Id, w.Employee.Code, w.Employee.Name, w.WorkIn, w.WorkOut, w.Type, w.RestMinutes,
                    DepartmentId = s != null && s.DepartmentId != null ? s.DepartmentId : w.Employee.DepartmentId,
                    Memo = s != null && s.Memo != null ? s.Memo : w.Employee.Duty,
                })
            .ToListAsync();
        var departments = (await org.GetDepartmentsAsync()).ToDictionary(d => d.Id, d => DepartmentLabel(d.Name));
        return rows
            .Where(r => alsoIds?.Contains(r.Id) == true
                        || (departmentId is null || r.DepartmentId == departmentId) && (workIn is null || r.WorkIn == workIn)
                        && (filter.WorkOut is null || r.WorkOut == filter.WorkOut) && (filter.RestMinutes is null || r.RestMinutes == filter.RestMinutes)
                        && (type is null || r.Type == type) && (code is null || r.Code.StartsWith(code, StringComparison.OrdinalIgnoreCase))
                        && (memo is null || (r.Memo ?? "").Contains(memo, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(r => r.Code, StringComparer.Ordinal).ThenBy(r => r.Id)
            .Select(r => new OvertimeSheetLine(r.Code, r.Name, r.WorkIn ?? default, r.WorkOut ?? default, r.Memo, r.Type,
                r.DepartmentId is { } d ? departments.GetValueOrDefault(d) : null, r.RestMinutes))
            .ToList();
    }

    private static OvertimeSheetOutcome Refused(string error) => new(ServiceResult.Fail(error), null);
}
