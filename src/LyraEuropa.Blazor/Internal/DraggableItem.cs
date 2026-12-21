namespace LyraEuropa.Blazor.Components;

/// <summary>
/// How <see cref="LyraKanban{TItem}"/> and <see cref="LyraSortableList{TItem}"/> name and identify the items they move:
/// the caller's functions first, then the item's text and the item itself.
/// </summary>
internal static class DraggableItem
{
    /// <summary>The name read to assistive technologies: <paramref name="label"/>, else the item's text, else empty.</summary>
    internal static string Label<TItem>(Func<TItem, string>? label, TItem item) =>
        label?.Invoke(item) ?? item?.ToString() ?? string.Empty;

    /// <summary>The identity kept across renders: <paramref name="keyOf"/>, else the item itself, else empty.</summary>
    internal static object Key<TItem>(Func<TItem, object>? keyOf, TItem item) =>
        keyOf?.Invoke(item) ?? (object?)item ?? string.Empty;
}
