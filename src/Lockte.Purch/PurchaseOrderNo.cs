using System.Text.RegularExpressions;

namespace Lockte.Purch;

/// <summary>
/// เลขที่ใบสั่งซื้อ as the user sees it. The migration split a legacy number that named more than one supplier (or VAT) into several orders and, since a number
/// cannot repeat, stored the extra ones as "690804-2". The users know them by the number alone (แก้ไขวัตถุดิบครั้งที่ 4), so every screen and print shows it without
/// the suffix; the stored number keeps it, and the supplier tells the two apart.
/// </summary>
public static partial class PurchaseOrderNo
{
    [GeneratedRegex(@"^(\d{6,})-\d{1,2}$")]
    private static partial Regex Split();

    public static string Shown(string orderNo) => Split().Match(orderNo) is { Success: true } m ? m.Groups[1].Value : orderNo;

    /// <summary>What to save when the edit form's number box holds <paramref name="typed"/>: left as shown, the order keeps the number it is stored under.</summary>
    public static string ToStore(string typed, string stored) => typed.Trim() == Shown(stored) ? stored : typed;
}
