namespace LyraEuropa.Blazor.Components;

/// <summary>Where the widths of an <see cref="LyraDataGrid{TItem}"/>'s columns come from.</summary>
public enum LyraDataGridColumnSizing
{
    /// <summary>
    /// The columns' declaration decides: a <see cref="LyraDataGridColumn{TItem}.Width"/> is the width,
    /// <see cref="LyraDataGridColumn{TItem}.MinWidth"/> a floor, and a column without a width sizes itself
    /// to its longest cell and shares the rest. The default.
    /// </summary>
    Declared,

    /// <summary>
    /// The content decides: each column takes the width of its widest content (its header on one line with
    /// its icons included), the room left goes to the columns marked <see cref="LyraDataGridColumn{TItem}.Grow"/>
    /// (or is shared out), and a narrower grid scrolls sideways instead of cutting anything.
    /// <see cref="LyraDataGridColumn{TItem}.Width"/> is ignored.
    /// </summary>
    Content
}
