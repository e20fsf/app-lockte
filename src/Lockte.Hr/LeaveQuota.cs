namespace Lockte.Hr;

/// <summary>
/// ประเภทการลา (SR of การลา, T-ประเภทการลางาน): codes 1–16 with their legacy names (data-model) and, since #346 (Q-47), 17 and 18
/// which the user's marked-up ใบลางาน put in place of 9 (ลากิจฉุกเฉิน) and 7 (ลาอื่นๆ). 7 and 9 are <see cref="Retired"/>:
/// no longer offered when keying a leave, their names kept for the rows already saved.
/// </summary>
public static class LeaveTypes
{
    public const int Length = 2;

    public static IReadOnlyDictionary<string, string> Names { get; } = new Dictionary<string, string>
    {
        ["1"] = "ลากิจ", ["2"] = "ลาป่วยมีใบแพทย์", ["3"] = "ลาป่วยไม่มีใบแพทย์", ["4"] = "ลาคลอด",
        ["5"] = "ลาอุบัติเหตุในงาน", ["6"] = "ลาพักร้อน", ["7"] = "ลาอื่นๆ", ["8"] = "ขาดงาน", ["9"] = "ลากิจฉุกเฉิน",
        ["10"] = "ลาเพื่อระดมพล", ["11"] = "ลาเพื่อการศึกษาฝึกอบรมของบริษัท", ["12"] = "ลาทำหมัน",
        ["13"] = "ลากิจโดยไม่ได้แจ้งก่อนล่วงหน้า", ["14"] = "ลากิจเกินกำหนด", ["15"] = "ลาเพื่อการศึกษาฝึกอบรมส่วนตัว",
        ["16"] = "ลาป่วยเป็นโรคระบาด",
        ["17"] = "ลาคลอดบุตรกรณีพิเศษ", ["18"] = "ลาช่วยเหลือคู่สมรสคลอดบุตร",
    };

    /// <summary>ลากิจฉุกเฉิน (9) and ลาอื่นๆ (7): replaced by 17 and 18 on the form; old rows keep their code.</summary>
    public static IReadOnlySet<string> Retired { get; } = new HashSet<string> { "7", "9" };

    /// <summary>
    /// The types on offer, in the order of the form and the reports (SCR-30 dropdown, RPT-31 columns, the ใบลา): the legacy 1–16 with 17 in
    /// the place of 9 and 18 in the place of 7. SR 16 stays last (the totals are the first 15).
    /// </summary>
    public static IReadOnlyList<string> Codes { get; } = ["1", "2", "3", "4", "5", "6", "18", "8", "17", "10", "11", "12", "13", "14", "15", "16"];

    /// <summary>ลาคลอด: จำนวนวัน counts every day of the range, holidays too, and the right is per birth, not per year.</summary>
    public const string Maternity = "4";

    /// <summary>ค่าแรงระหว่างลา as a share of the daily wage: 50% for ลาคลอดบุตรกรณีพิเศษ, full for every other.</summary>
    public static double PayRate(string type) => type == "17" ? 0.5 : 1;

    /// <summary>The ceilings of the two new types, in days (ได้ค่าแรง).</summary>
    public const int SpecialMaternityDays = 15, SpouseMaternityDays = 15;
}

/// <summary>
/// ผลตรวจโควตา (BR-020): whether the row may be saved, and the legacy MsgBox text — null when the legacy showed none
/// (SR 16). <see cref="Title"/> is the MsgBox title.
/// </summary>
public sealed record LeaveQuotaCheck(bool CanSave, string? Message)
{
    public string Title => CanSave ? "บันทึก" : "ไม่บันทึก";
}

/// <summary>
/// BR-020 ตรวจโควตาลาที่ได้ค่าแรง, as <c>SAL_AfterUpdate</c> of ฟอร์ม LEAVE_A: the same Select Case, limits and messages.
/// "ใช้ไปแล้ว" comes from the caller: every leave of the employee by SR of the calendar year (Q-27, #23), ได้ค่าแรง or not.
/// </summary>
public static class LeaveQuota
{
    public const string SaveMessage = "คลิกปุ่ม OK เพื่อทำการบันทึก";
    public const string NoVacationMessage = "ไม่สามารถบันทึกได้ เนื่องจากยังไม่มีพักร้อน";
    public const string MaleMaternityMessage = "ไม่สามารถบันทึกได้ เนื่องจากเพศชายลาคลอดไม่ได้";

    /// <summary>แก้ครั้งที่ 19: the head of the message when ได้ค่าแรง would go over the limit.</summary>
    public const string OverTitle = "ลาเกินสิทธิ์ ไม่ได้ค่าแรง";

    /// <summary>15/12/2569: the last line when nothing ได้ค่าแรง is left — the leave is still kept, as N.</summary>
    public const string UnpaidOnlyLine = "บันทึกได้แบบไม่ได้ค่าแรง (N)";

    /// <summary>The line added when it is the time keyed, not the จำนวนวัน, that passes the limit.</summary>
    public static string ByTimeNote(TimeOnly from, TimeOnly to, double timedDays, double keyedDays) => FormattableString.Invariant(
        $"เวลาที่คีย์ {from:HH\\:mm}–{to:HH\\:mm} เท่ากับ {timedDays:0.###} วัน ({timedDays * 8:0.##} ชม.) แต่ช่องจำนวนวันใส่ {keyedDays:0.###}");

    /// <summary>The types with a limit, in the order of the quota table on SCR-30. Types of one group count together.</summary>
    public static IReadOnlyList<LeaveQuotaRule> Limits { get; } =
    [
        new("ลากิจ", ["1", "9"], 6),
        new("ลาป่วย", ["2", "3"], 30),
        new("ลาพักร้อน", ["6"], 12),
        new("ลาคลอด", ["4"], 60),
        new("ลาเพื่อระดมพล", ["10"], 60),
        new("ลาคลอดบุตรกรณีพิเศษ", ["17"], LeaveTypes.SpecialMaternityDays),
        new("ลาช่วยเหลือคู่สมรสคลอดบุตร", ["18"], LeaveTypes.SpouseMaternityDays),
    ];

    private static readonly Dictionary<string, string> NeverPaid = new()
    {
        ["7"] = "ไม่สามารถบันทึกได้ เนื่องจากลาอื่นๆไม่ได้ค่าแรง",
        ["8"] = "ไม่สามารถบันทึกได้ เนื่องจากขาดงานไม่ได้ค่าแรง",
        ["13"] = "ไม่สามารถบันทึกได้ เนื่องจากเป็นการลาที่ไม่ได้ค่าแรง",
        ["14"] = "ไม่สามารถบันทึกได้ เนื่องจากเป็นการลาที่ไม่ได้ค่าแรง",
        ["15"] = "ไม่สามารถบันทึกได้ เนื่องจากเป็นการลาที่ไม่ได้ค่าแรง",
    };

    private static readonly HashSet<string> Unlimited = ["5", "11", "12"];

    /// <summary>
    /// ลาคลอด is checked whatever SAL says (below, <c>CheckMaternity</c>). Every other type: SAL = N is never checked. SAL = Y: ลาพักร้อน needs <paramref name="hasVacation"/> first and ลาคลอด SEX = F first,
    /// then <paramref name="days"/> + the group's used days ≤ its limit. SR 16 (and any SR not in the legacy Select
    /// Case) shows no message and is saved without a limit (⚠ kept).
    /// </summary>
    /// <param name="personalDays">#347: ลากิจได้ค่าแรง of the employee on the leave's date (<see cref="PersonalLimit"/>); null = the legacy 6.</param>
    /// <param name="vacationDays">#347: สิทธิพักร้อน of the year of the leave (<see cref="VacationEntitlement"/>, 0 = none yet); null = hasVacation and the legacy 12.</param>
    /// <param name="entitlement">UAT 10: the สิทธิ์วันลา in force on the leave's date (<see cref="LeaveEntitlementRegistry"/>); null = <see cref="LeaveEntitlementDays.Default"/>.</param>
    /// <param name="paidMaternityDays">ลาคลอด: the ได้ค่าแรง days already used of this birth; its used days of both kinds are in <paramref name="usedDays"/>.</param>
    public static LeaveQuotaCheck Check(string type, bool paid, double days, IReadOnlyDictionary<string, double> usedDays,
        string? sex, bool hasVacation, double? personalDays = null, double? vacationDays = null, LeaveEntitlementDays? entitlement = null,
        double paidMaternityDays = 0)
    {
        if (type == LeaveTypes.Maternity)
            return CheckMaternity(paid, days, usedDays.GetValueOrDefault(type), paidMaternityDays, sex, entitlement ?? LeaveEntitlementDays.Default);
        if (!paid || Unlimited.Contains(type)) return new(true, SaveMessage);
        if (NeverPaid.TryGetValue(type, out var never)) return new(false, never);
        if (Limits.FirstOrDefault(l => l.Types.Contains(type)) is not { } limit) return new(true, null);
        if (type == "6" && !(vacationDays is { } v ? v > 0 : hasVacation)) return new(false, NoVacationMessage);
        var ceiling = limit.Types[0] switch
        {
            "1" => personalDays ?? limit.Days,
            "6" => vacationDays ?? limit.Days,
            var first => (entitlement ?? LeaveEntitlementDays.Default).LimitOf(first),
        };
        var used = limit.Used(usedDays);
        return days + used <= ceiling ? new(true, SaveMessage) : new(false, limit.OverMessage(ceiling, used, days));
    }

    /// <summary>
    /// ลาคลอด of one birth: <see cref="LeaveEntitlementDays.MaternityTotal"/> days in all, of which at most
    /// <see cref="LeaveEntitlementDays.Maternity"/> ได้ค่าแรง. A row that passes the paid days is refused as Y — keyed as two rows,
    /// the paid part and the rest — and taken as N.
    /// </summary>
    private static LeaveQuotaCheck CheckMaternity(bool paid, double days, double used, double paidUsed, string? sex, LeaveEntitlementDays entitlement)
    {
        if (sex != "F") return new(false, MaleMaternityMessage);
        var (total, paidLimit) = (entitlement.MaternityTotal, entitlement.Maternity);
        var left = Math.Max(0, total - used);
        if (used + days > total)
            return new(false, $"ลาเกินสิทธิ์\nลาคลอดได้ {total:0.###} วัน ใช้ไปแล้ว {used:0.###} วัน เหลือ {left:0.###} วัน (ครั้งนี้ {days:0.###} วัน)\nบันทึกไม่ได้");
        if (!paid || paidUsed + days <= paidLimit) return new(true, SaveMessage);
        var paidLeft = Math.Max(0, paidLimit - paidUsed);
        return new(false, paidLeft == 0
            ? $"ลาคลอดได้ค่าแรงครบ {paidLimit:0.###} วันแล้ว\nบันทึกได้เฉพาะแบบไม่ได้ค่าแรง (N) อีก {left:0.###} วัน"
            : $"ลาคลอดได้ค่าแรงเหลือ {paidLeft:0.###} วัน (ครั้งนี้ {days:0.###} วัน)\nให้แยกคีย์: {paidLeft:0.###} วันเป็น Y และ {days - paidLeft:0.###} วันเป็น N");
    }

    /// <summary>ลาคลอด rows no further apart than this are one birth and share its right.</summary>
    public const int SameBirthGapDays = 180;

    /// <summary>
    /// The births among one employee's ลาคลอด rows, oldest first: a row starting within <see cref="SameBirthGapDays"/> of the end of
    /// the one before belongs to the same birth, across years too.
    /// </summary>
    public static IReadOnlyList<MaternitySpell> MaternitySpells(IEnumerable<MaternitySpell> rows)
    {
        var spells = new List<MaternitySpell>();
        foreach (var row in rows.OrderBy(r => r.Start))
        {
            if (spells.Count > 0 && row.Start.DayNumber - spells[^1].End.DayNumber <= SameBirthGapDays)
            {
                var last = spells[^1];
                spells[^1] = new(last.Start, row.End > last.End ? row.End : last.End, last.Days + row.Days, last.PaidDays + row.PaidDays);
            }
            else spells.Add(row);
        }
        return spells;
    }

    /// <summary>
    /// ลากิจได้ค่าแรง (#347, answer of 2026-11-02): 3 วัน from the first day, 6 วัน once the employee has worked a year (อายุงาน ≥ 365 วัน as
    /// on the ใบลา, <see cref="HrDocumentDirectory.PersonalLeaveText"/>); a blank START is the legacy's 6.
    /// </summary>
    /// <remarks>UAT 10: the 3 and the 6 are those of <paramref name="entitlement"/> (null = <see cref="LeaveEntitlementDays.Default"/>).</remarks>
    public static double PersonalLimit(DateOnly? startDate, DateOnly on, LeaveEntitlementDays? entitlement = null)
    {
        var days = entitlement ?? LeaveEntitlementDays.Default;
        return startDate is { } start && on.DayNumber - start.DayNumber + 1 < 365 ? days.PersonalFirstYear : days.Personal;
    }

    /// <summary>
    /// สิทธิพักร้อน of the calendar year of <paramref name="on"/> by the announcement of 25 มิ.ย. 2562: none until a year is worked (the day
    /// before the start date a year on); in the calendar year of that anniversary 6 + 0.5 × (13 − month of START) — the share of the first
    /// year, once; 6 in every later year. A blank START is entitled to 6 (the legacy, <see cref="HasVacation"/>).
    /// </summary>
    /// <remarks>
    /// UAT 10: the 6 is the ลาพักร้อน of <paramref name="entitlement"/> (null = <see cref="LeaveEntitlementDays.Default"/>), and the share
    /// of the first year is a twelfth of it a month (0.5 of 6).
    /// </remarks>
    public static double VacationEntitlement(DateOnly? startDate, DateOnly on, LeaveEntitlementDays? entitlement = null)
    {
        var yearly = (entitlement ?? LeaveEntitlementDays.Default).Vacation;
        if (startDate is not { } start) return yearly;
        if (on.DayNumber - start.DayNumber + 1 < 365) return 0;
        return on.Year - start.Year > 1 ? yearly : yearly + yearly / 12 * (13 - start.Month);
    }

    /// <summary>อายุงาน ≥ 365 วัน (คิวรี สรุปการลา00): DateDiff("d", START, Date()) ≥ 365; a blank START counts as YES (⚠ kept).</summary>
    public static bool HasVacation(DateOnly? startDate, DateOnly today)
        => startDate is not { } start || today.DayNumber - start.DayNumber >= 365;
}

/// <summary>ลาคลอด from <see cref="Start"/> to <see cref="End"/> of <see cref="Days"/> วัน, <see cref="PaidDays"/> of them ได้ค่าแรง: one row, or all the rows of one birth.</summary>
public sealed record MaternitySpell(DateOnly Start, DateOnly End, double Days, double PaidDays = 0);

/// <summary>One limit of BR-020: the days of <see cref="Types"/> together may reach <see cref="Days"/>.</summary>
public sealed record LeaveQuotaRule(string Name, IReadOnlyList<string> Types, double Days)
{
    /// <summary>
    /// แก้ครั้งที่ 19 (replaces the legacy MsgBox): ได้ค่าแรง over the limit — with the ceiling of this employee, what is used and left.
    /// 15/12/2569: ลาเกินสิทธิ์ is kept as ไม่ได้ค่าแรง (N), so the last line says how to key it: all N, or the part left as Y and the rest N.
    /// </summary>
    public string OverMessage(double ceiling, double used, double days)
    {
        var left = Math.Max(0, ceiling - used);
        return $"{LeaveQuota.OverTitle}\n{Name}ได้ค่าแรง {ceiling:0.###} วัน ใช้ไปแล้ว {used:0.###} วัน เหลือ {left:0.###} วัน (ครั้งนี้ {days:0.###} วัน)\n"
            + (left == 0 ? LeaveQuota.UnpaidOnlyLine : $"ให้แยกคีย์: {left:0.###} วันเป็น Y และ {days - left:0.###} วันเป็น N (ไม่ได้ค่าแรง)");
    }

    public double Used(IReadOnlyDictionary<string, double> usedDays) => Types.Sum(t => usedDays.GetValueOrDefault(t));
}

/// <summary>
/// สิทธิ์วันลาได้ค่าแรง of one range (UAT 10): the days of each BR-020 limit, which HR may change when the law does
/// (<see cref="LeaveEntitlementRegistry"/>).
/// </summary>
public sealed record LeaveEntitlementDays(double PersonalFirstYear, double Personal, double Sick, double Vacation, double Maternity,
    double Military, double SpecialMaternity, double SpouseMaternity, double MaternityTotal = 120)
{
    /// <summary>The limits before UAT 10 (BR-020, #346, #347): taken by a date no range covers.</summary>
    public static LeaveEntitlementDays Default { get; } = new(3, 6, 30, VacationPay.Entitlement, 60, 60,
        LeaveTypes.SpecialMaternityDays, LeaveTypes.SpouseMaternityDays);

    // Maternity = the ลาคลอด days paid; MaternityTotal = the days that may be taken, paid or not.

    /// <summary>The days of the limit whose first SR is <paramref name="firstType"/> (<see cref="LeaveQuota.Limits"/>); ลากิจ is the one after a year.</summary>
    public double LimitOf(string firstType) => firstType switch
    {
        "1" => Personal,
        "2" => Sick,
        "6" => Vacation,
        "4" => Maternity,
        "10" => Military,
        "17" => SpecialMaternity,
        "18" => SpouseMaternity,
        _ => throw new ArgumentOutOfRangeException(nameof(firstType), firstType, "Not a limit of BR-020."),
    };
}
