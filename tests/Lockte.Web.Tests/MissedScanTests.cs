using Lockte.Hr;
using Lockte.SharedKernel;
using Lockte.SharedKernel.Persistence;

namespace Lockte.Web.Tests;

/// <summary>แก้ครั้งที่ 18: บันทึกและพิมพ์รายงานพนักงานสแกนนิ้วไม่ติดหรือไม่ได้สแกนนิ้ว.</summary>
[Collection(LocalDbCollection.Name)]
public sealed class MissedScanTests(LocalDbFixture db)
{
    private static int lastCode;

    /// <summary>Letter + 3 digits (Text(4)); "O" keeps clear of the other test classes' codes.</summary>
    private static string NewCode() => $"O{Interlocked.Increment(ref lastCode):D3}";

    /// <summary>Tests share one database: each test works on its own far-away month.</summary>
    private static DateOnly NewMonth() => new(Random.Shared.Next(3000, 9000), Random.Shared.Next(1, 13), 1);

    private async Task<T> AsHrAsync<T>(Func<TestScope, Task<T>> action)
    {
        await using var scope = db.Scope("hr1");
        return await action(scope);
    }

    private async Task<int> NewEmployeeAsync(string code)
    {
        var result = await AsHrAsync(s => s.Get<EmployeeRegistry>().SaveAsync(new EmployeeInput { Code = code, Name = "นาย สแกน " + code }));
        Assert.True(result.Succeeded, string.Join(", ", result.Errors));
        return result.Id!.Value;
    }

    private async Task<int> AddAsync(DateOnly date, int employeeId, string? time, string? remark = null)
    {
        var result = await AsHrAsync(s => s.Get<MissedScanRegistry>().SaveAsync(new MissedScanInput(null, date, employeeId, time, remark, null)));
        Assert.True(result.Succeeded, string.Join(", ", result.Errors));
        return result.Id!.Value;
    }

    private Task<IReadOnlyList<MissedScanDto>> ListAsync(DateOnly month, int? employeeId = null)
        => AsHrAsync(s => s.Get<MissedScanDirectory>().ListAsync(month, month.AddMonths(1).AddDays(-1), employeeId));

    [Fact]
    public async Task Save_needs_a_date_and_an_employee_and_keeps_the_time_as_typed()
    {
        var month = NewMonth();
        var employee = await NewEmployeeAsync(NewCode());
        var registry = (Func<MissedScanInput, Task<ServiceResult>>)(input => AsHrAsync(s => s.Get<MissedScanRegistry>().SaveAsync(input)));

        Assert.Contains("กรุณากรอกวันที่", (await registry(new(null, null, employee, "12.00", null, null))).Errors);
        Assert.Contains("กรุณาเลือกพนักงาน", (await registry(new(null, month, null, "12.00", null, null))).Errors);
        Assert.Contains("ไม่พบพนักงานที่เลือก", (await registry(new(null, month, int.MaxValue, "12.00", null, null))).Errors);
        Assert.False((await registry(new(null, month, employee, new string('1', MissedScanRegistry.TimeLength + 1), null, null))).Succeeded);

        // No format lock on เวลา: whatever is typed is kept (trimmed); a blank time is no time.
        await AddAsync(month, employee, " เช้า ");
        await AddAsync(month.AddDays(1), employee, "  ", " ลืมสแกน ");
        var rows = await ListAsync(month, employee);
        Assert.Equal([("เช้า", (string?)null), (null, "ลืมสแกน")], rows.Select(r => (r.Time, r.Remark)));
    }

    [Fact]
    public async Task Edit_and_delete_carry_the_loaded_rowversion()
    {
        var month = NewMonth();
        var employee = await NewEmployeeAsync(NewCode());
        await AddAsync(month, employee, "07.45");
        var row = Assert.Single(await ListAsync(month, employee));

        var edited = await AsHrAsync(s => s.Get<MissedScanRegistry>().SaveAsync(
            new MissedScanInput(row.Id, month.AddDays(2), employee, "17.00", "ออก", row.RowVersion)));
        Assert.True(edited.Succeeded);
        var after = Assert.Single(await ListAsync(month, employee));
        Assert.Equal((month.AddDays(2), "17.00", "ออก"), (after.Date, after.Time, after.Remark));

        // The screen still holds the old rowversion: both an edit and a delete with it are refused.
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AsHrAsync(s => s.Get<MissedScanRegistry>().SaveAsync(
            new MissedScanInput(row.Id, month, employee, "12.00", null, row.RowVersion))));
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => AsHrAsync(s => s.Get<MissedScanRegistry>().DeleteAsync(row.Id, row.RowVersion)));

        Assert.True((await AsHrAsync(s => s.Get<MissedScanRegistry>().DeleteAsync(after.Id, after.RowVersion))).Succeeded);
        Assert.Empty(await ListAsync(month, employee));
        Assert.True((await AsHrAsync(s => s.Get<MissedScanRegistry>().DeleteAsync(after.Id, after.RowVersion))).Succeeded); // already gone
    }

    [Fact]
    public async Task Report_has_one_line_per_employee_by_code_with_the_dates_in_order()
    {
        var month = NewMonth();
        var first = NewCode();
        var second = NewCode();
        var b = await NewEmployeeAsync(second);
        var a = await NewEmployeeAsync(first);
        await AddAsync(month.AddDays(9), a, "17.00");
        await AddAsync(month.AddDays(3), a, "12.00");
        await AddAsync(month.AddDays(3), b, null);
        await AddAsync(month.AddMonths(1), a, "08.00"); // next month: outside the range

        var report = await AsHrAsync(s => s.Get<MissedScanDirectory>().GetReportAsync(month, month.AddMonths(1).AddDays(-1), null));

        Assert.Equal([first, second], report.Lines.Select(l => l.EmployeeCode));
        Assert.Equal([$"{ThaiDate.Format(month.AddDays(3))} ( 12.00 )", $"{ThaiDate.Format(month.AddDays(9))} ( 17.00 )"],
            report.Lines[0].Entries.Select(e => e.Text));
        Assert.Equal([ThaiDate.Format(month.AddDays(3))], report.Lines[1].Entries.Select(e => e.Text));
        Assert.Equal(3, report.Count);
        Assert.True(report.IsWholeMonth);

        var one = await AsHrAsync(s => s.Get<MissedScanDirectory>().GetReportAsync(month, month.AddMonths(1).AddDays(-1), b));
        Assert.Equal(second, one.EmployeeCode);
        Assert.Equal([second], one.Lines.Select(l => l.EmployeeCode));
    }

    [Fact]
    public void Title_names_the_month_only_for_a_whole_month()
    {
        Assert.Equal("สรุปไม่สแกนนิ้วประจำเดือน ธันวาคม 2569",
            new MissedScanReport(new(2026, 12, 1), new(2026, 12, 31), null, []).Title);
        Assert.Equal("สรุปไม่สแกนนิ้วประจำเดือน กุมภาพันธ์ 2571",
            new MissedScanReport(new(2028, 2, 1), new(2028, 2, 29), null, []).Title);
        Assert.Equal(MissedScanReport.BaseTitle, new MissedScanReport(new(2026, 12, 1), new(2026, 12, 15), null, []).Title);
        Assert.Equal(MissedScanReport.BaseTitle, new MissedScanReport(new(2026, 11, 15), new(2026, 12, 14), null, []).Title);
    }
}
