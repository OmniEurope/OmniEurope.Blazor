namespace LyraEuropa.Blazor.Components;

/// <summary>How an <see cref="LyraDataGrid{TItem}"/> presents more rows than fit on screen.</summary>
public enum LyraDataGridScrollMode
{
    /// <summary><see cref="LyraDataGrid{TItem}.PageSize"/> rows at a time, with a pager. The default.</summary>
    Paged,

    /// <summary>
    /// Only the rows the viewport can show are rendered, under a continuous scrollbar over the whole
    /// row count; no pager.
    /// </summary>
    Virtual,

    /// <summary>Every row rendered at once, without pager or virtualization.</summary>
    All
}
