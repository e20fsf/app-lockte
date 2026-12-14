using Lockte.Web.Components.Pages.Order;

namespace Lockte.Web.Tests;

/// <summary>กรอกซ้ำได้เร็วขึ้นบนบันทึกผลผลิต (every แผนก): แบบ A จำค่าจากบรรทัดก่อน and แบบ B คัดลอกบรรทัดบน.</summary>
public sealed class LineCarryTests
{
    private const int Mc01 = 1, Mc02 = 2;

    private sealed class Line : ICarryLine
    {
        public int? MachineId { get; set; }
        public bool MachineSettled { get; set; }
        public string? Product { get; set; }
        public int? ShiftId { get; set; }
        public decimal? Hours { get; set; }
        public string? Lot1 { get; set; }
        public decimal? Good { get; set; }
        public bool Carried { get; set; }

        public bool HasProduct => Product is not null;
        public bool IsBlank => Product is null && ShiftId is null && Hours is null && Lot1 is null && Good is null;

        public void CopyFrom(ICarryLine source)
        {
            var from = (Line)source;
            (Product, ShiftId, Hours, Lot1) = (from.Product, from.ShiftId, from.Hours, from.Lot1);
        }
    }

    private static List<Line> Lines(int count) => Enumerable.Range(0, count).Select(_ => new Line()).ToList();

    private static List<Line> WithFirst()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);
        (lines[0].Product, lines[0].ShiftId, lines[0].Hours, lines[0].Lot1, lines[0].Good) = ("BA001", 1, 8m, "AL-01", 120m);
        return lines;
    }

    [Fact]
    public void Starting_a_blank_line_takes_everything_but_the_quantities_from_the_line_above()
    {
        var lines = WithFirst();

        Assert.True(LineCarry.Start(lines, lines[1]));

        Assert.Equal((Mc01, "BA001", (int?)1, (decimal?)8m, "AL-01", (decimal?)null, true),
            (lines[1].MachineId, lines[1].Product, lines[1].ShiftId, lines[1].Hours, lines[1].Lot1, lines[1].Good, lines[1].Carried));
    }

    [Fact]
    public void The_values_keep_going_down_and_follow_a_change()
    {
        var lines = WithFirst();
        LineCarry.Start(lines, lines[1]);
        lines[1].Product = "BA002";

        LineCarry.Start(lines, lines[2]);

        Assert.Equal("BA002", lines[2].Product);
    }

    [Fact]
    public void A_line_the_user_already_keyed_is_not_overwritten()
    {
        var lines = WithFirst();
        lines[1].Hours = 4m;

        LineCarry.Start(lines, lines[1]);

        Assert.Equal(((string?)null, (decimal?)4m, false), (lines[1].Product, lines[1].Hours, lines[1].Carried));
    }

    [Fact]
    public void Starting_again_on_a_carried_line_keeps_what_the_user_changed()
    {
        var lines = WithFirst();
        LineCarry.Start(lines, lines[1]);
        lines[1].Product = "BA009";

        LineCarry.Start(lines, lines[1]);

        Assert.Equal("BA009", lines[1].Product);
    }

    [Fact]
    public void The_lines_nobody_went_to_stay_empty()
    {
        var lines = WithFirst();

        LineCarry.Start(lines, lines[1]);

        Assert.All(lines.Skip(2), l => Assert.True(l.IsBlank && l.MachineId is null));
    }

    [Fact]
    public void With_no_product_above_nothing_but_the_machine_is_carried()
    {
        var lines = Lines(3);
        MachineCarry.Choose(lines[0], Mc01);

        LineCarry.Start(lines, lines[1]);

        Assert.Equal((Mc01, (string?)null, false), (lines[1].MachineId, lines[1].Product, lines[1].Carried));
    }

    [Fact]
    public void Copy_above_overwrites_the_line_with_the_line_above_and_its_machine()
    {
        var lines = WithFirst();
        MachineCarry.Choose(lines[1], Mc02);
        (lines[1].Product, lines[1].Hours, lines[1].Good) = ("BA777", 2m, 50m);

        Assert.True(LineCarry.CopyAbove(lines, lines[1]));

        Assert.Equal((Mc01, "BA001", (decimal?)8m, (decimal?)50m), (lines[1].MachineId, lines[1].Product, lines[1].Hours, lines[1].Good));
    }

    [Fact]
    public void Copy_above_skips_empty_lines_and_does_nothing_without_a_product_above()
    {
        var lines = WithFirst();
        Assert.True(LineCarry.CopyAbove(lines, lines[3]));
        Assert.Equal("BA001", lines[3].Product);

        var none = Lines(3);
        Assert.False(LineCarry.CopyAbove(none, none[1]));
        Assert.Null(none[1].Product);
    }
}
