using Lockte.Web.Components.Pages.Order;

namespace Lockte.Web.Tests;

/// <summary>เครื่องจำค่าจากบรรทัดก่อน on บันทึกผลผลิต (every แผนก): which line takes which เครื่อง, and when.</summary>
public sealed class MachineCarryTests
{
    private const int Mc01 = 1, Mc02 = 2, T01 = 9;

    private sealed class Line : IMachineLine
    {
        public int? MachineId { get; set; }
        public bool MachineSettled { get; set; }
    }

    private static List<Line> Lines(int count, int? defaultMachine = null)
        => Enumerable.Range(0, count).Select(_ => new Line { MachineId = defaultMachine }).ToList();

    [Fact]
    public void Starting_the_next_line_takes_the_machine_of_the_line_above()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);

        Assert.True(MachineCarry.Start(lines, lines[1]));

        Assert.Equal(Mc01, lines[1].MachineId);
    }

    [Fact]
    public void The_machine_keeps_going_down_line_after_line()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);

        MachineCarry.Start(lines, lines[1]);
        MachineCarry.Start(lines, lines[2]);
        MachineCarry.Start(lines, lines[3]);

        Assert.All(lines.Take(4), l => Assert.Equal(Mc01, l.MachineId));
    }

    [Fact]
    public void Empty_lines_at_the_bottom_are_not_filled_until_the_user_starts_on_them()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);
        MachineCarry.Start(lines, lines[1]);

        Assert.All(lines.Skip(2), l => Assert.Null(l.MachineId));
    }

    [Fact]
    public void A_changed_machine_is_carried_to_the_lines_after_it()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);
        MachineCarry.Start(lines, lines[1]);
        MachineCarry.Start(lines, lines[2]);
        MachineCarry.Choose(lines[2], Mc02);

        MachineCarry.Start(lines, lines[3]);

        Assert.Equal(Mc01, lines[1].MachineId);
        Assert.Equal(Mc02, lines[3].MachineId);
    }

    [Fact]
    public void A_machine_the_line_already_has_is_not_overwritten()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);
        MachineCarry.Choose(lines[1], Mc02);

        Assert.False(MachineCarry.Start(lines, lines[1]));
        Assert.Equal(Mc02, lines[1].MachineId);
    }

    [Fact]
    public void A_carried_machine_stays_when_the_line_above_changes_later()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);
        MachineCarry.Start(lines, lines[1]);
        MachineCarry.Choose(lines[0], Mc02);

        MachineCarry.Start(lines, lines[1]);

        Assert.Equal(Mc01, lines[1].MachineId);
    }

    [Fact]
    public void A_machine_the_user_cleared_stays_empty()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);
        MachineCarry.Start(lines, lines[1]);
        MachineCarry.Choose(lines[1], null);

        MachineCarry.Start(lines, lines[1]);

        Assert.Null(lines[1].MachineId);
    }

    [Fact]
    public void A_line_far_below_takes_the_nearest_machine_above_it()
    {
        var lines = Lines(8);
        MachineCarry.Choose(lines[0], Mc01);
        MachineCarry.Choose(lines[2], Mc02);

        MachineCarry.Start(lines, lines[5]);

        Assert.Equal(Mc02, lines[5].MachineId);
    }

    [Fact]
    public void The_first_line_and_a_table_without_machines_stay_as_they_are()
    {
        var lines = Lines(8);

        Assert.False(MachineCarry.Start(lines, lines[0]));
        Assert.False(MachineCarry.Start(lines, lines[3]));
        Assert.All(lines, l => Assert.Null(l.MachineId));
    }

    [Fact]
    public void In_a_department_with_a_default_machine_the_picked_one_replaces_the_default_on_the_next_line()
    {
        var lines = Lines(8, T01);
        MachineCarry.Choose(lines[0], Mc02);

        MachineCarry.Start(lines, lines[1]);

        Assert.Equal(Mc02, lines[1].MachineId);
        Assert.Equal(T01, lines[2].MachineId);
    }
}
