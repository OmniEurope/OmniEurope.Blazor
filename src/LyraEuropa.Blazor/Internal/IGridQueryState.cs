
namespace LyraEuropa.Blazor.Components;

/// <summary>The sorts and filters of a grid as its other collaborators use them, from <see cref="GridQueryState{TItem}"/>.</summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
internal interface IGridQueryState<TItem>
{
    IReadOnlyDictionary<string, GridColumnFilter> Filters { get; }

    IReadOnlyList<LyraDataGridSort> Sorts { get; }

    bool HasActiveFilter();

    bool HasActiveFilter(LyraDataGridColumnDefinition<TItem> column);

    bool ApplyInitialSort(LyraDataGridColumnDefinition<TItem> column);

    bool ApplyDefaultFilter(LyraDataGridColumnDefinition<TItem> column);

    void Restore(IEnumerable<KeyValuePair<string, GridColumnFilter>> filters, IEnumerable<LyraDataGridSort> sorts);

    void ResetToDeclared();

    void Forget(string key);

    bool IsSortable(LyraDataGridColumnDefinition<TItem> column);

    LyraIconName? SortIcon(LyraDataGridColumnDefinition<TItem> column);

    bool IsColumnActive(LyraDataGridColumnDefinition<TItem> column);

    GridColumnFilter DraftOf(LyraDataGridColumnDefinition<TItem> column);

    void Stage(LyraDataGridColumnDefinition<TItem> column, GridColumnFilter filter);

    void Commit(LyraDataGridColumnDefinition<TItem> column);

    void Clear(LyraDataGridColumnDefinition<TItem> column);

    IReadOnlyList<LyraDataGridSort> CurrentSorts();

    IReadOnlyList<LyraDataGridFilter> CurrentFilters();
}
