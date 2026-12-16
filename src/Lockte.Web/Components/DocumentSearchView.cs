namespace Lockte.Web.Components;

/// <summary>What <see cref="DocumentSearch{TItem}"/> lists: the items and the text searched (null when showing all), to highlight it.</summary>
public sealed record DocumentSearchView<TItem>(IReadOnlyList<TItem> Items, string? Term);
