using Lockte.Hr;
using Lockte.SharedKernel;
using Lockte.SharedKernel.Persistence;
using Lockte.Web.Audit;

namespace Lockte.Web.Tests;

/// <summary>
/// การลา + โควตา (#50, SCR-30/31, BR-020..022) through the public services of module พนักงานและค่าแรง, in the order HR
/// works: the quota is checked when ได้ค่าแรง is chosen, which is also when the legacy saved the row (Macro1).
/// Every test has its own employees, so their quotas never meet.
/// </summary>
[Collection(LocalDbCollection.Name)]
public sealed class LeaveTests(LocalDbFixture db)
{
    private const string Saved = "คลิกปุ่ม OK เพื่อทำการบันทึก";
    private const int Year = 2026;
    private static int lastCode;

    /// <summary>"L" keeps clear of the other test classes' codes (T-EMPLO.ID is Text(4)).</summary>
    private static string NewCode() => $"L{Interlocked.Increment(ref lastCode):D3}";

    private static DateOnly Today => DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);

    private static DateOnly Day(int month, int day, int year = Year) => new(year, month, day);

    private async Task<T> AsHrAsync<T>(Func<TestScope, Task<T>> action)
    {
        await using var scope = db.Scope("hr1");
        return await action(scope);
    }

    private async Task<EmployeeDto> NewEmployeeAsync(string sex = "F", DateOnly? start = null, double dailyWage = 400)
    {
        var result = await AsHrAsync(s => s.Get<EmployeeRegistry>().SaveAsync(new EmployeeInput
        {
            Code = NewCode(), Name = "นาง ทดสอบ " + Guid.NewGuid().ToString("N")[..4], Sex = sex,
            StartDate = start ?? Today.AddYears(-3), DailyWage = dailyWage,
        }));
        Assert.True(result.Succeeded, string.Join(", ", result.Errors));
        return (await AsHrAsync(s => s.Get<EmployeeDirectory>().GetAsync(result.Id!.Value)))!;
    }

    private static LeaveInput Leave(EmployeeDto employee, DateOnly from, double days, string type, bool? paid, DateOnly? to = null)
        => new(null, employee.Id, null, from, to ?? from, null, null, days, type, paid, null, null, null);

    private Task<LeaveSaveResult> SaveAsync(LeaveInput input) => AsHrAsync(s => s.Get<LeaveRegistry>().SaveAsync(input));

    private async Task<int> AddAsync(LeaveInput input)
    {
        var result = await SaveAsync(input);
        Assert.True(result.Save.Succeeded, string.Join(", ", result.Save.Errors));
        return result.Save.Id!.Value;
    }

    private Task<IReadOnlyList<LeaveDto>> ListAsync(EmployeeDto employee, int year = Year)
        => AsHrAsync(s => s.Get<LeaveDirectory>().ListOfEmployeeAsync(employee.Id, year));

    private Task<LeaveSummary> SummaryAsync(EmployeeDto employee, int year = Year)
        => AsHrAsync(s => s.Get<LeaveDirectory>().GetSummaryAsync(employee.Id, year));

    [Fact] // AC-08 #1 (BR-020): ใช้ไปแล้ว SR1 + SR9 = 5, ลาใหม่ SR1 1 วันได้ค่าแรง → บันทึก (=6 พอดี)
    public async Task Case_1_personal_leave_up_to_six_days_is_saved_with_the_legacy_message()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(2, 2), 3, "1", true, Day(2, 4)));
        await AddAsync(Leave(employee, Day(3, 9), 2, "1", true, Day(3, 10)));

        var result = await SaveAsync(Leave(employee, Day(5, 4), 1, "1", true));

        Assert.True(result.Save.Succeeded, string.Join(", ", result.Save.Errors));
        Assert.Equal(new LeaveQuotaCheck(true, Saved), result.Quota);
        Assert.Equal("บันทึก", result.Quota!.Title);
        Assert.Equal(3, (await ListAsync(employee)).Count);
        Assert.Equal(6, (await SummaryAsync(employee)).Quotas.Single(q => q.Name == "ลากิจ").Used);
    }

    [Fact] // AC-08 #2: SR=9, ใช้ไปแล้ว 5.5, ลาใหม่ 1 → ไม่บันทึก
    public async Task Case_2_emergency_leave_over_six_days_is_not_saved()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(1, 12), 5.5, "1", true, Day(1, 17)));

        var result = await SaveAsync(Leave(employee, Day(6, 1), 1, "1", true));

        Assert.False(result.Save.Succeeded);
        Assert.Equal(new LeaveQuotaCheck(false, LeaveQuotaTests.Over("ลากิจ", 6, 5.5, 1)), result.Quota);
        Assert.Equal("ไม่บันทึก", result.Quota!.Title);
        Assert.Equal([result.Quota.Message!], result.Save.Errors);
        Assert.Single(await ListAsync(employee));
    }

    [Fact] // AC-08 #3: SR=6, อายุงาน 200 วัน → ไม่บันทึก "ยังไม่มีพักร้อน"
    public async Task Case_3_vacation_before_a_year_of_work_is_not_saved()
    {
        var employee = await NewEmployeeAsync(start: Today.AddDays(-200));

        var result = await SaveAsync(Leave(employee, Today, 1, "6", true));

        Assert.Equal(new LeaveQuotaCheck(false, "ไม่สามารถบันทึกได้ เนื่องจากยังไม่มีพักร้อน"), result.Quota);
        Assert.Empty(await ListAsync(employee, Today.Year));
    }

    [Fact] // AC-08 #4: SR=4, SEX=M → ไม่บันทึก "เพศชายลาคลอดไม่ได้"
    public async Task Case_4_maternity_leave_of_a_man_is_not_saved()
    {
        var employee = await NewEmployeeAsync(sex: "M");

        var result = await SaveAsync(Leave(employee, Day(7, 1), 1, "4", true));

        Assert.Equal(new LeaveQuotaCheck(false, "ไม่สามารถบันทึกได้ เนื่องจากเพศชายลาคลอดไม่ได้"), result.Quota);
        Assert.Empty(await ListAsync(employee));
    }

    [Fact] // AC-08 #5: SR=8, SAL=N → บันทึก (ไม่ตรวจ)
    public async Task Case_5_unpaid_absence_is_saved_unchecked()
    {
        var employee = await NewEmployeeAsync();

        var result = await SaveAsync(Leave(employee, Day(8, 3), 1, "8", false));

        Assert.True(result.Save.Succeeded, string.Join(", ", result.Save.Errors));
        Assert.Equal(new LeaveQuotaCheck(true, Saved), result.Quota);
        var row = Assert.Single(await ListAsync(employee));
        Assert.Equal(("8", (bool?)false, 1.0, 0.0), (row.Type, row.Paid, row.Days, row.Pay));
    }

    [Fact] // Q-27 (#23): โควตานับรอบปีปฏิทิน 1 ม.ค.–31 ธ.ค. ตามวันเริ่มลา แทนการรีเซ็ตเมื่อย้ายเข้า LEAVE_ADD
    public async Task The_quota_counts_the_calendar_year_of_the_leave()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(12, 31, Year - 1), 6, "1", true, Day(1, 5)));   // starts last year
        await AddAsync(Leave(employee, Day(1, 1, Year + 1), 6, "1", true));                 // next year

        Assert.Equal(new LeaveQuotaCheck(true, Saved), (await SaveAsync(Leave(employee, Day(1, 1), 6, "1", true))).Quota);
        Assert.Equal(new LeaveQuotaCheck(false, LeaveQuotaTests.Over("ลากิจ", 6, 6, 0.125)),
            (await SaveAsync(Leave(employee, Day(12, 31), 0.125, "1", true))).Quota);
        Assert.Equal([Day(1, 1)], (await ListAsync(employee)).Select(r => r.FromDate));
    }

    [Fact] // ลาคลอด: ได้ค่าแรง 60 วัน แล้วต่อแบบไม่ได้ค่าแรงจนครบ 120 วัน, also when a saved row is edited
    public async Task Maternity_leave_goes_on_without_pay_after_the_paid_days_up_to_the_total()
    {
        var employee = await NewEmployeeAsync();
        var id = await AddAsync(Leave(employee, Day(1, 5), 59, "4", true, Day(3, 4)));
        var row = Assert.Single(await ListAsync(employee));
        var edit = Leave(employee, Day(1, 5), 61, "4", true, Day(3, 6)) with { Id = id, RowVersion = row.RowVersion };

        var straddling = await SaveAsync(edit);

        Assert.Equal(new LeaveQuotaCheck(false, "ลาคลอดได้ค่าแรงเหลือ 60 วัน (ครั้งนี้ 61 วัน)\nให้แยกคีย์: 60 วันเป็น Y และ 1 วันเป็น N"), straddling.Quota);
        Assert.True((await SaveAsync(edit with { Days = 60, ToDate = Day(3, 5) })).Save.Succeeded); // exactly 60 paid
        var paidAgain = await SaveAsync(Leave(employee, Day(3, 6), 1, "4", true));
        Assert.Equal(new LeaveQuotaCheck(false, "ลาคลอดได้ค่าแรงครบ 60 วันแล้ว\nบันทึกได้เฉพาะแบบไม่ได้ค่าแรง (N) อีก 60 วัน"), paidAgain.Quota);
        Assert.Null(await AsHrAsync(s => s.Get<LeaveRegistry>().WarnOverAsync(employee.Id, Day(3, 6), 60, "4", null, Day(5, 4))));
        Assert.True((await SaveAsync(Leave(employee, Day(3, 6), 60, "4", false, Day(5, 4)))).Save.Succeeded); // 120 in all
        Assert.False((await SaveAsync(Leave(employee, Day(5, 5), 1, "4", false))).Save.Succeeded); // the 121st day
        Assert.False((await SaveAsync(Leave(employee, Day(5, 5), 1, "4", null))).Save.Succeeded);
        Assert.NotNull(await AsHrAsync(s => s.Get<LeaveRegistry>().WarnOverAsync(employee.Id, Day(5, 5), 1, "4", null)));
        Assert.Equal(
            [("ลาคลอด (ลาได้ทั้งหมด)", 120, 120, false), ("ในจำนวนนี้ได้ค่าแรง", 60, 60, true)],
            (await SummaryAsync(employee)).Quotas.Where(q => q.Name is "ลาคลอด (ลาได้ทั้งหมด)" or "ในจำนวนนี้ได้ค่าแรง")
                .Select(q => (q.Name, q.Used, q.Limit, q.PartOfAbove)));
    }

    [Fact] // แก้ครั้งที่ 19: changing the type or the start date of a paid row is checked too
    public async Task Changing_the_type_or_year_of_a_paid_row_checks_the_limit()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(2, 2), 6, "1", true));
        await AddAsync(Leave(employee, Day(2, 2, Year - 1), 6, "1", true));
        var id = await AddAsync(Leave(employee, Day(3, 2), 2, "2", true));
        var row = (await ListAsync(employee)).Single(r => r.Id == id);
        var edit = Leave(employee, Day(3, 2), 2, "2", true) with { Id = id, RowVersion = row.RowVersion };

        Assert.False((await SaveAsync(edit with { Type = "1" })).Save.Succeeded);
        var lastYear = Day(3, 2, Year - 1);
        Assert.False((await SaveAsync(edit with { Type = "1", FromDate = lastYear, ToDate = lastYear })).Save.Succeeded);
        Assert.Equal("2", (await ListAsync(employee)).Single(r => r.Id == id).Type);
    }

    [Fact] // a saved row already over a limit (the limit lowered afterwards) can still have its เหตุผล edited
    public async Task A_row_over_the_limit_keeps_taking_other_edits()
    {
        const int year = 2095; // a year of its own: no other test's สิทธิ์วันลา or ย้ายข้อมูล range covers it
        var employee = await NewEmployeeAsync();
        var law = LeaveEntitlementDays.Default with { Sick = 35 };
        var range = await AsHrAsync(s => s.Get<LeaveEntitlementRegistry>().SaveAsync(
            new LeaveEntitlementInput(null, Day(1, 1, year), Day(12, 31, year), law, null)));
        Assert.True(range.Succeeded, string.Join(", ", range.Errors));
        var id = await AddAsync(Leave(employee, Day(4, 1, year), 35, "2", true));
        var saved = (await AsHrAsync(s => s.Get<LeaveEntitlementRegistry>().ListAsync())).Single(r => r.Id == range.Id);
        await AsHrAsync(s => s.Get<LeaveEntitlementRegistry>().DeleteAsync(saved.Id, saved.RowVersion));
        var row = Assert.Single(await ListAsync(employee, year));

        var result = await SaveAsync(Leave(employee, Day(4, 1, year), 35, "2", true) with { Id = id, RowVersion = row.RowVersion, Remark = "แก้เหตุผล" });

        Assert.True(result.Save.Succeeded, string.Join(", ", result.Save.Errors));
        Assert.Null(result.Quota);
    }

    [Fact] // แก้ครั้งที่ 19: warned while keying, before ได้ค่าแรง is chosen; nothing is written
    public async Task Keying_more_than_what_is_left_warns_at_once()
    {
        var employee = await NewEmployeeAsync();
        var id = await AddAsync(Leave(employee, Day(3, 2), 29, "2", true));
        Task<LeaveQuotaCheck?> WarnAsync(double? days, string? type, int? exceptId = null)
            => AsHrAsync(s => s.Get<LeaveRegistry>().WarnOverAsync(employee.Id, Day(6, 1), days, type, exceptId));

        Assert.Equal(new LeaveQuotaCheck(false, LeaveQuotaTests.Over("ลาป่วย", 30, 29, 2)), await WarnAsync(2, "3"));
        Assert.Null(await WarnAsync(1, "3"));          // exactly what is left
        Assert.Null(await WarnAsync(30, "2", id));     // the row being edited does not count itself
        Assert.Null(await WarnAsync(500, "5"));        // no limit
        Assert.Null(await WarnAsync(500, "8"));        // never paid: no quota to pass
        Assert.Null(await WarnAsync(null, "2"));
        Assert.Null(await WarnAsync(2, null));
        Assert.Single(await ListAsync(employee));
    }

    [Theory] // แก้ครั้งที่ 19: every limited type is warned and refused ได้ค่าแรง past its limit; 15/12/2569: kept as ไม่ได้ค่าแรง (N)
    [InlineData("1", "ลากิจ", 6)]
    [InlineData("2", "ลาป่วย", 30)]
    [InlineData("3", "ลาป่วย", 30)]
    [InlineData("6", "ลาพักร้อน", 6)]
    [InlineData("10", "ลาเพื่อระดมพล", 60)]
    [InlineData("17", "ลาคลอดบุตรกรณีพิเศษ", 15)]
    [InlineData("18", "ลาช่วยเหลือคู่สมรสคลอดบุตร", 15)]
    public async Task Every_limited_type_is_refused_past_its_limit(string type, string name, double limit)
    {
        var employee = await NewEmployeeAsync();

        var warning = await AsHrAsync(s => s.Get<LeaveRegistry>().WarnOverAsync(employee.Id, Day(6, 1), limit + 0.125, type, null));

        Assert.Equal(new LeaveQuotaCheck(false, LeaveQuotaTests.Over(name, limit, 0, limit + 0.125)), warning);
        Assert.False((await SaveAsync(Leave(employee, Day(6, 1), limit + 0.125, type, true))).Save.Succeeded);
        Assert.Empty(await ListAsync(employee));
        Assert.True((await SaveAsync(Leave(employee, Day(6, 1), limit + 0.125, type, false))).Save.Succeeded);
        var line = (await SummaryAsync(employee)).Quotas.Single(q => q.Name == name);
        Assert.Equal(limit + 0.125, line.Used);
        Assert.Equal(Math.Max(0, line.Used - line.Limit), line.Over);
        Assert.True(line.Over > 0);
    }

    [Fact] // แก้ครั้งที่ 19: the จำนวนวัน fits but the hours of the times do not
    public async Task The_time_keyed_cannot_pass_what_is_left()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(3, 2), 29.5, "2", true) with { ToTime = new TimeOnly(12, 0) });
        var wholeDay = Leave(employee, Day(6, 1), 0.5, "3", true); // 08:00–17:00 typed as half a day
        var note = LeaveQuota.ByTimeNote(new TimeOnly(8, 0), new TimeOnly(17, 0), 1, 0.5);

        var refused = await SaveAsync(wholeDay);

        Assert.Equal(new LeaveQuotaCheck(false, $"{LeaveQuotaTests.Over("ลาป่วย", 30, 29.5, 1)}\n{note}"), refused.Quota);
        Assert.Equal("เวลาที่คีย์ 08:00–17:00 เท่ากับ 1 วัน (8 ชม.) แต่ช่องจำนวนวันใส่ 0.5", note);
        Assert.True((await SaveAsync(wholeDay with { ToTime = new TimeOnly(12, 0) })).Save.Succeeded); // 4 hours: what is left
    }

    [Fact] // choosing ได้ค่าแรง on a saved row checks it without counting the row itself
    public async Task Changing_a_saved_row_to_paid_checks_the_quota_without_the_row_itself()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(4, 1), 2, "1", true));
        var id = await AddAsync(Leave(employee, Day(5, 1), 4, "1", false));
        var row = (await ListAsync(employee)).Single(r => r.Id == id);

        var paid = await SaveAsync(Leave(employee, Day(5, 1), 4, "1", true) with { Id = id, RowVersion = row.RowVersion });

        Assert.Equal(new LeaveQuotaCheck(true, Saved), paid.Quota);
        row = (await ListAsync(employee)).Single(r => r.Id == id);
        var unpaid = await SaveAsync(Leave(employee, Day(5, 1), 4, "1", false) with { Id = id, RowVersion = row.RowVersion });
        Assert.Equal(new LeaveQuotaCheck(true, Saved), unpaid.Quota); // changing to N alone is never refused
        row = (await ListAsync(employee)).Single(r => r.Id == id);
        var longer = await SaveAsync(Leave(employee, Day(5, 1), 4.5, "1", false) with { Id = id, RowVersion = row.RowVersion });
        Assert.True(longer.Save.Succeeded); // 15/12/2569: more than what is left is kept as N (ลาเกินสิทธิ์ ไม่ได้ค่าแรง)
        row = (await ListAsync(employee)).Single(r => r.Id == id);
        Assert.Equal(((bool?)false, 4.5), (row.Paid, row.Days));
    }

    [Theory] // every leave uses the right of its type, whether ได้ค่าแรง is Y, N or not chosen yet
    [InlineData(false)]
    [InlineData(null)]
    public async Task Leave_without_pay_uses_the_quota_too(bool? paid)
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(4, 1), 5, "1", paid));

        var over = await SaveAsync(Leave(employee, Day(5, 1), 2, "1", true));

        Assert.Equal(new LeaveQuotaCheck(false, LeaveQuotaTests.Over("ลากิจ", 6, 5, 2)), over.Quota);
        Assert.Equal(5, (await SummaryAsync(employee)).Quotas.Single(q => q.Name == "ลากิจ").Used);
        Assert.True((await SaveAsync(Leave(employee, Day(5, 1), 1, "1", false))).Save.Succeeded);
    }

    [Fact] // the default of a new row: Y while it is within the right
    public async Task A_new_leave_can_be_paid_only_within_the_right()
    {
        var employee = await NewEmployeeAsync(sex: "M");
        await AddAsync(Leave(employee, Day(4, 1), 5, "1", false));
        Task<bool?> PaidAsync(double? days, string? type) => AsHrAsync(s => s.Get<LeaveRegistry>().DefaultPaidAsync(employee.Id, Day(5, 1), days, type));

        Assert.True(await PaidAsync(1, "1"));
        Assert.True(await PaidAsync(1, "5"));    // no limit
        Assert.False(await PaidAsync(2, "1"));   // over what is left: ลาเกินสิทธิ์ ไม่ได้ค่าแรง (15/12/2569)
        Assert.Null(await PaidAsync(1, "8"));    // never paid
        Assert.Null(await PaidAsync(1, "4"));    // ลาคลอด of a man
        Assert.Null(await PaidAsync(null, "1"));
        Assert.Null(await PaidAsync(1, null));
    }

    [Fact] // a new ลาคลอด row: Y within the paid days, N once they are used up, blank when it straddles them
    public async Task A_new_maternity_row_is_unpaid_after_the_paid_days()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(1, 1), 50, "4", true, Day(2, 19)));
        Task<bool?> PaidAsync(double days) => AsHrAsync(s => s.Get<LeaveRegistry>().DefaultPaidAsync(employee.Id, Day(3, 1), days, "4"));

        Assert.True(await PaidAsync(10));
        Assert.Null(await PaidAsync(20));    // 10 paid + 10 unpaid: keyed as two rows
        await AddAsync(Leave(employee, Day(2, 20), 10, "4", true, Day(3, 1)));
        Assert.False(await PaidAsync(20));
        Assert.Null(await PaidAsync(61));    // over the 120
    }

    [Fact] // a saved ลาคลอด row over the paid days (keyed under an older rule) can always be turned to N
    public async Task A_maternity_row_can_always_be_turned_to_unpaid()
    {
        var employee = await NewEmployeeAsync();
        var id = await AddAsync(Leave(employee, Day(1, 1), 60, "4", true, Day(3, 1)));
        await AsHrAsync(s => Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlAsync(
            s.Get<Lockte.Hr.Data.HrDbContext>().Database, $"UPDATE hr.\"Leaves\" SET \"Days\" = 130 WHERE \"Id\" = {id}"));
        var row = Assert.Single(await ListAsync(employee));

        var result = await SaveAsync(Leave(employee, Day(1, 1), 130, "4", false, Day(3, 1)) with { Id = id, RowVersion = row.RowVersion });

        Assert.True(result.Save.Succeeded);
    }

    [Fact] // ลาคลอดต่อครั้ง: rows of one birth share it across the new year; a birth more than 180 days later starts again
    public async Task Maternity_leave_is_limited_per_birth_across_years()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(12, 1, Year - 1), 31, "4", true, Day(12, 31, Year - 1)));

        var over = await SaveAsync(Leave(employee, Day(1, 1), 30, "4", true, Day(1, 30)));

        Assert.Equal(new LeaveQuotaCheck(false, "ลาคลอดได้ค่าแรงเหลือ 29 วัน (ครั้งนี้ 30 วัน)\nให้แยกคีย์: 29 วันเป็น Y และ 1 วันเป็น N"), over.Quota);
        Assert.True((await SaveAsync(Leave(employee, Day(1, 1), 29, "4", true, Day(1, 29)))).Save.Succeeded);
        Assert.Equal(60, (await SummaryAsync(employee)).Quotas.Single(q => q.Name == "ลาคลอด (ลาได้ทั้งหมด)").Used);
        Assert.True((await SaveAsync(Leave(employee, Day(9, 1), 60, "4", true, Day(10, 30)))).Save.Succeeded); // 215 days later
    }

    [Fact] // the next year shows what is left of the same birth; the year before does not count what was keyed after it
    public async Task Each_year_counts_the_birth_up_to_its_own_end()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(11, 4), 57.5, "4", true, Day(12, 31)));
        async Task<(double Used, double? Left, double PaidUsed)> OfAsync(int year)
        {
            var quotas = (await AsHrAsync(s => s.Get<LeaveDirectory>().GetSummaryAsync(employee.Id, year))).Quotas;
            var all = quotas.Single(q => q.Name == "ลาคลอด (ลาได้ทั้งหมด)");
            return (all.Used, all.Left, quotas.Single(q => q.PartOfAbove).Used);
        }

        Assert.Equal((57.5, 62.5, 57.5), await OfAsync(Year + 1));
        var rest = Leave(employee, Day(1, 1, Year + 1), 2.5, "4", true, Day(1, 3, Year + 1)) with { ToTime = new TimeOnly(12, 0) };
        Assert.True((await SaveAsync(rest)).Save.Succeeded);
        Assert.True((await SaveAsync(Leave(employee, Day(1, 4, Year + 1), 10, "4", false, Day(1, 13, Year + 1)))).Save.Succeeded);

        Assert.Equal((70, 50, 60), await OfAsync(Year + 1));
        Assert.Equal((57.5, 62.5, 57.5), await OfAsync(Year));
    }

    [Fact] // ลาคลอด counts every day of the range, the other types leave the holidays out
    public async Task Only_maternity_leave_counts_the_holidays()
    {
        // 2091-12: a วันหยุด in a year no other test uses
        await AsHrAsync(s => s.Get<CalendarRegistry>().SaveWeeklyHolidayAsync(new WeeklyHolidayInput(null, new DateOnly(2091, 12, 2), "วันอาทิตย์", null)));
        Task<double?> DaysAsync(string type) => AsHrAsync(s => s.Get<LeaveDirectory>().CalculateDaysAsync(
            new DateOnly(2091, 12, 1), new DateOnly(2091, 12, 31), new TimeOnly(8, 0), new TimeOnly(17, 0), type));

        Assert.Equal(31, await DaysAsync("4"));
        Assert.Equal(30, await DaysAsync("1"));
    }

    [Theory] // พักร้อน only from a full year of work, as Y, N or not chosen
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task Vacation_needs_a_full_year_of_work_on_the_day_of_the_leave(bool? paid)
    {
        var employee = await NewEmployeeAsync(start: Day(3, 1, Year - 1));

        var early = await SaveAsync(Leave(employee, Day(2, 1), 1, "6", paid));

        Assert.Equal(new LeaveQuotaCheck(false, LeaveQuota.NoVacationMessage), early.Quota);
        Assert.True((await SaveAsync(Leave(employee, Day(3, 2), 1, "6", paid))).Save.Succeeded);
    }

    [Fact] // BR-021: PAY = SUM_D × SALA_DAY (ไม่ปัด) for ได้ค่าแรง; SALA_DAY is the employee's ค่าแรง/วัน when recorded
    public async Task Paid_leave_gets_its_pay_from_the_daily_wage_copied_when_recorded()
    {
        var employee = await NewEmployeeAsync(dailyWage: 400);

        await AddAsync(Leave(employee, Day(9, 1), 0.5, "2", true));
        await AddAsync(Leave(employee, Day(9, 2), 0.375, "2", true) with { DailyWage = 333.5 });
        await AddAsync(Leave(employee, Day(9, 3), 1, "8", false));

        // #354: a typed 333.5 is whole baht 334 before PAY = 0.375 × 334 is worked out
        Assert.Equal([(400.0, 200.0), (334.0, 0.375 * 334), (400.0, 0.0)], (await ListAsync(employee)).Select(r => (r.DailyWage, r.Pay)));
    }

    [Fact] // BR-021 + แก้ครั้งที่ 19: PAY follows the days and type, stays on other edits, and goes when the row is not paid
    public async Task The_pay_follows_the_days_and_goes_when_the_row_is_not_paid()
    {
        var employee = await NewEmployeeAsync(dailyWage: 400);
        var id = await AddAsync(Leave(employee, Day(9, 1), 0.5, "2", true));

        async Task<LeaveDto> EditAsync(double days, bool paid, string? remark = null)
        {
            var row = Assert.Single(await ListAsync(employee));
            await AddAsync(Leave(employee, Day(9, 1), days, "2", paid) with { Id = id, RowVersion = row.RowVersion, Remark = remark });
            return Assert.Single(await ListAsync(employee));
        }

        Assert.Equal(400, (await EditAsync(1, true)).Pay);
        Assert.Equal(400, (await EditAsync(1, true, "ป่วย")).Pay);
        Assert.Equal(0, (await EditAsync(1, false)).Pay);
        Assert.Equal(800, (await EditAsync(2, true)).Pay);
    }

    [Fact] // SCR-30 defaults: วันที่บันทึก = วันนี้, 08:00–17:00
    public async Task A_new_row_takes_todays_date_and_the_default_times()
    {
        var employee = await NewEmployeeAsync();

        await AddAsync(Leave(employee, Day(10, 1), 1, "1", false));

        var row = Assert.Single(await ListAsync(employee));
        Assert.Equal((Today, new TimeOnly(8, 0), new TimeOnly(17, 0), employee.Code), (row.RecordedOn, row.FromTime, row.ToTime, row.EmployeeCode));
    }

    [Fact] // BR-051 (a row without SUM_D is never kept) + what a row needs
    public async Task A_row_needs_an_employee_dates_in_order_days_a_type_and_a_short_remark()
    {
        var employee = await NewEmployeeAsync();
        var ok = Leave(employee, Day(3, 3), 1, "1", false);

        Assert.Equal(["กรุณาเลือกพนักงาน"], (await SaveAsync(ok with { EmployeeId = null })).Save.Errors);
        Assert.Equal(["ไม่พบพนักงานที่เลือก"], (await SaveAsync(ok with { EmployeeId = -1 })).Save.Errors);
        Assert.Equal(["กรุณากรอกวันที่ลา"], (await SaveAsync(ok with { ToDate = null })).Save.Errors);
        Assert.Equal([DateRangeRule.Message], (await SaveAsync(ok with { ToDate = Day(3, 2) })).Save.Errors);
        Assert.Equal(["กรุณากรอกจำนวนวัน"], (await SaveAsync(ok with { Days = null })).Save.Errors);
        Assert.Equal(["จำนวนวันต้องมากกว่า 0"], (await SaveAsync(ok with { Days = 0 })).Save.Errors);
        Assert.Equal(["กรุณาเลือกประเภทการลา"], (await SaveAsync(ok with { Type = " " })).Save.Errors);
        Assert.Equal(["ไม่พบประเภทการลานี้"], (await SaveAsync(ok with { Type = "99" })).Save.Errors);
        // #346: the retired types are not keyed any more
        Assert.Equal(["ประเภท ลากิจฉุกเฉิน เลิกใช้แล้ว ใช้ ลาคลอดบุตรกรณีพิเศษ แทน"], (await SaveAsync(ok with { Type = "9" })).Save.Errors);
        Assert.Equal(["ประเภท ลาอื่นๆ เลิกใช้แล้ว ใช้ ลาช่วยเหลือคู่สมรสคลอดบุตร แทน"], (await SaveAsync(ok with { Type = "7" })).Save.Errors);
        Assert.Single((await SaveAsync(ok with { Remark = new string('ก', 29) })).Save.Errors, e => e.Contains("28"));
        var invalidPaid = await SaveAsync(ok with { Days = null, Paid = true });
        Assert.Null(invalidPaid.Quota); // not checked: the row is not valid yet
        Assert.Empty(await ListAsync(employee));
    }

    [Fact] // subform LEAVE1: the employee's leave of the year, OrderBy FROM_D, id
    public async Task The_leave_of_one_employee_and_year_is_listed_by_start_date_then_entry()
    {
        var (employee, other) = (await NewEmployeeAsync(), await NewEmployeeAsync());
        var may = await AddAsync(Leave(employee, Day(5, 1), 1, "1", false));
        var march = await AddAsync(Leave(employee, Day(3, 1), 1, "2", false));
        var mayAgain = await AddAsync(Leave(employee, Day(5, 1), 0.5, "3", false));
        await AddAsync(Leave(employee, Day(5, 1, Year + 1), 1, "1", false));
        await AddAsync(Leave(other, Day(4, 1), 1, "1", false));

        Assert.Equal([march, may, mayAgain], (await ListAsync(employee)).Select(r => r.Id));
    }

    [Fact] // SCR-30 สรุปการลา subform1: วันลาได้ค่าแรงแยกประเภท, รวม, รวมค่าแรง, และโควตาเทียบสิทธิ์
    public async Task The_summary_shows_paid_days_by_type_and_each_quota_against_its_limit()
    {
        var employee = await NewEmployeeAsync(sex: "M", start: Today.AddDays(-100), dailyWage: 500);
        await AddAsync(Leave(employee, Day(1, 5), 1.5, "1", true));
        await AddAsync(Leave(employee, Day(1, 6), 1, "5", true));
        await AddAsync(Leave(employee, Day(2, 1), 2, "2", true));
        await AddAsync(Leave(employee, Day(2, 2), 4, "3", false));
        await AddAsync(Leave(employee, Day(2, 1, Year - 1), 3, "2", true));

        var summary = await SummaryAsync(employee);

        Assert.Equal(new Dictionary<string, double> { ["1"] = 1.5, ["5"] = 1, ["2"] = 2 }, summary.PaidDaysByType.ToDictionary());
        Assert.Equal((4.5, 4.5 * 500), (summary.PaidDays, summary.PaidPay));
        Assert.Equal(
            [("ลากิจ", 1.5, 3.0, (string?)null), ("ลาป่วย", 6, 30, null), ("ลาพักร้อน", 0, 0, "ยังไม่มีพักร้อน"), // 100 days of work: ลากิจ 3, no พักร้อน yet (#347)
             ("ลาคลอด (ลาได้ทั้งหมด)", 0, 120, "เพศชายลาคลอดไม่ได้"), ("ลาเพื่อระดมพล", 0, 60, null),
             ("ลาคลอดบุตรกรณีพิเศษ", 0, 15, null), ("ลาช่วยเหลือคู่สมรสคลอดบุตร", 0, 15, null)],
            summary.Quotas.Select(q => (q.Name, q.Used, q.Limit, q.Note)));
        Assert.Equal(1.5, summary.Quotas[0].Left);
    }

    [Fact] // BR-022 (SCR-31): ลบการลาของพนักงานที่ FROM_D อยู่ในช่วง DATE_F–DATE_T
    public async Task Deleting_a_date_range_removes_the_employees_leave_starting_in_it()
    {
        var (employee, other) = (await NewEmployeeAsync(), await NewEmployeeAsync());
        await AddAsync(Leave(employee, Day(6, 1), 1, "1", false));
        await AddAsync(Leave(employee, Day(6, 10), 3, "2", false, Day(6, 20)));   // ends after the range: still deleted
        var before = await AddAsync(Leave(employee, Day(5, 31), 2, "2", false, Day(6, 1)));
        var after = await AddAsync(Leave(employee, Day(6, 11), 1, "1", false));
        await AddAsync(Leave(other, Day(6, 5), 1, "1", false));

        var result = await AsHrAsync(s => s.Get<LeaveRegistry>().DeleteRangeAsync(employee.Id, Day(6, 1), Day(6, 10)));

        Assert.Equal((true, (int?)2), (result.Succeeded, result.Id));
        Assert.Equal([before, after], (await ListAsync(employee)).Select(r => r.Id));
        Assert.Single(await ListAsync(other));
        var backwards = await AsHrAsync(s => s.Get<LeaveRegistry>().DeleteRangeAsync(employee.Id, Day(6, 2), Day(6, 1)));
        Assert.Equal([DateRangeRule.Message], backwards.Errors);
    }

    [Fact] // SCR-30: แก้และลบทีละแถว with the rowversion the screen loaded
    public async Task A_row_is_edited_and_deleted_through_the_rowversion_the_screen_loaded()
    {
        var employee = await NewEmployeeAsync();
        var id = await AddAsync(Leave(employee, Day(7, 7), 1, "1", false));
        var loaded = Assert.Single(await ListAsync(employee));

        await AddAsync(Leave(employee, Day(7, 7), 1, "2", false) with { Id = id, RowVersion = loaded.RowVersion, Remark = "ไข้หวัด" });

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            AsHrAsync(s => s.Get<LeaveRegistry>().DeleteAsync(id, loaded.RowVersion)));
        var now = Assert.Single(await ListAsync(employee));
        Assert.Equal(("2", "ลาป่วยมีใบแพทย์", "ไข้หวัด"), (now.Type, now.TypeName, now.Remark));
        Assert.True((await AsHrAsync(s => s.Get<LeaveRegistry>().DeleteAsync(id, now.RowVersion))).Succeeded);
        Assert.Empty(await ListAsync(employee));
    }

    [Fact] // #41: คีย์มือเข้าประวัติรายช่อง (also the rows ลบตามช่วงวัน takes, hand work on one person)
    public async Task Leave_entry_and_range_deletes_are_kept_row_by_row_in_the_history()
    {
        var employee = await NewEmployeeAsync();
        await AddAsync(Leave(employee, Day(8, 8), 1, "1", false));
        await AsHrAsync(s => s.Get<LeaveRegistry>().DeleteRangeAsync(employee.Id, Day(8, 8), Day(8, 8)));

        await using var scope = db.Scope();
        var history = await scope.Get<HistoryService>().SearchAsync(new(Table: LeaveRegistry.LeaveTable, RowKey: employee.Code));
        Assert.Contains(history, h => h.Action == HistoryActions.Added && h.UserName == "hr1");
        Assert.Contains(history, h => h.Action == HistoryActions.Deleted && h.UserName == "hr1");
    }
}
