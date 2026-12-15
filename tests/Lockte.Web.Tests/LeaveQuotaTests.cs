using System.Globalization;
using Lockte.Hr;

namespace Lockte.Web.Tests;

/// <summary>
/// BR-020 ตรวจโควตาลาที่ได้ค่าแรง (SAL_AfterUpdate of ฟอร์ม LEAVE_A) as a rule on its own: AC-08 = the five cases of
/// the Input/Expected table in specs/employee/business-rules.md, then every SR of the legacy Select Case.
/// </summary>
public sealed class LeaveQuotaTests
{
    private const string Saved = "คลิกปุ่ม OK เพื่อทำการบันทึก";

    /// <summary>แก้ครั้งที่ 19: the message when ได้ค่าแรง would go over a limit.</summary>
    internal static string Over(string name, double limit, double used, double days)
    {
        var left = Math.Max(0, limit - used);
        return FormattableString.Invariant($"ลาเกินสิทธิ์ ไม่ได้ค่าแรง\n{name}ได้ค่าแรง {limit} วัน ใช้ไปแล้ว {used} วัน เหลือ {left} วัน (ครั้งนี้ {days} วัน)\n")
            + (left == 0 ? "บันทึกได้แบบไม่ได้ค่าแรง (N)" : FormattableString.Invariant($"ให้แยกคีย์: {left} วันเป็น Y และ {days - left} วันเป็น N (ไม่ได้ค่าแรง)"));
    }

    [Fact] // 15/12/2569: past the right nothing ได้ค่าแรง is left, so it is keyed N; part left: split
    public void Over_the_right_says_to_key_it_unpaid_or_split()
    {
        Assert.EndsWith("\nบันทึกได้แบบไม่ได้ค่าแรง (N)", Check("3", true, 1, new() { ["2"] = 30 }).Message);
        Assert.EndsWith("\nให้แยกคีย์: 0.5 วันเป็น Y และ 1.5 วันเป็น N (ไม่ได้ค่าแรง)", Check("3", true, 2, new() { ["2"] = 29.5 }).Message);
        Assert.Equal(new LeaveQuotaCheck(true, Saved), Check("3", false, 5, new() { ["2"] = 49.75 }));
    }

    private static LeaveQuotaCheck Check(string type, bool paid, double days, Dictionary<string, double>? used = null,
        string? sex = "F", bool hasVacation = true)
        => LeaveQuota.Check(type, paid, days, used ?? [], sex, hasVacation);

    [Fact] // AC-08 #1: SR=1, ใช้ไปแล้ว (SR1+SR9) = 5, ลาใหม่ 1 → บันทึก (=6 พอดี)
    public void Case_1_personal_leave_up_to_exactly_six_days_is_saved()
        => Assert.Equal(new LeaveQuotaCheck(true, Saved), Check("1", true, 1, new() { ["1"] = 3, ["9"] = 2 }));

    [Fact] // AC-08 #2: SR=9, ใช้ไปแล้ว 5.5, ลาใหม่ 1 → ไม่บันทึก
    public void Case_2_emergency_leave_over_six_days_with_personal_leave_is_not_saved()
        => Assert.Equal(new LeaveQuotaCheck(false, Over("ลากิจ", 6, 5.5, 1)),
            Check("9", true, 1, new() { ["1"] = 5.5 }));

    [Fact] // AC-08 #3: SR=6, อายุงาน 200 วัน → ไม่บันทึก
    public void Case_3_vacation_before_a_year_of_work_is_not_saved()
        => Assert.Equal(new LeaveQuotaCheck(false, "ไม่สามารถบันทึกได้ เนื่องจากยังไม่มีพักร้อน"),
            Check("6", true, 1, hasVacation: false));

    [Fact] // AC-08 #4: SR=4, SEX=M → ไม่บันทึก
    public void Case_4_maternity_leave_of_a_man_is_not_saved()
        => Assert.Equal(new LeaveQuotaCheck(false, "ไม่สามารถบันทึกได้ เนื่องจากเพศชายลาคลอดไม่ได้"), Check("4", true, 1, sex: "M"));

    [Theory] // ลาคลอด: 120 วันต่อครั้ง ได้ค่าแรงไม่เกิน 60 วัน
    [InlineData(true, 10, 50, 50, null)]                    // exactly 60 paid
    [InlineData(false, 50, 70, 60, null)]                   // exactly 120 in all, unpaid
    [InlineData(true, 5, 70, 60, "ลาคลอดได้ค่าแรงครบ 60 วันแล้ว\nบันทึกได้เฉพาะแบบไม่ได้ค่าแรง (N) อีก 50 วัน")]
    [InlineData(true, 20, 50, 50, "ลาคลอดได้ค่าแรงเหลือ 10 วัน (ครั้งนี้ 20 วัน)\nให้แยกคีย์: 10 วันเป็น Y และ 10 วันเป็น N")]
    [InlineData(false, 55, 70, 60, "ลาเกินสิทธิ์\nลาคลอดได้ 120 วัน ใช้ไปแล้ว 70 วัน เหลือ 50 วัน (ครั้งนี้ 55 วัน)\nบันทึกไม่ได้")]
    [InlineData(true, 55, 70, 60, "ลาเกินสิทธิ์\nลาคลอดได้ 120 วัน ใช้ไปแล้ว 70 วัน เหลือ 50 วัน (ครั้งนี้ 55 วัน)\nบันทึกไม่ได้")]
    public void Maternity_leave_has_120_days_of_which_60_are_paid(bool paid, double days, double used, double paidUsed, string? refused)
        => Assert.Equal(new LeaveQuotaCheck(refused is null, refused ?? Saved),
            LeaveQuota.Check("4", paid, days, new Dictionary<string, double> { ["4"] = used }, "F", true, paidMaternityDays: paidUsed));

    [Fact] // AC-08 #5: SR=8, SAL=N → บันทึก (ไม่ตรวจ)
    public void Case_5_unpaid_leave_is_never_checked()
        => Assert.Equal(new LeaveQuotaCheck(true, Saved), Check("8", false, 100, new() { ["8"] = 100 }));

    [Theory] // the limits: SUM_D ใหม่ + ใช้ไปแล้ว ≤ limit passes, above fails
    [InlineData("2", "3", 30, "ลาป่วย")]
    [InlineData("3", "2", 30, "ลาป่วย")]
    [InlineData("6", "6", 12, "ลาพักร้อน")]
    [InlineData("10", "10", 60, "ลาเพื่อระดมพล")]
    [InlineData("1", "9", 6, "ลากิจ")]
    [InlineData("17", "17", 15, "ลาคลอดบุตรกรณีพิเศษ")] // #346
    [InlineData("18", "18", 15, "ลาช่วยเหลือคู่สมรสคลอดบุตร")] // #346
    public void Each_limited_type_counts_its_group_up_to_the_limit(string type, string usedType, double limit, string name)
    {
        Assert.Equal(new LeaveQuotaCheck(true, Saved), Check(type, true, 0.5, new() { [usedType] = limit - 0.5 }));
        Assert.Equal(new LeaveQuotaCheck(false, Over(name, limit, limit - 0.5, 0.625)), Check(type, true, 0.625, new() { [usedType] = limit - 0.5 }));
    }

    [Fact] // the used days of other groups do not count
    public void Other_types_do_not_use_the_quota()
        => Assert.True(Check("1", true, 6, new() { ["2"] = 30, ["6"] = 12, ["8"] = 50 }).CanSave);

    [Theory] // อุบัติเหตุในงาน, ฝึกอบรมของบริษัท, ทำหมัน: ไม่จำกัด
    [InlineData("5")]
    [InlineData("11")]
    [InlineData("12")]
    public void Some_types_have_no_limit(string type)
        => Assert.Equal(new LeaveQuotaCheck(true, Saved), Check(type, true, 500, new() { [type] = 500 }));

    [Theory] // ห้ามได้ค่าแรง
    [InlineData("7", "ไม่สามารถบันทึกได้ เนื่องจากลาอื่นๆไม่ได้ค่าแรง")]
    [InlineData("8", "ไม่สามารถบันทึกได้ เนื่องจากขาดงานไม่ได้ค่าแรง")]
    [InlineData("13", "ไม่สามารถบันทึกได้ เนื่องจากเป็นการลาที่ไม่ได้ค่าแรง")]
    [InlineData("14", "ไม่สามารถบันทึกได้ เนื่องจากเป็นการลาที่ไม่ได้ค่าแรง")]
    [InlineData("15", "ไม่สามารถบันทึกได้ เนื่องจากเป็นการลาที่ไม่ได้ค่าแรง")]
    public void Some_types_are_never_paid(string type, string message)
    {
        Assert.Equal(new LeaveQuotaCheck(false, message), Check(type, true, 0.125));
        Assert.Equal(new LeaveQuotaCheck(true, Saved), Check(type, false, 0.125));
    }

    [Fact] // SR=16 ลาป่วยเป็นโรคระบาด is not in the legacy Select Case: no message, saved, no limit (⚠ kept)
    public void Epidemic_sick_leave_has_no_rule_and_no_message()
        => Assert.Equal(new LeaveQuotaCheck(true, null), Check("16", true, 500, new() { ["16"] = 500 }));

    [Fact] // ลาคลอดของผู้หญิง: the SEX check comes first, then the 60 days
    public void Maternity_leave_needs_a_woman_and_then_the_limit()
    {
        Assert.True(Check("4", true, 60, sex: "F").CanSave);
        Assert.False(Check("4", true, 1, sex: null).CanSave); // Text70 = "F" is false for a blank SEX
    }

    [Fact] // ลาพักร้อน: อายุงานก่อน แล้วจึงเพดาน 12 วัน
    public void Vacation_needs_a_year_of_work_and_then_the_limit()
        => Assert.Equal(new LeaveQuotaCheck(false, "ไม่สามารถบันทึกได้ เนื่องจากยังไม่มีพักร้อน"),
            Check("6", true, 20, hasVacation: false));

    [Theory] // อายุงาน ≥ 365 วัน = DateDiff("d", START, Date()) ≥ 365; a blank START counts as YES (IIf(Null < 365) is false)
    [InlineData("2025-10-19", true)]
    [InlineData("2025-10-20", false)]
    [InlineData("2026-04-02", false)] // 200 days
    [InlineData(null, true)]
    public void A_year_of_work_is_365_days_counted_to_today(string? start, bool expected)
        => Assert.Equal(expected, LeaveQuota.HasVacation(start is null ? null : DateOnly.Parse(start, CultureInfo.InvariantCulture), new DateOnly(2026, 10, 19)));

    [Fact] // #346 (Q-47): 17 and 18 take the places of 9 and 7; the old two keep their names but are not offered
    public void The_new_types_replace_the_old_two_in_the_list()
    {
        Assert.Equal("ลาคลอดบุตรกรณีพิเศษ", LeaveTypes.Names["17"]);
        Assert.Equal("ลาช่วยเหลือคู่สมรสคลอดบุตร", LeaveTypes.Names["18"]);
        Assert.Equal(16, LeaveTypes.Codes.Count);
        Assert.Equal(("18", "17", "16"), (LeaveTypes.Codes[6], LeaveTypes.Codes[8], LeaveTypes.Codes[^1]));
        Assert.DoesNotContain("7", LeaveTypes.Codes);
        Assert.DoesNotContain("9", LeaveTypes.Codes);
        Assert.All(LeaveTypes.Retired, c => Assert.Equal(c == "7" ? "ลาอื่นๆ" : "ลากิจฉุกเฉิน", LeaveTypes.Names[c]));
        Assert.All(LeaveTypes.Codes.Concat(LeaveTypes.Retired), c => Assert.True(c.Length <= LeaveTypes.Length));
    }

    [Theory] // จ่าย 50% only for ลาคลอดบุตรกรณีพิเศษ
    [InlineData("17", 0.5)]
    [InlineData("18", 1)]
    [InlineData("1", 1)]
    public void The_pay_rate_of_a_type(string type, double rate) => Assert.Equal(rate, LeaveTypes.PayRate(type));

    [Theory] // #347 ลากิจ: 3 วัน until a year is worked (365 days counting the first), then 6; a blank START is the legacy 6
    [InlineData("2026-01-10", "2026-01-09", 3)] // before the start
    [InlineData("2025-11-04", "2026-11-02", 3)] // one day short of the anniversary (the day before the start date a year on)
    [InlineData("2025-11-03", "2026-11-02", 6)] // the anniversary
    [InlineData("2025-11-02", "2026-11-02", 6)]
    [InlineData("2020-01-01", "2026-11-02", 6)]
    [InlineData(null, "2026-11-02", 6)]
    public void Personal_leave_is_three_days_until_a_year_is_worked(string? start, string on, double expected)
        => Assert.Equal(expected, LeaveQuota.PersonalLimit(start is null ? null : DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture), DateOnly.Parse(on, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory] // #347 พักร้อน by the announcement of 25 มิ.ย. 2562: none, then 6 + 0.5 × (13 − month) in the year of the anniversary, then 6
    [InlineData("2018-05-18", "2019-05-16", 0)]   // day before the anniversary
    [InlineData("2018-05-18", "2019-05-17", 10)]  // the announcement's example: 6 + 4
    [InlineData("2018-05-18", "2019-12-31", 10)]
    [InlineData("2018-05-18", "2020-01-01", 6)]
    [InlineData("2024-01-15", "2025-01-14", 12)]  // January starters: 6 + 6
    [InlineData("2024-12-31", "2025-12-30", 6.5)] // December: 6 + 0.5
    [InlineData("2026-03-01", "2026-11-02", 0)]
    [InlineData(null, "2026-11-02", 6)]
    public void Vacation_entitlement_follows_the_announcement(string? start, string on, double expected)
        => Assert.Equal(expected, LeaveQuota.VacationEntitlement(start is null ? null : DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture), DateOnly.Parse(on, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact] // #347: the checks use the employee's limits and say them in the message
    public void The_checks_use_the_limits_of_the_employee()
    {
        Assert.Equal(new LeaveQuotaCheck(false, Over("ลากิจ", 3, 2.5, 1)),
            LeaveQuota.Check("1", true, 1, new Dictionary<string, double> { ["1"] = 2.5 }, "F", true, personalDays: 3));
        Assert.True(LeaveQuota.Check("1", true, 0.5, new Dictionary<string, double> { ["1"] = 2.5 }, "F", true, personalDays: 3).CanSave); // exactly 3
        Assert.Equal(new LeaveQuotaCheck(false, Over("ลาพักร้อน", 10, 9.5, 1)),
            LeaveQuota.Check("6", true, 1, new Dictionary<string, double> { ["6"] = 9.5 }, "F", true, vacationDays: 10));
        Assert.True(LeaveQuota.Check("6", true, 0.5, new Dictionary<string, double> { ["6"] = 9.5 }, "F", true, vacationDays: 10).CanSave);
        Assert.Equal(new LeaveQuotaCheck(false, "ไม่สามารถบันทึกได้ เนื่องจากยังไม่มีพักร้อน"),
            LeaveQuota.Check("6", true, 1, new Dictionary<string, double>(), "F", true, vacationDays: 0));
        Assert.Equal(new LeaveQuotaCheck(false, Over("ลาพักร้อน", 6.5, 6, 1)),
            LeaveQuota.Check("6", true, 1, new Dictionary<string, double> { ["6"] = 6 }, "F", true, vacationDays: 6.5));
    }
}
