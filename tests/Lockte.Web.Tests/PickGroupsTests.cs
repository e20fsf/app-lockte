using Lockte.Web.Components.Pick;

namespace Lockte.Web.Tests;

public sealed class PickGroupsTests
{
    private static readonly string[] Prefixes = ["C", "M0", "MI", "MM", "T0", "TE"];

    [Theory]
    [InlineData("CA343", "C")]
    [InlineData("MI0012", "MI")]
    [InlineData("M0001", "M0")]
    [InlineData("te100", "TE")]
    [InlineData("ZZ001", PickGroups.Other)]
    public void A_row_goes_to_the_prefix_its_code_starts_with(string code, string group)
        => Assert.Equal(group, PickGroups.Of(code, Prefixes));

    [Fact]
    public void The_longest_matching_prefix_wins()
        => Assert.Equal("CH", PickGroups.Of("CH001", ["C", "CH"]));

    [Fact]
    public void Groups_are_counted_by_prefix_with_the_rest_last()
        => Assert.Equal([("C", 2), ("MI", 1), (PickGroups.Other, 1)],
            PickGroups.Count(["MI", PickGroups.Other, "C", "C"]));
}
