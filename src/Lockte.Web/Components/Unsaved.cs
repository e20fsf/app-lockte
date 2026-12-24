using System.Text.Json;

namespace Lockte.Web.Components;

/// <summary>
/// Whether what a form shows differs from what was loaded into it: <see cref="Mark"/> after filling the form,
/// <see cref="Dirty"/> before it is thrown away (another record, or <see cref="LeaveGuard"/>).
/// </summary>
internal sealed class Unsaved(Func<object?> state)
{
    private string? marked;

    public void Mark() => marked = Now();

    public void Clear() => marked = null;

    /// <summary>False while the form is not on screen (<c>state</c> gives null).</summary>
    public bool Dirty => marked is not null && state() is { } now && JsonSerializer.Serialize(now) != marked;

    private string Now() => JsonSerializer.Serialize(state());
}
