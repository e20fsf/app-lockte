using Lockte.Web.Components.Pages.Order;

namespace Lockte.Web.Tests;

public sealed class OrderEntryFormTests
{
    [Fact]
    public void A_line_with_a_quantity_but_no_product_is_reported_by_its_number()
        => Assert.Equal([2, 4], OrderEntryForm.MissingProduct([(true, 10m), (false, 5m), (false, null), (false, 0m)]));

    [Fact]
    public void A_line_without_a_quantity_is_not_reported()
        => Assert.Empty(OrderEntryForm.MissingProduct([(true, null), (false, null), (true, 1m)]));

    [Fact]
    public void An_untouched_line_has_no_content()
        => Assert.False(OrderEntryForm.HasContent(false, null, null, "", " "));

    [Theory]
    [InlineData(true, null, null, "")]
    [InlineData(false, 1, null, "")]
    [InlineData(false, null, 1, "")]
    [InlineData(false, null, null, "กล่อง")]
    public void Anything_keyed_is_content(bool hasProduct, int? quantity, int? price, string name)
        => Assert.True(OrderEntryForm.HasContent(hasProduct, quantity, price, name, ""));
}
