
namespace LyraEuropa.Blazor.Components;

/// <summary>The column filter editors as the grid's other collaborators read them, from <see cref="GridFilterEditor{TItem}"/>.</summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
internal interface IGridFilterEditor<TItem>
{
    bool HasPopovers { get; }

    string FilterSummary(LyraDataGridColumnDefinition<TItem> column);

    IReadOnlyList<string> DistinctFilterValues(LyraDataGridColumnDefinition<TItem> column);

    bool ShowsDateText(LyraDataGridColumnDefinition<TItem> column);

    bool HoldsRange(LyraDataGridColumnDefinition<TItem> column, bool inPanel);
}
