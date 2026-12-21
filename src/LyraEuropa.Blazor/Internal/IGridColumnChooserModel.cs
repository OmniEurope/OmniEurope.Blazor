using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What the markup of the column chooser (<see cref="GridColumnChooserView{TItem}"/>) reads and calls on the
/// chooser (<see cref="GridColumnChooser{TItem}"/>) that owns it.
/// </summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
internal interface IGridColumnChooserModel<TItem>
{
    ElementReference List { get; set; }

    IReadOnlyList<LyraDataGridColumnDefinition<TItem>> Entries { get; }

    bool IsVisible(LyraDataGridColumnDefinition<TItem> column);

    bool CanToggle(LyraDataGridColumnDefinition<TItem> column);

    bool CanMove(LyraDataGridColumnDefinition<TItem> column, int step);

    Task ToggleAsync(LyraDataGridColumnDefinition<TItem> column, bool visible);

    Task MoveAsync(LyraDataGridColumnDefinition<TItem> column, int step);

    bool IsFrozen(LyraDataGridColumnDefinition<TItem> column);

    Task FreezeAsync(LyraDataGridColumnDefinition<TItem> column, bool frozen);

    Task ResetAsync();
}
