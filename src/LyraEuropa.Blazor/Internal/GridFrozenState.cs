namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The detachment of a grid's frozen columns (docs/data-components.md): offered once rows pass under them,
/// chosen by the reader, kept until the reader freezes them again (across the return to the start of the
/// table, and with the grid's saved state across visits), and the control stays shown while they are
/// detached, so freezing them again is always one press away.
/// </summary>
internal sealed class GridFrozenState<TItem>(IGridHost<TItem> grid) : IGridFrozenState
{
    private bool _horizontallyScrolled;
    private bool _frozenDetached;

    public bool HorizontallyScrolled => _horizontallyScrolled;

    /// <summary>
    /// The control is offered while frozen columns have rows passing under them, and kept while they are
    /// detached, to freeze them again.
    /// </summary>
    internal bool ShowsFrozenToggle => grid.ColumnSet.HasFrozenColumns && (_horizontallyScrolled || _frozenDetached);

    /// <summary>Whether the frozen columns currently scroll with the rest of the row.</summary>
    public bool FrozenDetached => grid.ColumnSet.HasFrozenColumns && _frozenDetached;

    /// <summary>Columns that stop being frozen end a detachment, so freezing one again starts frozen.</summary>
    public void EndDetachmentWithoutFrozenColumns()
    {
        if (!grid.ColumnSet.HasFrozenColumns)
        {
            _frozenDetached = false;
        }
    }

    /// <summary>The viewport left or reached its horizontal start; a detachment stays as the reader chose it.</summary>
    public void ApplyHorizontalScroll(bool scrolled) => _horizontallyScrolled = scrolled;

    /// <summary>The detachment of a saved state, or none after a reset of the layout.</summary>
    public void RestoreDetached(bool detached) => _frozenDetached = detached;

    /// <summary>
    /// Detaches the frozen columns, or freezes them again, then saves the grid's state. The control is
    /// hidden at the start of a table whose columns are frozen, so a press there does nothing.
    /// </summary>
    internal async Task ToggleFrozenDetachedAsync()
    {
        if (!ShowsFrozenToggle)
        {
            return;
        }

        _frozenDetached = !_frozenDetached;
        await grid.Persistence.SaveAsync();
    }

    /// <summary>The script reports the viewport leaving or reaching its horizontal start.</summary>
    internal Task HorizontalScrollChangedAsync(bool scrolled)
    {
        if (scrolled != _horizontallyScrolled)
        {
            ApplyHorizontalScroll(scrolled);
            grid.Render();
        }

        return Task.CompletedTask;
    }
}
