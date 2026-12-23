
namespace LyraEuropa.Blazor.Components;

/// <summary>The classes a grid's markup puts on its root, viewport, rows, cells and controls.</summary>
internal sealed class GridCssClasses<TItem>(IGridHost<TItem> grid) : IGridCssClasses
{
    internal string LoadingBarClass(bool finishing) => CssClassBuilder.Combine([
        "lyra-loading-bar",
        grid.LoadingBarMode == LyraLoadingBarMode.Continuous ? "lyra-loading-bar--continuous" : "lyra-loading-bar--sweep",
        finishing ? "lyra-loading-bar--done" : "lyra-loading-bar--active",
        "lyra-data-grid__loading-bar"
    ]);

    /// <summary>The root classes, followed by the host's <c>Class</c>.</summary>
    internal string GridClass() => CssClassBuilder.Combine([
        "lyra-data-grid",
        grid.Script.Veiled ? "lyra-data-grid--preparing" : null,
        grid.FillAvailableHeight ? "lyra-data-grid--fill" : null,
        grid.HighlightRowOnHover ? "lyra-data-grid--row-hover" : null,
        grid.HighlightColumnOnHover ? "lyra-data-grid--column-hover" : null,
        grid.AllowAlternatingRows ? "lyra-data-grid--striped" : null,
        grid.View.Virtualized ? "lyra-data-grid--virtual" : null,
        grid.Responsive ? "lyra-data-grid--responsive" : null,
        grid.Virtual.RowsAreFixed ? "lyra-data-grid--fixed-row-height" : null,
        grid.HeaderWrap == LyraDataGridHeaderWrap.Truncate ? "lyra-data-grid--header-truncate" : null,
        grid.SizesToContent ? "lyra-data-grid--sizing-content" : null,
        grid.ColumnSet.HasFrozenColumns ? "lyra-data-grid--has-frozen" : null,
        grid.FrozenState.FrozenDetached ? "lyra-data-grid--frozen-detached" : null,
        grid.GridLines == LyraDataGridLines.Horizontal ? null : $"lyra-data-grid--lines-{grid.GridLines.ToString().ToLowerInvariant()}",
        grid.Class]);

    /// <summary>
    /// The size of the bars' buttons (export, cancel, column chooser): the one the host set through
    /// <c>BarButtonSize</c>, else small, then made more compact still by the stylesheet.
    /// </summary>
    public LyraControlSize BarButtonSize => grid.BarButtonSize ?? LyraControlSize.Small;

    // The compact modifier carries the stylesheet's reduction: a size the host chose is a button's own size.
    internal string ExportButtonClass => grid.BarButtonSize is null
        ? "lyra-data-grid__export-button lyra-data-grid__bar-button--compact"
        : "lyra-data-grid__export-button";

    // The copy button of a short export: the look of the export buttons, its own class (it is no format).
    internal string ExportCopyClass => grid.BarButtonSize is null
        ? "lyra-data-grid__export-copy lyra-data-grid__bar-button--compact"
        : "lyra-data-grid__export-copy";

    public string ChooserToggleClass => grid.BarButtonSize is null
        ? "lyra-data-grid__chooser-toggle lyra-data-grid__bar-button--compact"
        : "lyra-data-grid__chooser-toggle";

    internal string ViewportClass() => CssClassBuilder.Combine([
        "lyra-data-grid__viewport",
        grid.View.Virtualized ? "lyra-data-grid__viewport--virtual" : null,
        grid.FillAvailableHeight ? "lyra-data-grid__viewport--fill" : null,
        grid.Height is null ? null : "lyra-data-grid__viewport--sized",
        grid.LayoutInterop.EffectiveMaxHeight is null ? null : "lyra-data-grid__viewport--capped"
    ]);

    // Content sizing only: a column measured to its content keeps its header and cells on one line, a column
    // that asked to wrap is the exception; a Truncate column keeps the ellipsis the default sizing gives it.
    private string? SizingClass(LyraDataGridColumnDefinition<TItem> column) => !grid.SizesToContent || column.Truncate
        ? null
        : column.Wrap ? "lyra-data-grid__column--wrap" : "lyra-data-grid__column--fit";

    // A numeric column left at the default alignment takes the end, in figures of one width, so its
    // values compare at a glance; an alignment the consumer set (Center, End) is kept as is. A column
    // with its own Template is not the bare figure any more (a link, a label, buttons laid out from
    // the start), so it keeps the start: aligning only its header at the end split the two apart.
    private static bool IsNumericCell(LyraDataGridColumnDefinition<TItem> column) =>
        column.Numeric && column.Template is null && IsStart(column.TextAlign);

    // Text has no cross axis to fill: Stretch reads as Start.
    private static bool IsStart(LyraAlignment alignment) => alignment is LyraAlignment.Start or LyraAlignment.Stretch;

    // The header follows HeaderAlign, the start by default, never the cells: every title of the grid starts on
    // the same side, an end-aligned figure column included (a client rule: everything at the start).
    private static string AlignmentClass(LyraDataGridColumnDefinition<TItem> column, bool header)
    {
        if (header)
        {
            var alignment = column.HeaderAlign ?? LyraAlignment.Start;
            return $"lyra-data-grid__column--align-{(IsStart(alignment) ? "start" : alignment.ToString().ToLowerInvariant())}";
        }

        return IsNumericCell(column)
            ? "lyra-data-grid__column--align-end lyra-data-grid__cell--numeric"
            : $"lyra-data-grid__column--align-{(IsStart(column.TextAlign) ? "start" : column.TextAlign.ToString().ToLowerInvariant())}";
    }

    internal string ColumnClass(LyraDataGridColumnDefinition<TItem> column, bool header) => CssClassBuilder.Combine([
        AlignmentClass(column, header),
        grid.Arrangement.IsFrozen(column) ? "lyra-data-grid__column--frozen" : null,
        SizingClass(column),
        grid.HighlightActiveColumn && grid.Query.IsColumnActive(column) ? "lyra-data-grid__column--active" : null,
        header && grid.Query.IsSortable(column) ? "lyra-data-grid__column--sortable" : null,
        grid.HighlightColumnOnHover && !column.HighlightOnHover ? "lyra-data-grid__column--no-hover" : null,
        header ? column.HeaderClass : column.Class
    ]);

    /// <summary>
    /// A body cell that shows the column's text (no template, or a row in edit without an edit
    /// template) keeps to one line and ends in an ellipsis instead of spilling into the next column.
    /// A templated cell stays unclipped, so its badges, buttons, menus and edit inputs keep their
    /// focus rings and popups; a column opts its template in through
    /// <c>Class="lyra-data-grid__cell--text"</c>. A cell that puts its row in edit mode on a click
    /// (<c>EditTrigger</c> Cell) is marked for the script and the stylesheet.
    /// </summary>
    internal string BodyCellClass(LyraDataGridColumnDefinition<TItem> column, bool editing) => CssClassBuilder.Combine([
        ColumnClass(column, false),
        column.Template is null && !(editing && column.EditTemplate is not null) ? "lyra-data-grid__cell--text" : null,
        !editing && grid.Editing.TriggersFrom(column) ? "lyra-data-grid__cell--edit-trigger" : null
    ]);

    // Drawn for a row that holds its item only: a row still loading has its own placeholder markup.
    internal string RowClass(GridRenderRow<TItem> row) => CssClassBuilder.Combine([
        "lyra-data-grid__row",
        grid.Selection.IsSelected(grid.ItemKey(row.Item)) ? "lyra-data-grid__row--selected" : null,
        grid.Highlight.IsNewRow(row.Item) ? "lyra-data-grid__row--new" : null,
        grid.Editing.IsRowEditing(row.Item) ? "lyra-data-grid__row--editing" : null,
        grid.AllowAlternatingRows && row.Index % 2 == 1 ? "lyra-data-grid__row--alternate" : null,
        grid.Selection.RowsAreInteractive && row.Selectable ? "lyra-data-grid__row--interactive" : null,
        row.Class
    ]);

    /// <summary>
    /// Secondary header affordances stay hidden until the header is hovered or focused, unless the
    /// affordance is currently active, in which case it remains visible so the column's state can be
    /// read without pointing at it.
    /// </summary>
    internal string HeaderActionClass(string baseClass, bool active) => CssClassBuilder.Combine([
        "lyra-data-grid__icon-button",
        baseClass,
        "lyra-data-grid__header-action",
        active ? "lyra-data-grid__header-action--active" : null
    ]);

    /// <summary>
    /// The filter entry point is always visible: it is the column's primary control once the inline
    /// filter row has been replaced by the menu, so hiding it until hover would leave no sign that
    /// the column can be filtered at all.
    /// </summary>
    internal string FilterToggleClass(LyraDataGridColumnDefinition<TItem> column) => CssClassBuilder.Combine([
        "lyra-data-grid__filter-menu-toggle",
        grid.Query.HasActiveFilter(column) ? "lyra-data-grid__filter-menu-toggle--active" : null
    ]);

    internal string FilterCellClass(LyraDataGridColumnDefinition<TItem> column) => CssClassBuilder.Combine([
        "lyra-data-grid__filter-cell",
        grid.Arrangement.IsFrozen(column) ? "lyra-data-grid__column--frozen" : null
    ]);

    /// <summary>
    /// The expand and selection columns carry the grid's own controls. They are frozen with the
    /// data columns as soon as one of those is, since a frozen column that slides over the controls
    /// of its own row hides them.
    /// </summary>
    internal string ControlClass(string kind) => CssClassBuilder.Combine([
        "lyra-data-grid__control",
        $"lyra-data-grid__control--{kind}",
        grid.ColumnSet.HasFrozenColumns ? "lyra-data-grid__column--frozen" : null
    ]);

    /// <summary>Whether a body cell carries the tree lead: the tree column (or the first visible one) of a tree row.</summary>
    internal bool IsTreeColumn(GridRenderRow<TItem> row, LyraDataGridColumnDefinition<TItem> column) =>
        row.Tree is not null
        && (grid.TreeColumnKey is { } key && grid.ColumnSet.FindVisible(key) is not null
            ? column.Key == key
            : ReferenceEquals(column, grid.ColumnSet.VisibleColumns[0]));

    internal string ExpandButtonClass(bool expanded) => expanded
        ? "lyra-data-grid__expand lyra-data-grid__expand--open"
        : "lyra-data-grid__expand";

    internal string GroupExpandClass(bool expanded) => expanded
        ? "lyra-data-grid__icon-button lyra-data-grid__group-expand lyra-data-grid__expand--open"
        : "lyra-data-grid__icon-button lyra-data-grid__group-expand";

    /// <summary>
    /// The sort indicator keeps its slot at all times so the header does not reflow when a column
    /// gains or loses its sort; only its visibility changes.
    /// </summary>
    internal string SortIconClass(LyraDataGridColumnDefinition<TItem> column) => CssClassBuilder.Combine([
        "lyra-data-grid__sort-icon",
        grid.Query.SortIcon(column) is null ? "lyra-data-grid__sort-icon--idle" : null
    ]);
}
