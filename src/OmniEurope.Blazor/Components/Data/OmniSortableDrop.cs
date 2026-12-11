namespace OmniEurope.Blazor.Components;

/// <summary>Items the reader dropped from an <see cref="OmniSortableList{TItem}"/> on an <see cref="OmniDropZone"/>.</summary>
/// <typeparam name="TItem">The type of the items.</typeparam>
/// <param name="Items">The items dropped, in the order the list held them: one, or the selection it belonged to.</param>
/// <param name="Zone">The <see cref="OmniDropZone.Key"/> of the zone they were dropped on.</param>
public sealed record OmniSortableDrop<TItem>(IReadOnlyList<TItem> Items, string Zone);
