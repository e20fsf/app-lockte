using Lockte.SharedKernel.Persistence;
using Lockte.Web.Menus;

namespace Lockte.Web.Audit;

public enum HistoryTag { Added, Modified, Deleted, Job, Login, LoginFailed }

/// <summary>One column in the details of an entry.</summary>
public sealed record HistoryLine(string Label, string Value);

/// <summary>One thing somebody did, as the history page shows it: a sentence (without who — shown beside it) and its details.</summary>
public sealed record HistoryItem(DateTimeOffset At, string UserName, HistoryTag Tag, string Text, IReadOnlyList<HistoryLine> Details);

/// <summary>
/// Turns the history's one-row-per-column records into one readable entry per save of one record. Only the wording
/// changes; what is stored stays as it is.
/// </summary>
public static class HistoryStory
{
    private const string Users = "ผู้ใช้";
    private const string DisplayName = "ชื่อที่แสดง";
    private const string Programs = "เข้าโปรแกรมได้";
    private const string ViewPay = "ดูข้อมูลค่าจ้างได้";
    private const string Active = "ใช้งาน";
    private const string Password = "รหัสผ่าน";
    private const string Yes = "ใช่";
    private const int ShortValue = 40;

    /// <summary>Columns of the account that mean nothing to a reader.</summary>
    private static readonly string[] Technical = ["Email", "PhoneNumber"];

    private static readonly Dictionary<string, string> ProgramNames = new()
    {
        [EmployeeMenu.Menu.Key] = "พนักงาน", [OrderMenu.Menu.Key] = "ผลผลิต", [PurchMenu.Menu.Key] = "วัตถุดิบ",
        [CalibMenu.Menu.Key] = "สอบเทียบ", [CashMenu.Menu.Key] = "เงินสดย่อย",
    };

    /// <summary>Entries in the order of <paramref name="rows"/> (newest first as searched).</summary>
    public static IReadOnlyList<HistoryItem> Tell(IEnumerable<HistoryRow> rows)
        => rows
            .GroupBy(r => r.Kind == HistoryKind.Change && r.ChangeSet is { } set
                ? (Set: set, Id: 0L, r.Table, r.RowKey, r.Action)
                : (Set: Guid.Empty, r.Id, r.Table, r.RowKey, r.Action))
            .Select(g => Entry(g.OrderBy(r => r.Id).ToList()))
            .ToList();

    private static HistoryItem Entry(IReadOnlyList<HistoryRow> rows)
    {
        var first = rows[0];
        return first.Kind switch
        {
            HistoryKind.Login => Login(first),
            HistoryKind.Event => Job(first),
            _ => Change(rows),
        };
    }

    private static HistoryItem Login(HistoryRow row)
    {
        var ok = row.Action == HistoryService.LoginSucceeded;
        return new(row.At, row.UserName, ok ? HistoryTag.Login : HistoryTag.LoginFailed,
            ok ? "เข้าสู่ระบบ" : "เข้าสู่ระบบไม่สำเร็จ",
            string.IsNullOrWhiteSpace(row.Detail) ? [] : [new("รายละเอียด", row.Detail)]);
    }

    private static HistoryItem Job(HistoryRow row)
    {
        var details = new List<HistoryLine>();
        if (!string.IsNullOrWhiteSpace(row.Table)) details.Add(new("ข้อมูล", row.Table));
        if (!string.IsNullOrWhiteSpace(row.Detail)) details.Add(new("รายละเอียด", row.Detail));
        var count = row.RowCount is { } n ? $" ({n:N0} แถว)" : "";
        return new(row.At, row.UserName, HistoryTag.Job, row.Action + count, details);
    }

    private static HistoryItem Change(IReadOnlyList<HistoryRow> rows)
    {
        var first = rows[0];
        var tag = first.Action switch
        {
            HistoryActions.Added => HistoryTag.Added,
            HistoryActions.Deleted => HistoryTag.Deleted,
            _ => HistoryTag.Modified,
        };
        var subject = $"{first.Table} {first.RowKey}".Trim();

        var shown = rows.Where(r => !Technical.Contains(r.Column)).ToList();
        if (tag != HistoryTag.Modified)
            shown = shown.Where(r => r.Column != Password && !string.IsNullOrWhiteSpace(tag == HistoryTag.Added ? r.NewValue : r.OldValue)).ToList();
        if (shown.Count == 0) shown = rows.ToList();

        var text = tag switch
        {
            HistoryTag.Added => $"เพิ่ม{subject}",
            HistoryTag.Deleted => $"ลบ{subject}",
            _ => first.Table == Users ? UserEdit(first, shown) ?? Edit(subject, shown) : Edit(subject, shown),
        };
        var details = shown.Select(r => new HistoryLine(r.Column ?? "", tag switch
        {
            HistoryTag.Added => Value(r.Column, r.NewValue),
            HistoryTag.Deleted => Value(r.Column, r.OldValue),
            _ when r.Column == Password => "เปลี่ยนแล้ว",
            _ => $"{Value(r.Column, r.OldValue)} เปลี่ยนเป็น {Value(r.Column, r.NewValue)}",
        })).ToList();
        return new(first.At, first.UserName, tag, text, details);
    }

    private static string Edit(string subject, IReadOnlyList<HistoryRow> changes)
    {
        if (changes is [var one])
            return $"แก้{subject}: {one.Column} {Short(Value(one.Column, one.OldValue))} → {Short(Value(one.Column, one.NewValue))}";
        var names = string.Join(", ", changes.Take(3).Select(c => c.Column));
        var more = changes.Count > 3 ? $" และอีก {changes.Count - 3} ช่อง" : "";
        return $"แก้{subject}: {names}{more}";
    }

    /// <summary>The account changes the จัดการ user page makes, said the way the admin thinks of them; null = no special wording.</summary>
    private static string? UserEdit(HistoryRow first, IReadOnlyList<HistoryRow> changes)
    {
        var who = first.RowKey ?? "";
        if (changes.Any(c => c.Column == Password))
            return string.Equals(who, first.UserName, StringComparison.OrdinalIgnoreCase) ? "เปลี่ยนรหัสผ่านของตัวเอง" : $"ตั้งรหัสผ่านใหม่ให้ {who}";
        if (changes is not [var one]) return null;
        switch (one.Column)
        {
            case DisplayName:
                return $"แก้ชื่อที่แสดงของ {who}: {one.OldValue} → {one.NewValue}";
            case Active:
                return one.NewValue == Yes ? $"เปิดใช้งาน {who}" : $"ปิดใช้งาน {who}";
            case ViewPay:
                return one.NewValue == Yes ? $"ให้ {who} ดูข้อมูลค่าจ้างได้" : $"ไม่ให้ {who} ดูข้อมูลค่าจ้าง";
            case Programs:
                var before = Split(one.OldValue);
                var after = Split(one.NewValue);
                var parts = new List<string>();
                if (after.Except(before).ToList() is { Count: > 0 } given) parts.Add($"ให้ {who} เข้าโปรแกรม{Names(given)}ได้");
                if (before.Except(after).ToList() is { Count: > 0 } taken) parts.Add($"ไม่ให้ {who} เข้าโปรแกรม{Names(taken)}");
                return parts.Count > 0 ? string.Join(" และ", parts) : null;
            default:
                return null;
        }
    }

    private static string[] Split(string? programs)
        => (programs ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string Names(IEnumerable<string> keys) => string.Join(", ", keys.Select(k => ProgramNames.GetValueOrDefault(k, k)));

    private static string Value(string? column, string? value)
        => string.IsNullOrWhiteSpace(value) ? "(ว่าง)" : column == Programs ? Names(Split(value)) : value;

    private static string Short(string value) => value.Length <= ShortValue ? value : value[..ShortValue] + "…";
}
