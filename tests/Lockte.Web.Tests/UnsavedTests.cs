using Lockte.Web.Components;

namespace Lockte.Web.Tests;

public class UnsavedTests
{
    private sealed class Form { public string? Name { get; set; } public List<int> Lines { get; } = []; }

    [Fact]
    public void Dirty_only_when_the_form_on_screen_differs_from_what_was_marked()
    {
        Form? form = new() { Name = "a" };
        var changes = new Unsaved(() => form);
        Assert.False(changes.Dirty); // nothing loaded yet

        changes.Mark();
        Assert.False(changes.Dirty);

        form.Lines.Add(1);
        Assert.True(changes.Dirty);
        changes.Mark();
        Assert.False(changes.Dirty);

        form.Name = "b";
        Assert.True(changes.Dirty);
        form.Name = "a";
        Assert.False(changes.Dirty); // typed back

        form.Name = "b";
        changes.Clear();
        Assert.False(changes.Dirty);

        changes.Mark();
        form = null; // the form was closed
        Assert.False(changes.Dirty);
    }
}
