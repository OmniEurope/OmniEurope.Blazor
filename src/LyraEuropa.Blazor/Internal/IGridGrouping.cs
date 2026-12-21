
namespace LyraEuropa.Blazor.Components;

/// <summary>The grouping of a grid as its other collaborators use it, from <see cref="GridGrouping{TItem}"/>.</summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
internal interface IGridGrouping<TItem>
{
    IReadOnlyList<LyraDataGridGroup> ActiveGroups { get; }

    IReadOnlyList<LyraDataGridGroup>? ChosenGroups { get; }

    bool Restore(IReadOnlyList<LyraDataGridGroup>? groups);

    IReadOnlyList<GridRenderRow<TItem>> GroupedRows(IReadOnlyList<LyraDataGridGroup> groups, IReadOnlyList<TItem> items);
}
