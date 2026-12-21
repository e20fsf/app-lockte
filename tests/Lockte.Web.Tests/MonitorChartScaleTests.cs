using Lockte.Web.Components.Pages.ServerStatus;

namespace Lockte.Web.Tests;

/// <summary>The Y axis of the /admin/monitor graphs: round numbers, not the largest value times 1.1 (21/12/2569).</summary>
public class MonitorChartScaleTests
{
    [Fact]
    public void A_percent_graph_is_0_to_100_in_fifths()
    {
        var (top, ticks) = LineChart.Scale(76, max: 100, integer: false, bytes: false);

        Assert.Equal(100, top);
        Assert.Equal([0.0, 20, 40, 60, 80, 100], ticks);
    }

    [Theory] // largest value → round top
    [InlineData(4.64, 6.0)]
    [InlineData(0.2, 0.3)]
    [InlineData(76, 80.0)]
    public void Other_graphs_get_round_steps_over_the_largest_value(double largest, double expectedTop)
    {
        var (top, ticks) = LineChart.Scale(largest, null, false, false);

        Assert.Equal(expectedTop, top, 6);
        Assert.Equal(0, ticks[0]);
        Assert.Equal(top, ticks[^1], 6);
        Assert.InRange(ticks.Count, 3, 7);
        Assert.True(ticks.Zip(ticks.Skip(1), (a, b) => b > a).All(x => x));
    }

    [Fact]
    public void Whole_number_graphs_never_step_by_a_fraction()
    {
        var (top, ticks) = LineChart.Scale(2, null, integer: true, bytes: false);

        Assert.All(ticks, t => Assert.Equal(Math.Round(t), t));
        Assert.True(top >= 2);
    }

    [Fact]
    public void Sizes_step_in_round_megabytes()
    {
        var (top, ticks) = LineChart.Scale(186 * 1048576.0, null, integer: false, bytes: true);

        Assert.All(ticks, t => Assert.Equal(0, t % 1048576.0));
        Assert.True(top >= 186 * 1048576.0);
        Assert.Equal(1048576.0 * 50, ticks[1]); // 0, 50, 100, 150, 200 MB
    }

    [Fact]
    public void A_flat_zero_graph_still_has_an_axis()
    {
        var (top, ticks) = LineChart.Scale(0, null, false, false);

        Assert.True(top > 0);
        Assert.True(ticks.Count >= 2);
    }
}
