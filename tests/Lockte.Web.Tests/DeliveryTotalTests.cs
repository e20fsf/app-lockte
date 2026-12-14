using Lockte.Sales;

namespace Lockte.Web.Tests;

/// <summary>แก้ไข 14/12/2569, no database: the รวมทั้งหมด row under แก้ไขรายการส่งของ, like the Access form's total box.</summary>
public sealed class DeliveryTotalTests
{
    private static DeliveryDto Line(int lineNo, decimal quantity, decimal? amount) => new(
        lineNo, "04-69-0727", null, lineNo, 1, "04-14-003", "อ.อมรยนต์", null, lineNo, "สินค้า", "คู่", null, null,
        new DateOnly(2026, 12, 15), "0118463", lineNo, null, quantity, amount, null, true, []);

    [Fact] // the user's bill 0118463: 11 lines, Access shows รวมทั้งหมด 17,570.00
    public void Bill_0118463_totals_11_lines_440_pieces_and_17570()
    {
        decimal[][] lines =
        [
            [40, 1160], [70, 2030], [50, 1450], [20, 580], [70, 3150], [30, 1350],
            [5, 290], [5, 290], [130, 5850], [10, 650], [10, 770],
        ];
        var total = DeliveryTotal.Of(lines.Select((l, i) => Line(i + 1, l[0], l[1])));
        Assert.Equal(new DeliveryTotal(11, 440, 17570.00m), total);
    }

    [Fact] // a line with no value yet adds nothing to the value but still counts
    public void A_line_without_a_value_counts_as_zero_value()
        => Assert.Equal(new DeliveryTotal(2, 15, 100m), DeliveryTotal.Of([Line(1, 10, 100), Line(2, 5, null)]));

    [Fact]
    public void No_lines_total_zero()
        => Assert.Equal(new DeliveryTotal(0, 0, 0), DeliveryTotal.Of([]));
}
