
namespace LyraEuropa.Blazor.Components;

/// <summary>The columns of a grid as its other collaborators read them, from <see cref="GridColumnSet{TItem}"/>.</summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
internal interface IGridColumnSet<TItem>
{
    IReadOnlyList<LyraDataGridColumnDefinition<TItem>> Declared { get; }

    IReadOnlyList<LyraDataGridColumnDefinition<TItem>> EffectiveColumns { get; }

    IReadOnlyList<LyraDataGridColumnDefinition<TItem>> VisibleColumns { get; }

    bool HasEditing { get; }

    bool ShowDetailColumn { get; }

    bool HasFrozenColumns { get; }

    bool HasGroupFooter { get; }

    LyraDataGridColumnDefinition<TItem>? Find(string key);

    LyraDataGridColumnDefinition<TItem>? FindVisible(string key);
}
