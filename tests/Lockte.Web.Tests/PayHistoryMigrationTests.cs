using System.Runtime.Versioning;
using Lockte.Hr;
using Lockte.Migration;
using Lockte.Web.Audit;

namespace Lockte.Web.Tests;

/// <summary>
/// เครื่องมือย้ายข้อมูล: ผลค่าแรง (#51) — ค่าแรง + สำเนาของ ค่าแรง from 1 ม.ค. 2568 (or paid from then) into one table, from a fake
/// <c>พนักงาน.accdb</c>, read back through <see cref="PayPeriodDirectory"/>; plus the row counts and the totals per period.
/// </summary>
[Collection(MigrationDbCollection.Name)]
[SupportedOSPlatform("windows")]
public sealed class PayHistoryMigrationTests(MigrationDbFixture db) : IDisposable
{
    private static readonly DateTime Oct12 = new(2026, 10, 12);
    private static readonly DateTime Sep27 = new(2026, 9, 27);

    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("lockte-pay-history-test-");

    public void Dispose() => TestFiles.DeleteScratch(work);

    private static (string, object?)[] Period(DateTime from, DateTime to, DateTime payDate)
        => [("FROM_DATE", from), ("TO_DATE", to), ("PAY_D", payDate)];

    private static (string, object?)[] Copy(string? id, DateTime from, DateTime to, DateTime payDate, int w, int payW, int payOt = 0, int ot = 0)
        => [("ID", id), ("W", w), ("PAY_W", payW), ("PAY_OT", payOt), ("OT", ot), ("TT_OT", 0), ("SUNDAY", 2), ("HOLIDAY", 0), ("HOT", 0.0),
            .. Period(from, to, payDate)];

    /// <summary>
    /// ค่าแรง of the open period 12–26 ต.ค. 2569 (D001, O001) and the history: D001's copy of it (W and OT rounded to Long),
    /// O001's copy with another PAY_W, the closed period 27 ก.ย.–11 ต.ค. (D001 twice, F001, two orphans that get a stand-in, a blank ID), the
    /// งวด 2 ช่วง at new year 2569 whose first part ends on the second's TO_DATE, the one at new year 2568 kept right (its
    /// first part starts in 2567 but is paid 16 ม.ค. 2568, so it moves too), the period before it paid 1 ม.ค. 2568 (moves),
    /// one of 2567 paid in 2567 (stays) and a row without FROM_DATE.
    /// </summary>
    private static FakeLegacyFile WithPay()
    {
        var (oct26, nov1, oct11, oct16) = (new DateTime(2026, 10, 26), new DateTime(2026, 11, 1), new DateTime(2026, 10, 11), new DateTime(2026, 10, 16));
        var (dec27, jan1, jan11, jan16) = (new DateTime(2025, 12, 27), new DateTime(2026, 1, 1), new DateTime(2026, 1, 11), new DateTime(2026, 1, 16));
        const string history = "สำเนาของ ค่าแรง";
        return FakeLegacyFile.Standard()
            .Row("ค่าแรง", [("ID", "D001"), ("SA", 400.0), ("W", 12.5), ("L", 1.0), ("OT", 3.5), ("TT_OT", 8.0), ("PAY_W", 5400), ("PAY_OT", 1263),
                ("HOT", 52.5), ("SUNDAY", 2.0), ("HOLIDAY", 0.0), .. Period(Oct12, oct26, nov1)])
            .Row("ค่าแรง", [("ID", "o001"), ("SA", 15600.0), ("W", 13.0), ("L", 0.0), ("OT", 0.0), ("TT_OT", 0.0), ("PAY_W", 7800), ("PAY_OT", 0),
                ("HOT", 0.0), ("SUNDAY", 2.0), ("HOLIDAY", 0.0), .. Period(Oct12, oct26, nov1)])
            .Row(history, [.. Copy("D001", Oct12, oct26, nov1, w: 12, payW: 5400, payOt: 1263, ot: 4).Where(c => c.Item1 is not ("TT_OT" or "HOT")),
                ("TT_OT", 8), ("HOT", 52.5)])
            .Row(history, Copy("O001", Oct12, oct26, nov1, w: 13, payW: 7700))
            .Row(history, Copy("D001", Sep27, oct11, oct16, w: 11, payW: 4400, payOt: 210, ot: 3))
            .Row(history, Copy("F001", Sep27, oct11, oct16, w: 13, payW: 10500))
            .Row(history, Copy("d001", Sep27, oct11, oct16, w: 1, payW: 400))
            .Row(history, Copy("X998", Sep27, oct11, oct16, w: 13, payW: 5200))      // orphan, no แผนก for X: a stand-in without แผนก
            .Row(history, Copy("D997", Sep27, oct11, oct16, w: 12, payW: 3000))      // orphan, แผนก of D: a stand-in in ไดคาสท์
            .Row(history, Copy(null, Sep27, oct11, oct16, w: 1, payW: 1))
            .Row(history, Copy("D001", dec27, jan11, jan16, w: 3, payW: 1200))
            .Row(history, Copy("D001", jan1, jan11, jan16, w: 8, payW: 3200))
            .Row(history, Copy("D001", new DateTime(2024, 11, 27), new DateTime(2024, 12, 11), new DateTime(2024, 12, 16), w: 13, payW: 5135))
            .Row(history, Copy("D001", new DateTime(2024, 12, 12), new DateTime(2024, 12, 26), new DateTime(2025, 1, 1), w: 13, payW: 5130))
            .Row(history, Copy("D001", new DateTime(2024, 12, 27), new DateTime(2024, 12, 31), new DateTime(2025, 1, 16), w: 3, payW: 1185))
            .Row(history, Copy("D001", new DateTime(2025, 1, 1), new DateTime(2025, 1, 11), new DateTime(2025, 1, 16), w: 8, payW: 3160))
            .Row(history, ("ID", "D001"), ("W", 1), ("PAY_W", 400));
    }

    private async Task<MigrationReport> RunAsync()
    {
        var source = Path.Combine(work.FullName, "pay.accdb");
        if (!File.Exists(source)) WithPay().Save(source);
        return await MigrationTool.RunAsync(db.Services, source, null, Path.Combine(work.FullName, "out"));
    }

    private async Task<T> ReadAsync<T>(Func<TestScope, Task<T>> read)
    {
        await using var scope = db.Scope("hr1");
        return await read(scope);
    }

    private Task<int> HistoryCountAsync()
        => ReadAsync(async s => (await s.Get<HistoryService>().SearchAsync(new HistoryFilter(Max: 100_000))).Count);

    private Task<IReadOnlyList<PayPeriodDto>> PeriodsAsync() => ReadAsync(s => s.Get<PayPeriodDirectory>().ListAsync());

    private Task<IReadOnlyList<EmployeePay>> PayOfAsync(PayPeriodDto period) => ReadAsync(s => s.Get<PayPeriodDirectory>().GetPayAsync(period.Id));

    [AccessFact]
    public async Task Pay_of_every_period_started_or_paid_from_2568_is_loaded_into_its_period_and_counted()
    {
        var historyBefore = await HistoryCountAsync();
        var report = await RunAsync();

        var periods = await PeriodsAsync();
        Assert.Equal(
        [
            (new DateOnly(2026, 10, 12), new DateOnly(2026, 10, 26), PayPeriodStep.Set), // the open period of ตั้งวันที่ตัดWEEK keeps its step
            (new DateOnly(2026, 9, 27), new DateOnly(2026, 10, 11), PayPeriodStep.SlipPrinted),
            (new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 11), PayPeriodStep.SlipPrinted),
            (new DateOnly(2025, 12, 27), new DateOnly(2025, 12, 31), PayPeriodStep.SlipPrinted), // ช่วงที่ 1 of BR-008, TO_DATE fixed
            (new DateOnly(2025, 1, 1), new DateOnly(2025, 1, 11), PayPeriodStep.SlipPrinted),
            (new DateOnly(2024, 12, 27), new DateOnly(2024, 12, 31), PayPeriodStep.SlipPrinted), // starts in 2567, paid 16 ม.ค. 2568
            (new DateOnly(2024, 12, 12), new DateOnly(2024, 12, 26), PayPeriodStep.SlipPrinted), // paid 1 ม.ค. 2568
        ], periods.Select(p => (p.From, p.To, p.CompletedStep)));

        var open = await PayOfAsync(periods[0]);
        Assert.Equal(["D001", "O001"], open.Select(p => p.Code));
        var d001 = open[0];
        Assert.Equal((400.0, 12.5, 1.0, 3.5, 8, 5400m, 1263m, 52.5m, 2), // from ค่าแรง: SA and L, W and OT not rounded
            (d001.Rate, d001.Normal, d001.PaidLeave, d001.Overtime, d001.HolidayHours, d001.PayNormal, d001.PayOvertime, d001.Hot, d001.WeeklyHolidays));
        Assert.Equal(7800m, open[1].PayNormal); // not the history's copy with another PAY_W

        var closed = await PayOfAsync(periods[1]);
        Assert.Equal(["D001", "D997", "F001", "X998"], closed.Select(p => p.Code));
        Assert.Equal((0.0, 11.0, 0.0, 3.0, 4400m, 210m), // the history keeps no SA or L
            (closed[0].Rate, closed[0].Normal, closed[0].PaidLeave, closed[0].Overtime, closed[0].PayNormal, closed[0].PayOvertime));
        var report2 = await ReadAsync(s => s.Get<PayPeriodDirectory>().GetPayReportAsync(periods[1].Id, null));
        Assert.Equal("ไดคาสท์", report2!.Lines.Single(l => l.Pay.Code == "D001").DepartmentName); // แผนก of today

        var count = Assert.Single(report.Tables, t => t.NewTable == "hr.PayResults");
        Assert.Equal((17, 2, 4, 11, 11), (count.SourceRows, count.Excluded, count.Rejected, count.Loaded, count.InDatabase));
        var stands = Assert.Single(report.Tables, t => t.LegacyTable == OrphanPayEmployeeMigration.CountTable);
        Assert.Equal((2, 0, 0, 2, 2), (stands.SourceRows, stands.Excluded, stands.Rejected, stands.Loaded, stands.InDatabase));
        Assert.True(report.Balanced, string.Join("\n", report.Tables.Where(t => !t.Balanced).Select(t => t.ToString())
            .Concat(report.MonthlyTotals.Where(m => !m.Balanced).Select(m => m.ToString()))));
        var sep27 = report.MonthlyTotals.Single(m => m.Table == "hr.PayResults" && m.Month == "งวด 2026-09-27" && m.Measure == "ค่าแรง (PAY_W)");
        Assert.Equal((4400.0 + 10500 + 400 + 5200 + 3000 + 1, 4400.0 + 10500 + 5200 + 3000, 4400.0 + 10500 + 5200 + 3000), // the orphans are loaded
            (sep27.Source, sep27.Expected, sep27.InDatabase));
        var dec27 = report.MonthlyTotals.Single(m => m.Table == "hr.PayResults" && m.Month == "งวด 2024-12-27" && m.Measure == "ค่าแรง (PAY_W)");
        Assert.Equal((1185.0, 1185.0, 1185.0), (dec27.Source, dec27.Expected, dec27.InDatabase));
        Assert.DoesNotContain(report.MonthlyTotals, m => m.Month == "งวด 2024-11-27"); // paid 16 ธ.ค. 2567: stays
        Assert.Equal(historyBefore, await HistoryCountAsync());

        Assert.Contains(report.Exceptions, e => e.Rule == "DQ-2" && e.Key == "2026-10-12 O001" && e.Problem.Contains("ค่าแรง"));
        Assert.Contains(report.Exceptions, e => e.Rule == "DQ-2" && e.Key == "2026-09-27 D001");
        Assert.DoesNotContain(report.Exceptions, e => e.Rule == "DQ-6" && e.Action == MigrationReport.NotLoaded); // created, not skipped
        Assert.Contains(report.Exceptions, e => e.Rule == "DQ-6" && e.Table == "EMPLO" && e.Key.StartsWith("X998 (1 แถว, ลาออก 2026-10-11)")
            && e.Action.Contains(OrphanPayEmployeeMigration.Created) && e.Action.Contains("ไม่มีแผนก"));
        Assert.Contains(report.Exceptions, e => e.Rule == "DQ-6" && e.Key.StartsWith("D997 ") && e.Action.Contains("แผนก ไดคาสท์"));
        Assert.Contains(report.Exceptions, e => e.Rule == "DQ-1" && e.Table == "สำเนาของ ค่าแรง");
        Assert.Contains(report.Exceptions, e => e.Key == "งวด 2025-12-27" && e.Action.Contains("2025-12-31"));
        Assert.DoesNotContain(report.Exceptions, e => e.Key == "งวด 2024-12-27" && e.Action != "โหลดเป็น 0"); // ends 31 ธ.ค.: no overlap
        // SA/L: one line per period loaded from the history, not one per employee
        Assert.Equal(["งวด 2024-12-12", "งวด 2024-12-27", "งวด 2025-01-01", "งวด 2025-12-27", "งวด 2026-01-01", "งวด 2026-09-27"],
            report.Exceptions.Where(e => e.Action == "โหลดเป็น 0").Select(e => e.Key).Order());
    }

    [AccessFact] // ลบแล้วโหลดใหม่ รันซ้ำได้
    public async Task A_second_run_loads_the_same_results_again()
    {
        await RunAsync();
        var report = await RunAsync();

        Assert.Equal(7, (await PeriodsAsync()).Count);
        Assert.Equal(11, Assert.Single(report.Tables, t => t.NewTable == "hr.PayResults").InDatabase);
        Assert.Equal(2, Assert.Single(report.Tables, t => t.LegacyTable == OrphanPayEmployeeMigration.CountTable).InDatabase); // the stand-ins are deleted and made again
    }

    [AccessFact] // the stand-in is only for the pay results: the legacy had no EMPLO row, so no list, form or register shows it (decided 2026-10-25)
    public async Task A_stand_in_is_hidden_from_every_list_and_register_but_counted_in_the_pay_reports()
    {
        var historyBefore = await HistoryCountAsync();
        await RunAsync();

        var closed = (await PeriodsAsync()).Single(p => p.From == new DateOnly(2026, 9, 27));
        var pay = await PayOfAsync(closed);
        var standIn = pay.Single(p => p.Code == "X998");
        Assert.Equal("(ไม่ทราบชื่อ) X998", standIn.Name);
        Assert.Contains(pay, p => p.Code == "D997"); // the pay results count it (RPT-02/09)

        await using var scope = db.Scope("hr1");
        var directory = scope.Get<EmployeeDirectory>();
        Assert.DoesNotContain(await directory.SearchAsync(), e => e.Code is "X998" or "D997");
        Assert.Empty(await directory.SearchAsync("X998"));
        Assert.Null(await directory.FindByCodeAsync("X998"));
        Assert.Null(await directory.GetAsync(standIn.EmployeeId));

        Assert.DoesNotContain(await scope.Get<GovernmentFormDirectory>().ListInsuredPersonsAsync(), p => p.Name.Contains("ไม่ทราบชื่อ")); // RPT-51
        Assert.Null(await scope.Get<GovernmentFormDirectory>().GetKor2Async(standIn.EmployeeId)); // คร.2
        Assert.DoesNotContain(await scope.Get<HrDocumentDirectory>().ListResignedAsync(), r => r.Name.Contains("ไม่ทราบชื่อ")); // RPT-55
        Assert.DoesNotContain(await scope.Get<OnboardingDirectory>().GetRegisterAsync(), r => r.Name.Contains("ไม่ทราบชื่อ"));
        Assert.DoesNotContain((await scope.Get<OnboardingDirectory>().GetWorkingEmployeesAsync()).Lines, l => l.Name.Contains("ไม่ทราบชื่อ"));
        Assert.Null(await scope.Get<HrDocumentDirectory>().GetCertificateAsync(standIn.EmployeeId));

        // …but the pay reports count it, so RPT-09/10 match the legacy, which did not join EMPLO
        var monthEnd = await scope.Get<PayHistoryReportDirectory>().GetMonthEndReportAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), null);
        Assert.Contains(monthEnd.Lines, l => l.Code == "X998");
        Assert.Contains(monthEnd.Lines, l => l.Code == "D997" && l.DepartmentName == "ไดคาสท์");
        Assert.Equal(historyBefore, await HistoryCountAsync());
    }

    [AccessFact] // a screen cannot open, change or resign the stand-in
    public async Task A_stand_in_cannot_be_changed_on_a_screen()
    {
        await RunAsync();
        var closed = (await PeriodsAsync()).Single(p => p.From == new DateOnly(2026, 9, 27));
        var id = (await PayOfAsync(closed)).Single(p => p.Code == "X998").EmployeeId;

        await using var scope = db.Scope("hr1");
        var edit = await scope.Get<EmployeeRegistry>().SaveAsync(new EmployeeInput { Id = id, Code = "X998", Name = "แก้", RowVersion = new byte[8] });
        Assert.False(edit.Succeeded);
        var resign = await scope.Get<ResignationRegistry>().ResignAsync(id, null, null, new byte[8]);
        Assert.False(resign.Succeeded);
        var clash = await scope.Get<EmployeeRegistry>().SaveAsync(new EmployeeInput { Code = "x998", Name = "ซ้ำ" });
        Assert.False(clash.Succeeded); // the code stays taken
    }

    [AccessFact]
    public async Task Without_an_orphan_code_no_stand_in_is_made()
    {
        var source = Path.Combine(work.FullName, "plain.accdb");
        FakeLegacyFile.Standard()
            .Row("ค่าแรง", [("ID", "D001"), ("W", 12.0), ("PAY_W", 5400), ("PAY_OT", 0), ("OT", 0), ("TT_OT", 0), ("SUNDAY", 2), ("HOLIDAY", 0), ("HOT", 0.0),
                .. Period(Oct12, new DateTime(2026, 10, 26), new DateTime(2026, 11, 1))])
            .Save(source);
        var report = await MigrationTool.RunAsync(db.Services, source, null, Path.Combine(work.FullName, "plain-out"));

        Assert.DoesNotContain(report.Exceptions, e => e.Table == "EMPLO" && e.Rule == "DQ-6");
        var stands = Assert.Single(report.Tables, t => t.LegacyTable == OrphanPayEmployeeMigration.CountTable);
        Assert.Equal((0, 0, 0, 0, 0), (stands.SourceRows, stands.Excluded, stands.Rejected, stands.Loaded, stands.InDatabase));
        Assert.True(report.Balanced);
    }
}
