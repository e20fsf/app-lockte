namespace Lockte.Web.Components.Pages.Order;

/// <summary>What the screen of a new ORDER (SCR-05) checks about its lines before it saves, removes or leaves.</summary>
internal static class OrderEntryForm
{
    /// <summary>Has the user put anything on this line?</summary>
    public static bool HasContent(bool hasProduct, decimal? quantity, decimal? price, string name, string unit)
        => hasProduct || quantity is not null || price is not null || !string.IsNullOrWhiteSpace(name) || !string.IsNullOrWhiteSpace(unit);

    /// <summary>
    /// The line numbers (from 1) with a จำนวน but no รหัสสินค้า. Such a line cannot be saved, and dropping it in silence
    /// would lose it. A line without a จำนวน is still dropped quietly (BR-002 step 1).
    /// </summary>
    public static IReadOnlyList<int> MissingProduct(IEnumerable<(bool HasProduct, decimal? Quantity)> lines)
        => lines.Select((line, i) => (line, no: i + 1))
            .Where(x => !x.line.HasProduct && x.line.Quantity is not null)
            .Select(x => x.no)
            .ToList();
}
