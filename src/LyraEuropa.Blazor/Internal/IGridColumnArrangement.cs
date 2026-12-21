
namespace LyraEuropa.Blazor.Components;

/// <summary>The column order, visibility and frozen state of a grid as its other collaborators use them, from <see cref="GridColumnArrangement{TItem}"/>.</summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
internal interface IGridColumnArrangement<TItem>
{
    IReadOnlyList<string>? Order { get; }

    IReadOnlyDictionary<string, bool> Visibility { get; }

    IReadOnlyDictionary<string, bool> Frozen { get; }

    bool IsFrozen(LyraDataGridColumnDefinition<TItem> column);

    IReadOnlyList<LyraDataGridColumnDefinition<TItem>> Arrange(IReadOnlyList<LyraDataGridColumnDefinition<TItem>> declared);

    IReadOnlyList<LyraDataGridColumnDefinition<TItem>> Visible(IReadOnlyList<LyraDataGridColumnDefinition<TItem>> arranged);

    void Restore(IEnumerable<string>? order, IEnumerable<KeyValuePair<string, bool>>? visibility, IEnumerable<KeyValuePair<string, bool>>? frozen);

    void Reset();

    Task<bool> MoveNextToAsync(string key, string target, bool after);

    Task<bool> SetVisibleAsync(string key, bool visible);

    Task<bool> SetFrozenAsync(string key, bool frozen);
}
