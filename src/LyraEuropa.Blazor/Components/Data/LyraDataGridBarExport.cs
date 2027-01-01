namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Whether a bar of a <see cref="LyraDataGrid{TItem}"/> carries the export buttons, and on which side:
/// <see cref="LyraDataGrid{TItem}.HeaderBarExport"/> and <see cref="LyraDataGrid{TItem}.FooterBarExport"/>.
/// With neither written, the buttons are at the end of the footer bar.
/// </summary>
public enum LyraDataGridBarExport
{
    /// <summary>The bar carries no export button.</summary>
    None,

    /// <summary>The buttons at the start of the bar (left in a left-to-right page), its content after them.</summary>
    Start,

    /// <summary>The buttons at the end of the bar (right in a left-to-right page), its content before them.</summary>
    End
}
