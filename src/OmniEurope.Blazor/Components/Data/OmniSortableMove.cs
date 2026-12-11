namespace OmniEurope.Blazor.Components;

/// <summary>
/// Items the reader moved within an <see cref="OmniSortableList{TItem}"/>, with the mouse, a finger, a pen or the keyboard.
/// </summary>
/// <typeparam name="TItem">The type of the items.</typeparam>
/// <param name="Items">The items moved, in the order the list held them: one, or the selection it belonged to.</param>
/// <param name="Index">
/// Where they go, from 0, counted among the items left once they are taken out: 0 puts them first, the number of the other
/// items puts them last.
/// </param>
public sealed record OmniSortableMove<TItem>(IReadOnlyList<TItem> Items, int Index)
{
    /// <summary>
    /// The new order of <paramref name="items"/>: <see cref="Items"/> taken out, then put back together at <see cref="Index"/>.
    /// Items are compared with the default equality of <typeparamref name="TItem"/>.
    /// </summary>
    /// <param name="items">The list the move was made on.</param>
    /// <returns>A new list; <paramref name="items"/> is not changed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is null.</exception>
    public IReadOnlyList<TItem> ApplyTo(IReadOnlyList<TItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var moved = new HashSet<TItem>(Items);
        var others = items.Where(item => !moved.Contains(item)).ToList();
        others.InsertRange(Math.Clamp(Index, 0, others.Count), items.Where(moved.Contains));
        return others;
    }
}
