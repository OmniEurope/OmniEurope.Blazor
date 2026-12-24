
namespace LyraEuropa.Blazor.Components;

/// <summary>The rows of a grid in edit mode, entered, saved and cancelled by their key.</summary>
internal sealed class GridRowEditing<TItem>(IGridHost<TItem> grid) : IGridRowEditing<TItem>
{
    private readonly HashSet<object> _editedKeys = [];

    // The row last put in edit mode, whose editor takes the focus after the next render.
    private object? _focusKey;

    // The column whose editor takes that focus, when the entry named one (a cell trigger); otherwise the
    // script falls back to the cell last pressed, then to the first editor of the row.
    private string? _focusColumn;

    public bool IsRowEditing(TItem item) => _editedKeys.Contains(grid.ItemKey(item));

    /// <summary>Whether this row is the one whose editor takes the focus after the render (<c>data-lyra-edit-focus</c>).</summary>
    internal bool TakesFocus(TItem item) => _focusKey is not null && _focusKey.Equals(grid.ItemKey(item)) && IsRowEditing(item);

    /// <summary>Whether a row in edit mode waits for its editor to take the focus.</summary>
    public bool FocusRequested => _focusKey is not null && _editedKeys.Contains(_focusKey);

    /// <summary>The key of the column whose editor takes the focus, or null to let the script choose.</summary>
    public string? FocusColumn => _focusColumn;

    /// <summary>The focus was given (or the row has no editor): the request is spent.</summary>
    public void FocusGiven()
    {
        _focusKey = null;
        _focusColumn = null;
    }

    /// <summary>Whether a click or a key in a cell of this column puts its row in edit mode (<see cref="LyraDataGrid{TItem}.EditTrigger"/>).</summary>
    public bool TriggersFrom(LyraDataGridColumnDefinition<TItem> column) =>
        grid.EditTrigger == LyraDataGridEditTrigger.Cell && column.EditTemplate is not null;

    /// <summary>Puts a row in edit mode; in single mode the row previously edited leaves it without any callback.</summary>
    public async Task EditAsync(TItem item, string? focusColumn = null)
    {
        if (grid.EditMode == LyraDataGridRowMode.Single)
        {
            _editedKeys.Clear();
        }

        _editedKeys.Add(grid.ItemKey(item));
        _focusKey = grid.ItemKey(item);
        _focusColumn = focusColumn;
        await grid.OnRowEdit.InvokeAsync(item);
        grid.Render();
    }

    /// <summary>
    /// A cell was pressed (script) or its button activated (keyboard): the row enters edit mode, the editor of that
    /// cell taking the focus. Nothing when the grid does not edit on a cell, the column is not visible or has no
    /// edit template, the row is not on the page, or it is already being edited (the pointer then only moves the focus).
    /// </summary>
    public Task EditCellAsync(int rowIndex, string columnKey)
    {
        var column = grid.ColumnSet.FindVisible(columnKey);
        if (column is null || !TriggersFrom(column))
        {
            return Task.CompletedTask;
        }

        var row = grid.Rows.RenderRows().FirstOrDefault(candidate => candidate.HasItem && candidate.Index == rowIndex);
        return row is null || IsRowEditing(row.Item) ? Task.CompletedTask : EditAsync(row.Item, column.Key);
    }

    internal async Task UpdateAsync(TItem item)
    {
        _editedKeys.Remove(grid.ItemKey(item));
        await grid.OnRowUpdate.InvokeAsync(item);
        grid.FilterEditor.ForgetValues();
        grid.Render();
    }

    internal async Task CancelAsync(TItem item)
    {
        _editedKeys.Remove(grid.ItemKey(item));
        await grid.OnRowEditCancel.InvokeAsync(item);
        grid.FilterEditor.ForgetValues();
        grid.Render();
    }
}
