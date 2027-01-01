using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A data table: paging, virtual scroll, sorting, column filters, grouping, selection, detail rows,
/// inline editing, resizable and frozen columns, from <see cref="Items"/> held in memory or a remote
/// <see cref="Load"/>. Columns are declared with <see cref="LyraDataGridColumn{TItem}"/> in <see cref="Columns"/>.
/// Its texts come from the library resources; a host rewords them through <c>AddLyraEuropaTextOverrides</c>.
/// </summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
public partial class LyraDataGrid<TItem> : IGridHost<TItem>
{
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
    private readonly string _generatedId = $"lyra-grid-{Guid.NewGuid():N}";
    private LyraDataGridContext<TItem> _context = default!;
    private ElementReference _viewport;
    private bool _disposeRequested;
    private bool _contentSizingFailed;

    /// <summary>Creates the grid and the internal collaborators that hold its state and behaviour.</summary>
    public LyraDataGrid()
    {
        ColumnSet = new(this);
        Arrangement = new(this);
        Query = new(this);
        FilterEditor = new(this);
        FilterControls = new(this);
        View = new(this);
        Virtual = new(this);
        Rows = new(this);
        Grouping = new(this);
        Selection = new(this);
        RowFocus = new(this);
        Expansion = new(this);
        Editing = new(this);
        Paging = new(this);
        ColumnLayout = new(this);
        LayoutInterop = new(this);
        Script = new(this);
        FrozenState = new(this);
        Highlight = new(this);
        Persistence = new(this);
        Classes = new(this);
        Export = new(this);
        Aggregates = new(this);
        Tree = new(this);
        Chooser = new(this);
    }

    internal GridColumnSet<TItem> ColumnSet { get; }
    internal GridColumnArrangement<TItem> Arrangement { get; }
    internal GridQueryState<TItem> Query { get; }
    internal GridFilterEditor<TItem> FilterEditor { get; }
    internal GridFilterControls<TItem> FilterControls { get; }
    internal GridDataView<TItem> View { get; }
    internal GridVirtualViewport<TItem> Virtual { get; }
    internal GridRowBuilder<TItem> Rows { get; }
    internal GridGrouping<TItem> Grouping { get; }
    internal GridSelection<TItem> Selection { get; }
    internal GridRowFocus<TItem> RowFocus { get; }
    internal GridExpansion<TItem> Expansion { get; }
    internal GridRowEditing<TItem> Editing { get; }
    internal GridPaging<TItem> Paging { get; }
    internal GridColumnLayout<TItem> ColumnLayout { get; }
    internal GridLayoutInterop<TItem> LayoutInterop { get; }
    internal GridScriptBridge<TItem> Script { get; }
    internal GridFrozenState<TItem> FrozenState { get; }
    internal GridNewRowHighlight<TItem> Highlight { get; }
    internal GridStatePersistence<TItem> Persistence { get; }
    internal GridCssClasses<TItem> Classes { get; }
    internal GridExport<TItem> Export { get; }
    internal GridAggregates<TItem> Aggregates { get; }
    internal GridTree<TItem> Tree { get; }
    internal GridColumnChooser<TItem> Chooser { get; }

    // The collaborators see each other through their role interfaces only (see IGridHost).
    IGridColumnSet<TItem> IGridHost<TItem>.ColumnSet => ColumnSet;
    IGridColumnArrangement<TItem> IGridHost<TItem>.Arrangement => Arrangement;
    IGridQueryState<TItem> IGridHost<TItem>.Query => Query;
    IGridFilterEditor<TItem> IGridHost<TItem>.FilterEditor => FilterEditor;
    IGridDataView<TItem> IGridHost<TItem>.View => View;
    IGridVirtualViewport IGridHost<TItem>.Virtual => Virtual;
    IGridRowBuilder<TItem> IGridHost<TItem>.Rows => Rows;
    IGridGrouping<TItem> IGridHost<TItem>.Grouping => Grouping;
    IGridSelection IGridHost<TItem>.Selection => Selection;
    IGridExpansion IGridHost<TItem>.Expansion => Expansion;
    IGridRowEditing<TItem> IGridHost<TItem>.Editing => Editing;
    IGridPaging IGridHost<TItem>.Paging => Paging;
    IGridColumnLayout<TItem> IGridHost<TItem>.ColumnLayout => ColumnLayout;
    IGridLayoutInterop IGridHost<TItem>.LayoutInterop => LayoutInterop;
    IGridScriptBridge IGridHost<TItem>.Script => Script;
    IGridFrozenState IGridHost<TItem>.FrozenState => FrozenState;
    IGridNewRowHighlight<TItem> IGridHost<TItem>.Highlight => Highlight;
    IGridStatePersistence IGridHost<TItem>.Persistence => Persistence;
    IGridCssClasses IGridHost<TItem>.Classes => Classes;
    IGridTree<TItem> IGridHost<TItem>.Tree => Tree;
    IGridColumnChooser IGridHost<TItem>.Chooser => Chooser;
    IJSRuntime IGridHost<TItem>.JavaScript => JavaScript;
    LyraPreferences IGridHost<TItem>.Preferences => Preferences;
    IServiceProvider IGridHost<TItem>.Services => Services;

    // Every Blazor host registers logging; a container built by hand may not, and the grid then logs nothing.
    ILogger IGridHost<TItem>.Logger => Services.GetService<ILogger<LyraDataGrid<TItem>>>() ?? (ILogger)NullLogger.Instance;

    [Inject]
    internal IJSRuntime JavaScript { get; set; } = default!;

    // AddLyraEuropaBlazor always registers it, and an [Inject] property the container cannot fill fails
    // the component's activation: it is never null here.
    [Inject]
    internal LyraPreferences Preferences { get; set; } = default!;

    [Inject]
    internal IServiceProvider Services { get; set; } = default!;

    /// <summary>
    /// The rows the grid holds and pages, sorts, filters and groups itself. Ignored when
    /// <see cref="Load"/> is set.
    /// </summary>
    [Parameter]
    public IReadOnlyList<TItem> Items { get; set; } = Array.Empty<TItem>();

    /// <summary>
    /// Remote data: called with the page, the sorts, the filters and a cancellation token each time the
    /// grid needs rows (first render, page change, sort, filter, or a block while virtualizing). A newer
    /// request cancels the previous one; a virtual grid also cancels the blocks that left the viewport
    /// (their token is signalled and their answer dropped) and asks the blocks of its window one after
    /// the other, so a host should honour the token to spare its backend during a fast scroll. A failure
    /// is shown in the grid (<see cref="ErrorContent"/>) with a retry action and reported through
    /// <see cref="OnLoadError"/>.
    /// </summary>
    [Parameter]
    public Func<LyraDataGridLoadRequest, Task<LyraDataGridResult<TItem>>>? Load { get; set; }

    /// <summary>The <see cref="LyraDataGridColumn{TItem}"/> declarations. Without any, a single column shows each item as text.</summary>
    [Parameter]
    public RenderFragment? Columns { get; set; }

    /// <summary>Visible caption of the table, which is also its accessible name.</summary>
    [Parameter]
    public string? Caption { get; set; }

    // ---- paging -----------------------------------------------------------------------------

    /// <summary>
    /// The page shown, from 1. The grid keeps its own page and reports every change through
    /// <see cref="PageChanged"/>; a new value from the host moves it.
    /// </summary>
    [Parameter]
    public int Page { get; set; } = 1;

    /// <summary>Raised with the new page when the reader, a sort, a filter or a shrinking row set changes it.</summary>
    [Parameter]
    public EventCallback<int> PageChanged { get; set; }

    /// <summary>
    /// Rows per page, 20 by default; also the block size of a remote virtualized grid unless
    /// <see cref="VirtualBlockSize"/> is set. The grid keeps its own value and reports a change picked in
    /// the pager through <see cref="PageSizeChanged"/>.
    /// </summary>
    [Parameter]
    public int PageSize { get; set; } = 20;

    /// <summary>Raised with the page size the reader picked in the pager.</summary>
    [Parameter]
    public EventCallback<int> PageSizeChanged { get; set; }

    /// <summary>Page sizes offered in the pager. Empty, the default, hides the selector.</summary>
    [Parameter]
    public IReadOnlyList<int> PageSizeOptions { get; set; } = Array.Empty<int>();

    /// <summary>
    /// How rows beyond the screen are reached: pages with a pager (<see cref="LyraDataGridScrollMode.Paged"/>,
    /// the default), a virtualized continuous scroll (<see cref="LyraDataGridScrollMode.Virtual"/>), or
    /// every row rendered at once (<see cref="LyraDataGridScrollMode.All"/>).
    /// </summary>
    [Parameter]
    public LyraDataGridScrollMode ScrollMode { get; set; } = LyraDataGridScrollMode.Paged;

    /// <summary>Where the pager goes: under the table (the default), above it, or both.</summary>
    [Parameter]
    public LyraDataGridPlacement PagerPlacement { get; set; } = LyraDataGridPlacement.Bottom;

    /// <summary>How the pager's controls are aligned along its row; the start by default.</summary>
    [Parameter]
    public LyraJustification PagerJustify { get; set; } = LyraJustification.Start;

    /// <summary>Shows the localized "first to last of total" line under the table, announced politely.</summary>
    [Parameter]
    public bool ShowPagingSummary { get; set; }

    /// <summary>Numbered page buttons rendered around the current page. Zero keeps the compact status.</summary>
    [Parameter]
    public int NumericPageCount { get; set; }

    /// <summary>
    /// Keep the pager on screen even when everything fits on one page. Without it the grid grows
    /// and shrinks by the height of the pager as rows are filtered, which moves the content under
    /// the pointer.
    /// </summary>
    [Parameter]
    public bool AlwaysShowPager { get; set; }

    /// <summary>Total row count when the host already knows it, for instance from a count query.</summary>
    [Parameter]
    public int? Count { get; set; }

    // ---- selection --------------------------------------------------------------------------

    /// <summary>Whether rows can be selected, one or several, with a checkbox column. None by default.</summary>
    [Parameter]
    public LyraDataGridSelectionMode SelectionMode { get; set; }

    /// <summary>
    /// A stable identity for a row, used by selection, expansion, editing and the new-row highlight. Null
    /// uses the item itself, which then must compare by value (a record) for the selection to survive a
    /// reload that hands new instances.
    /// With it, what the reader has open or focused in a row stays with its item when rows come in, go or
    /// change order. Give it to any grid whose rows change while they are read and hold a menu or a button:
    /// without it a row keeps its place, and an open menu then acts on the item that took that place.
    /// </summary>
    [Parameter]
    public Func<TItem, object>? KeyOf { get; set; }

    /// <summary>
    /// How long a row brought in by <see cref="RefreshAsync"/> reads as new (bold), for live data;
    /// null, the default, marks nothing. Rows are told apart by <see cref="KeyOf"/>, so without it
    /// nothing is marked either.
    /// </summary>
    [Parameter]
    public TimeSpan? NewRowHighlight { get; set; }

    /// <summary>
    /// The selected rows (<c>@bind-Value</c>), matched to the rows on screen through <see cref="KeyOf"/>.
    /// The grid keeps its own selection and reports each change through <see cref="ValueChanged"/>; a new
    /// list from the host replaces it. A change keeps the selected rows of other pages.
    /// </summary>
    [Parameter]
    public IReadOnlyList<TItem> Value { get; set; } = Array.Empty<TItem>();

    /// <summary>Raised with the selected rows each time the selection changes.</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<TItem>> ValueChanged { get; set; }

    /// <summary>A click (or Enter, Space) on a row also toggles its selection, when <see cref="SelectionMode"/> allows one.</summary>
    [Parameter]
    public bool AllowRowSelectOnRowClick { get; set; }

    /// <summary>
    /// Raised by a click on a data row, or Enter or Space on a focused one, with the row's item and index
    /// and the modifier keys held (Ctrl, Shift...), so a host can select with Ctrl or Shift and act on a
    /// plain click. Activated from the keyboard, a row reports no modifier and no pointer position. Set,
    /// rows become focusable and interactive.
    /// </summary>
    [Parameter]
    public EventCallback<LyraDataGridRowMouseEventArgs<TItem>> OnRowClick { get; set; }

    /// <summary>Raised by a double click on a data row, with the row's item, index and modifier keys.</summary>
    [Parameter]
    public EventCallback<LyraDataGridRowMouseEventArgs<TItem>> OnRowDoubleClick { get; set; }

    /// <summary>
    /// Raised by a right-click on a data row; the browser menu is then not shown there. The event still
    /// bubbles, so an enclosing context menu opens at the pointer. Unset, rows keep the browser menu.
    /// </summary>
    [Parameter]
    public EventCallback<LyraDataGridRowMouseEventArgs<TItem>> OnRowContextMenu { get; set; }

    /// <summary>
    /// Raised by a click on a data cell, with the row's item and index, the cell's column (key, title,
    /// property, index), the value it reads, the modifier keys and the pointer position. The row's own
    /// <see cref="OnRowClick"/> is still raised after it. A pointer event only: the keyboard activates
    /// rows, not cells. Not raised in the control columns nor in a row being edited.
    /// </summary>
    [Parameter]
    public EventCallback<LyraDataGridCellMouseEventArgs<TItem>> OnCellClick { get; set; }

    /// <summary>
    /// Raised by a double click on a data cell, with the same details as <see cref="OnCellClick"/>, for a
    /// drill-down on the figure under the pointer; <see cref="OnRowDoubleClick"/> is still raised after it.
    /// A pointer event only: give keyboard readers another way to the same action (a row click, a button).
    /// </summary>
    [Parameter]
    public EventCallback<LyraDataGridCellMouseEventArgs<TItem>> OnCellDoubleClick { get; set; }

    /// <summary>Called for every rendered row so the host can add a class or veto its controls.</summary>
    [Parameter]
    public Action<LyraDataGridRowRenderArgs<TItem>>? RowRender { get; set; }

    // ---- editing ----------------------------------------------------------------------------

    /// <summary>Whether editing a row closes the row already being edited (the default) or several rows can be edited at once.</summary>
    [Parameter]
    public LyraDataGridRowMode EditMode { get; set; } = LyraDataGridRowMode.Single;

    /// <summary>
    /// What puts a row in edit mode: <see cref="LyraDataGridEditTrigger.Action"/> (the default) leaves it to the
    /// edit button and <see cref="EditRowAsync"/>; <see cref="LyraDataGridEditTrigger.Cell"/> adds a single click
    /// anywhere in a cell whose column has a <see cref="LyraDataGridColumn{TItem}.EditTemplate"/>, which opens the
    /// row the same way and gives the focus to the field of that cell. A control inside the cell (button, link,
    /// field) keeps its click. Each such cell also holds a button named after its column, so the keyboard
    /// reaches it and Enter or Space starts the edit. Saving and cancelling stay with the edit column
    /// (<see cref="ShowEditColumn"/>), whose buttons Enter and Escape press.
    /// </summary>
    [Parameter]
    public LyraDataGridEditTrigger EditTrigger { get; set; } = LyraDataGridEditTrigger.Action;

    /// <summary>Raised when a row enters edit mode, from its edit button or <see cref="EditRowAsync"/>.</summary>
    [Parameter]
    public EventCallback<TItem> OnRowEdit { get; set; }

    /// <summary>
    /// Raised when a row in edit mode is saved, from its save button, Enter typed in one of its editors (the
    /// script presses the save button, after the field commits its value) or <see cref="UpdateRowAsync"/>.
    /// The host persists the change. Enter stays with a multi-line field, a button in the cell and an editor
    /// whose list, calendar or disclosure is open; the keys need the edit column (<see cref="ShowEditColumn"/>).
    /// </summary>
    [Parameter]
    public EventCallback<TItem> OnRowUpdate { get; set; }

    /// <summary>
    /// Raised when a row leaves edit mode without saving, from its cancel button, Escape typed in one of its
    /// editors (unless that editor has a list, calendar or disclosure open) or <see cref="CancelEditAsync"/>.
    /// </summary>
    [Parameter]
    public EventCallback<TItem> OnRowEditCancel { get; set; }

    // ---- detail rows ------------------------------------------------------------------------

    /// <summary>Content of the detail row opened under an item; set, each row gets an expand button.</summary>
    [Parameter]
    public RenderFragment<TItem>? DetailTemplate { get; set; }

    /// <summary>Keys (see <see cref="KeyOf"/>) of the rows whose detail row is open.</summary>
    [Parameter]
    public IReadOnlyList<object> ExpandedKeys { get; set; } = Array.Empty<object>();

    /// <summary>Raised with the keys of the open rows each time a row opens or closes.</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<object>> ExpandedKeysChanged { get; set; }

    /// <summary>Whether several detail rows can be open at once (the default) or opening one closes the other.</summary>
    [Parameter]
    public LyraDataGridRowMode ExpandMode { get; set; } = LyraDataGridRowMode.Multiple;

    /// <summary>Shows the column of expand buttons when <see cref="DetailTemplate"/> is set. True by default.</summary>
    [Parameter]
    public bool ShowExpandColumn { get; set; } = true;

    /// <summary>
    /// Whether the grid appends its own edit, save and cancel column as soon as a column carries a
    /// <see cref="LyraDataGridColumn{TItem}.EditTemplate"/>. Set to false when the consumer places
    /// those controls in a column of its own: otherwise every row shows a second, unlabelled set
    /// beside them, and there was no way to take it away.
    /// </summary>
    [Parameter]
    public bool ShowEditColumn { get; set; } = true;

    /// <summary>
    /// Puts a button in the expand column header that opens every expandable row on screen, or closes
    /// them. Only offered under <see cref="LyraDataGridRowMode.Multiple"/> <see cref="ExpandMode"/>.
    /// </summary>
    [Parameter]
    public bool ShowExpandAll { get; set; }

    /// <summary>Raised with the item whose detail row was opened.</summary>
    [Parameter]
    public EventCallback<TItem> OnRowExpand { get; set; }

    /// <summary>Raised with the item whose detail row was closed.</summary>
    [Parameter]
    public EventCallback<TItem> OnRowCollapse { get; set; }

    // ---- tree rows ----------------------------------------------------------------------------

    /// <summary>
    /// Turns the grid into a tree: <see cref="Items"/> are the top-level rows and this gives the children of a
    /// row (null or empty for a leaf). Each row with children gets a chevron in the tree column
    /// (<see cref="TreeColumnKey"/>) and every level an indentation; closing a row hides all its descendants.
    /// Siblings are sorted by the grid's sorts within their parent; a filter keeps the rows it matches with
    /// their ancestors and descendants, every kept row shown open while it is active. With
    /// <see cref="LyraDataGridScrollMode.Virtual"/> only the rows of the scroll window (the open nodes, flattened)
    /// are rendered; otherwise a tree grid renders all its rows. The pager and grouping do not apply, and
    /// <see cref="Load"/> is refused.
    /// Rows are identified by <see cref="KeyOf"/>.
    /// </summary>
    [Parameter]
    public Func<TItem, IReadOnlyList<TItem>?>? ChildrenOf { get; set; }

    /// <summary>Key of the column that carries the chevron and the indentation; null uses the first visible column.</summary>
    [Parameter]
    public string? TreeColumnKey { get; set; }

    /// <summary>
    /// Keys (see <see cref="KeyOf"/>) of the open tree rows (<c>@bind-TreeExpandedKeys</c>). The grid keeps its
    /// own state and reports each change through <see cref="TreeExpandedKeysChanged"/>; a new list from the host
    /// replaces it.
    /// </summary>
    [Parameter]
    public IReadOnlyList<object> TreeExpandedKeys { get; set; } = Array.Empty<object>();

    /// <summary>Raised with the keys of the open tree rows each time a row opens or closes.</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<object>> TreeExpandedKeysChanged { get; set; }

    /// <summary>
    /// Whether a tree row starts open, asked once per row the first time the grid meets it, unless
    /// <see cref="TreeExpandedKeys"/> already decided it. Null starts every row closed.
    /// </summary>
    [Parameter]
    public Func<TItem, bool>? InitiallyExpanded { get; set; }

    /// <summary>
    /// Whether the reader can close a tree row. A row for which this returns false is always open and shows
    /// no chevron: its children are always visible. Null lets every row with children be toggled.
    /// </summary>
    [Parameter]
    public Func<TItem, bool>? CanToggleTreeRow { get; set; }

    /// <summary>
    /// A click on a tree row with children (or Enter, Space on the focused row) also opens or closes it. Each
    /// click toggles, so a double click leaves the row as it was and a double click on a cell keeps its own
    /// action. Rows become focusable; Right and Left arrows open and close the focused row.
    /// </summary>
    [Parameter]
    public bool ToggleTreeOnRowClick { get; set; }

    // ---- grouping ---------------------------------------------------------------------------

    /// <summary>Lets the reader group rows by a column from its header; <see cref="Groups"/> is applied only while this is on.</summary>
    [Parameter]
    public bool AllowGrouping { get; set; }

    /// <summary>Shows the band above the table that lists the active groups, each removable.</summary>
    [Parameter]
    public bool ShowGroupPanel { get; set; }

    /// <summary>
    /// The active groups, outermost first. The grid keeps its own groups and reports every change through
    /// <see cref="GroupsChanged"/> (bind it with <c>@bind-Groups</c>); a new value from the host replaces them.
    /// </summary>
    [Parameter]
    public IReadOnlyList<LyraDataGridGroup> Groups { get; set; } = Array.Empty<LyraDataGridGroup>();

    /// <summary>Raised with the new groups when the reader adds or removes one.</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<LyraDataGridGroup>> GroupsChanged { get; set; }

    /// <summary>Whether groups start open (the default) or closed.</summary>
    [Parameter]
    public bool AllGroupsExpanded { get; set; } = true;

    /// <summary>
    /// Puts a button beside the group panel that opens every group of every level, or closes them all
    /// (only the group header rows and their footers remain). Offered while a grouping is active, with
    /// or without <see cref="ShowGroupPanel"/>; <see cref="ExpandAllGroupsAsync"/> and
    /// <see cref="CollapseAllGroupsAsync"/> do the same from code.
    /// </summary>
    [Parameter]
    public bool ShowExpandAllGroups { get; set; }

    /// <summary>
    /// Text of a group header from the group's value and its row count; null shows
    /// <c>Title : value (count)</c>.
    /// </summary>
    [Parameter]
    public Func<object?, int, string>? GroupLabel { get; set; }

    // ---- sorting and filtering ----------------------------------------------------------------

    /// <summary>Lets the reader sort by a column from its header (Shift adds a sort). True by default; a column opts out with its own <c>Sortable</c>.</summary>
    [Parameter]
    public bool AllowSorting { get; set; } = true;

    /// <summary>
    /// Gives a filter to every column that reads a value and does not set its own <c>Filterable</c>. True by
    /// default; false leaves a filter only on the columns that declare <c>Filterable="true"</c>.
    /// </summary>
    [Parameter]
    public bool Filterable { get; set; } = true;

    /// <summary>
    /// How a column filter is built: a value only (the default), an operator and a value, or two
    /// conditions joined by and/or applied with a button.
    /// </summary>
    [Parameter]
    public LyraDataGridFilterMode FilterMode { get; set; } = LyraDataGridFilterMode.Simple;

    /// <summary>
    /// Where the filter editor of each column sits. <see cref="LyraDataGridFilterPlacement.HeaderMenu"/>, the default
    /// puts it in a popover anchored to its header, in place of the inline filter row, which is then
    /// not rendered: the header stays one row. <see cref="LyraDataGridFilterPlacement.Row"/> renders that row under the
    /// header. Both hold the same editor for the current <see cref="FilterMode"/> (two conditions with apply and clear
    /// in <see cref="LyraDataGridFilterMode.Advanced"/>).
    /// </summary>
    [Parameter]
    public LyraDataGridFilterPlacement FilterPlacement { get; set; } = LyraDataGridFilterPlacement.HeaderMenu;

    /// <summary>
    /// Which editor the header filter menu holds for a date column (<see cref="LyraDataGridColumnFilterType.Date"/>),
    /// for every column that does not set its own <see cref="LyraDataGridColumn{TItem}.HeaderMenuDateFilter"/>:
    /// <see cref="LyraDataGridDateFilterEditor.Range"/>, the default, the From and To range alone;
    /// <see cref="LyraDataGridDateFilterEditor.Single"/>, the typed field alone. The inline filter row
    /// (<see cref="LyraDataGridFilterPlacement.Row"/>) always shows the typed field. Both editors read and write the
    /// same encoded value.
    /// </summary>
    [Parameter]
    public LyraDataGridDateFilterEditor HeaderMenuDateFilter { get; set; } = LyraDataGridDateFilterEditor.Range;

    /// <summary>
    /// Closes a header filter menu as soon as a value is picked in it. A click outside the menu, or
    /// the Escape key, always closes it whatever this is set to.
    /// </summary>
    [Parameter]
    public bool HideFilterMenuOnSelect { get; set; }

    /// <summary>
    /// Makes text filters tell capitals from lower case: "Paris" then no longer matches "paris".
    /// Off by default, filters ignore case. <see cref="IgnoreDiacritics"/> is independent of it.
    /// </summary>
    [Parameter]
    public bool CaseSensitiveFilters { get; set; }

    /// <summary>
    /// Compares filters with accents stripped from both sides, so a search for "epee" matches the
    /// accented spelling of the same word. A host that filters its own rows behind <see cref="Load"/>
    /// applies the same rule through <see cref="LyraDataGridFilterText.Normalize"/>.
    /// </summary>
    [Parameter]
    public bool IgnoreDiacritics { get; set; }

    // ---- presentation -------------------------------------------------------------------------

    /// <summary>Gives each column a drag handle on its trailing edge (and arrow keys on it). True by default; a column opts out with <c>Resizable</c>.</summary>
    [Parameter]
    public bool AllowColumnResize { get; set; } = true;

    /// <summary>
    /// Excel's double click on a column's trailing edge: the column takes the width of its widest
    /// content, header included, measured over every loaded row, the virtualized rows off screen
    /// included. Off by default. A column's own <c>AutoFit</c> overrides this in either direction, and
    /// the drag governed by <see cref="AllowColumnResize"/> stays separate.
    /// </summary>
    [Parameter]
    public bool AllowColumnAutoFit { get; set; }

    /// <summary>
    /// Where the column widths come from. <see cref="LyraDataGridColumnSizing.Declared"/> (the default)
    /// keeps the declared <c>Width</c> and <c>MinWidth</c>. <see cref="LyraDataGridColumnSizing.Content"/> sizes each
    /// column to its widest content, header included on one line with its sort and filter icons, measured
    /// over every loaded row as the fit to content does: a column's <c>Width</c> is ignored, its
    /// <c>MinWidth</c> stays a floor, the room left goes to the columns marked <c>Grow</c> (or is shared
    /// out), a narrower grid shrinks the columns to their content and then scrolls sideways, never cutting
    /// a value, and a column made to wrap (<c>Wrap</c>) or to be cut (<c>Truncate</c>) is the exception. A
    /// width the reader chose by dragging still wins. A host-wide default needs no option of its own: a
    /// preset (<c>AddLyraEuropaPreset</c>) can set this parameter.
    /// </summary>
    [Parameter]
    public LyraDataGridColumnSizing ColumnSizing { get; set; }

    internal bool SizesToContent => ColumnSizing == LyraDataGridColumnSizing.Content;

    /// <summary>
    /// Raised with the column key and its new CSS width once a resize ends: a drag, a fit to content or
    /// an arrow key on the handle.
    /// </summary>
    [Parameter]
    public EventCallback<LyraDataGridColumnWidthChange> OnColumnResize { get; set; }

    /// <summary>
    /// Lets the reader change the order of the columns: by dragging a header onto another one (a line marks
    /// where it lands), and from the keyboard through the column chooser of the header bar, whose arrows
    /// move a column to the left or to the right. Frozen columns move among the frozen ones only, the
    /// others among the others. The order is kept with the state (<see cref="StateKey"/>) and reported
    /// through <see cref="OnColumnReorder"/>. Off by default.
    /// </summary>
    [Parameter]
    public bool AllowColumnReorder { get; set; }

    /// <summary>
    /// Puts a column chooser in the header bar (shown for it even when <see cref="ShowHeaderBar"/> is off):
    /// a box per column shows or hides it, at least one column always staying visible, and a column whose
    /// <c>Hideable</c> is false stays as declared. The visibility is kept with the state
    /// (<see cref="StateKey"/>); while this is off, a saved visibility hides nothing and the declared one
    /// applies. Off by default.
    /// </summary>
    [Parameter]
    public bool AllowColumnHide { get; set; }

    /// <summary>
    /// Adds a "Reset layout" action to the column chooser (see <see cref="AllowColumnHide"/> and
    /// <see cref="AllowColumnReorder"/>): it does what <see cref="ResetLayoutAsync"/> does. Off by default,
    /// the method staying available to a host that offers the action elsewhere.
    /// </summary>
    [Parameter]
    public bool ShowResetLayout { get; set; }

    /// <summary>
    /// Lets the reader freeze or unfreeze each column from the column chooser of the header bar (a toggle
    /// per column, pressed while the column is frozen, reached by mouse and keyboard). A frozen column joins
    /// the end of the frozen columns at the start of the table, an unfrozen one the start of the others. The
    /// choice is kept with the state (<see cref="StateKey"/>) and undone by <see cref="ResetLayoutAsync"/>;
    /// while this is off, a saved choice freezes nothing and the declared <c>Frozen</c> applies. Off by default.
    /// </summary>
    [Parameter]
    public bool AllowColumnFreeze { get; set; }

    /// <summary>
    /// Raised with the moved column and the resulting order once the reader moved a column, by a drag or
    /// from the column chooser; not raised by a reset nor by a state applied from elsewhere.
    /// </summary>
    [Parameter]
    public EventCallback<LyraDataGridColumnOrderChange> OnColumnReorder { get; set; }

    /// <summary>
    /// Tints every other row with a share of the text colour (<c>--lyra-grid-stripe-share</c>, 4 % on a
    /// light scope, 5 % on a dark one). On by default; set to false for rows of one fill.
    /// </summary>
    [Parameter]
    public bool AllowAlternatingRows { get; set; } = true;

    /// <summary>Tints a whole column, header included, while it carries a sort or a filter.</summary>
    [Parameter]
    public bool HighlightActiveColumn { get; set; }

    /// <summary>Tints the row under the pointer.</summary>
    [Parameter]
    public bool HighlightRowOnHover { get; set; }

    /// <summary>
    /// Tints the whole column of the body cell under the pointer, its header and footer included, to
    /// follow a figure across a wide table. Done in the browser by toggling a class, without a round trip
    /// or a style attribute. Off by default; a column opts out with its own <c>HighlightOnHover</c>.
    /// </summary>
    [Parameter]
    public bool HighlightColumnOnHover { get; set; }

    /// <summary>Which rules separate the cells; a rule under each row by default.</summary>
    [Parameter]
    public LyraDataGridLines GridLines { get; set; } = LyraDataGridLines.Horizontal;

    /// <summary>
    /// Row height and cell padding of this grid and of what it holds, over the density it inherits from
    /// its theme scope or section. Null, the default, inherits it (comfortable outside any scope).
    /// </summary>
    [Parameter]
    public LyraDensity? Density { get; set; }

    /// <summary>Stacks each row into a labelled card once the viewport is too narrow for a table.</summary>
    [Parameter]
    public bool Responsive { get; set; }

    /// <summary>
    /// What a grid without rows says when no filter is active; null shows the localized "no row". A grid
    /// emptied by its filters always says so instead.
    /// </summary>
    [Parameter]
    public string? EmptyText { get; set; }

    /// <summary>
    /// Rendered in the empty-state cell instead of <see cref="EmptyText"/>, for an empty state with an
    /// icon, a description or an action. Left null, the text is shown exactly as before.
    /// </summary>
    [Parameter]
    public RenderFragment? EmptyContent { get; set; }

    /// <summary>
    /// Content displayed inside the table, under the column headers, while a grid with no row yet loads
    /// and while the images of the rows are awaited. With <see cref="ShowLoadingBar"/> off it replaces the
    /// rows during every load.
    /// </summary>
    [Parameter]
    public RenderFragment? LoadingContent { get; set; }

    /// <summary>
    /// Replaces the default failure message ("loading failed", followed by a retry button) when
    /// <see cref="Load"/> throws; receives the exception. The retry button stays.
    /// </summary>
    [Parameter]
    public RenderFragment<Exception>? ErrorContent { get; set; }

    /// <summary>
    /// Raised with the exception when <see cref="Load"/> fails (a cancelled request is not a failure).
    /// The grid still shows its error state; this is where the host logs or reports it.
    /// </summary>
    [Parameter]
    public EventCallback<Exception> OnLoadError { get; set; }

    /// <summary>
    /// The host is loading the grid's data itself (a grid fed through <see cref="Items"/>): the grid
    /// shows the same loading indicator as for its own requests, the bar of <see cref="ShowLoadingBar"/>
    /// by default, and reads as busy with it.
    /// </summary>
    [Parameter]
    public bool Busy { get; set; }

    /// <summary>
    /// Whether every load of the grid, its own requests (first load, page, sort, filter, a block while
    /// virtualizing) as well as a host load signalled by <see cref="Busy"/>, shows a bar between the headers
    /// and the first row, on the table only: the rows already there stay in place, and a grid with no row
    /// yet keeps its body empty under the bar (<see cref="LoadingContent"/> when set). The bar is drawn when
    /// <see cref="LyraLoadingBar"/> would draw its own: once the load has lasted 400 ms, so a quick one shows
    /// nothing, then until the end of its short finish. True by default;
    /// false replaces the rows with a loading row (<see cref="LoadingContent"/> or the localized
    /// "loading") during every load instead.
    /// </summary>
    [Parameter]
    public bool ShowLoadingBar { get; set; } = true;

    /// <summary>How that bar reports the request: a sweep by default, or a bar that keeps filling.</summary>
    [Parameter]
    public LyraLoadingBarMode LoadingBarMode { get; set; } = LyraLoadingBarMode.Sweep;

    /// <summary>
    /// Height of the scrolling table as a CSS length, for example <c>600px</c>, <c>50vh</c> or
    /// <c>100%</c>. Left unset the table grows with its content, or fills its parent while
    /// virtualizing.
    /// </summary>
    [Parameter]
    public string? Height { get; set; }

    /// <summary>
    /// Opt-in: the grid stretches to whatever height its parent leaves free instead of using its
    /// own fixed viewport height, never dropping below <see cref="MinHeight"/>. There is a remainder to
    /// take only in a parent of defined height (a sized flex or grid container); where nothing is left
    /// (a grid placed below the visible part of a scrolling box), the grid keeps <see cref="MinHeight"/>
    /// as its floor, its frame and bars whole. Off by default, so an existing grid keeps its current height.
    /// </summary>
    [Parameter]
    public bool FillAvailableHeight { get; set; }

    /// <summary>
    /// Floor of the scrolling area (the rows viewport, not counting the header and footer bars) as a CSS
    /// length while <see cref="FillAvailableHeight"/> is on. The default, <c>60dvh</c>, keeps the rows at
    /// least 60 % of the window tall when there is room for it: when the free remainder is larger
    /// the grid still takes the remainder. It is a true floor: a grid that starts low in the page, under
    /// other blocks, keeps it and the page scrolls to the bottom of the grid.
    /// </summary>
    [Parameter]
    public string MinHeight { get; set; } = "60dvh";

    /// <summary>
    /// Opt-in: a CSS selector naming an ancestor of the grid, for example <c>.page-content</c>. A vertical
    /// wheel turn anywhere over that ancestor scrolls the grid's rows, so a reader does not have to aim
    /// at the table first. A turn over the grid itself, over another area that can still scroll that
    /// way, with Shift held (horizontal intent) or with Ctrl held (zoom) keeps its native behavior, and
    /// once the rows reach their end the page is left alone rather than scrolled. Unset by default.
    /// </summary>
    [Parameter]
    public string? WheelScrollScope { get; set; }

    /// <summary>
    /// Ceiling of the scrolling area as a CSS length, for example <c>24rem</c> or <c>50vh</c>. Set,
    /// the table takes the height of its content up to this length, then scrolls: a virtualized grid
    /// of three rows is three rows tall instead of the fixed virtual height, and a long one still
    /// scrolls and renders only its window. Pushed as a CSS custom property by the grid script, never
    /// as a style attribute. Ignored when <see cref="Height"/> or <see cref="FillAvailableHeight"/>
    /// already sizes the table. Unset by default: the table is sized as before.
    /// </summary>
    [Parameter]
    public string? MaxHeight { get; set; }

    // ---- virtualization -----------------------------------------------------------------------

    /// <summary>Rows rendered beyond each edge of the viewport while virtualizing, so a short scroll shows no gap. 3 by default.</summary>
    [Parameter]
    public int VirtualizationOverscanCount { get; set; } = 3;

    /// <summary>
    /// Starting height assumed for a row that has not been measured yet, in pixels; with
    /// <see cref="FixedRowHeight"/>, the exact height of every row. Null by default: the row height
    /// of the grid's density (the <c>--lyra-grid-row-estimate</c> token), so the rows follow the density.
    /// </summary>
    [Parameter]
    public double? EstimatedRowHeight { get; set; }

    /// <summary>
    /// Gives every row one exact height, <see cref="EstimatedRowHeight"/> or, when that is not set,
    /// the row height of the density: rows are never measured, the scroll math uses that height
    /// alone, and the rows are drawn at it (uniform rows, overflow clipped with an ellipsis). For
    /// homogeneous data sets. Off by default: rows are measured.
    /// </summary>
    [Parameter]
    public bool FixedRowHeight { get; set; }

    /// <summary>
    /// What a column title does when it is wider than its column: run onto a second line, growing
    /// the header band, or be cut with an ellipsis and keep it one line tall.
    /// </summary>
    [Parameter]
    public LyraDataGridHeaderWrap HeaderWrap { get; set; } = LyraDataGridHeaderWrap.Wrap;

    /// <summary>Rows fetched per remote request while virtualizing. Zero, the default, uses <see cref="PageSize"/>.</summary>
    [Parameter]
    public int VirtualBlockSize { get; set; }

    // ---- state persistence --------------------------------------------------------------------

    /// <summary>
    /// Opaque key under which this grid keeps its filters, sorts, column widths, column order and column
    /// visibility, as the user preference <c>omni.grid.</c> followed by this key (<see cref="LyraPreferences"/>):
    /// in the host's <see cref="ILyraPreferenceStore"/> when it registers one, in the browser otherwise.
    /// Persistence is inert until this is set: that is the option's activation switch. A state changed
    /// elsewhere (another device through the store, another tab) is applied to the grid on screen, and
    /// its rows are loaded again only when its filters or sorts changed.
    /// </summary>
    /// <remarks>
    /// While the grid is prerendered the state is read from the host's store when there is one;
    /// without a store the browser cannot be read yet and the state is restored by the interactive
    /// render. A saved state missing a part, or holding an incomplete filter or sort, restores what is
    /// valid and drops the rest; a state without column order or visibility (written before they were
    /// kept) keeps the declared ones. A state left under the bare key by the former browser store
    /// of the grid is taken over once, then removed from the browser.
    /// </remarks>
    [Parameter]
    public string? StateKey { get; set; }

    /// <summary>
    /// Whether this grid keeps its state. Null, the default, follows the host: a grid with a
    /// <see cref="StateKey"/> keeps it, and so does every grid once the host turns on
    /// <see cref="LyraPreferencesOptions.PersistGridState"/>. True keeps it even without either: the key is
    /// then derived from the current route (query left out, integer and GUID segments replaced by <c>*</c>)
    /// and the grid's <see cref="LyraComponentBase.Id"/>, else a signature of its declared column keys. False
    /// keeps nothing, <see cref="StateKey"/> included. Two grids of one page without an id and with the same
    /// columns share a derived key: give them a <see cref="LyraComponentBase.Id"/> or a <see cref="StateKey"/>.
    /// </summary>
    [Parameter]
    public bool? PersistState { get; set; }

    /// <summary>
    /// Where the footer row goes (the columns' <c>FooterContent</c>): in a real table footer after the
    /// rows (the default), directly under the header, or both.
    /// </summary>
    [Parameter]
    public LyraDataGridPlacement FooterPlacement { get; set; }

    // ---- bars and export ------------------------------------------------------------------------

    /// <summary>
    /// Shows a bar above the rows, inside the table's frame (same border, same background): the host's content
    /// (<see cref="HeaderBarContent"/>), and the export buttons only when a side is written
    /// (<see cref="HeaderBarExport"/>). Without one, they are at the bottom right, in a footer bar the grid
    /// shows for them, and a header bar left with neither content nor column chooser is not drawn.
    /// </summary>
    [Parameter]
    public bool ShowHeaderBar { get; set; }

    /// <summary>
    /// Shows a bar under the rows, inside the table's frame (same border, same background): the export
    /// buttons, at its end unless <see cref="FooterBarExport"/> or <see cref="HeaderBarExport"/> say otherwise,
    /// and the host's content (<see cref="FooterBarContent"/>).
    /// </summary>
    [Parameter]
    public bool ShowFooterBar { get; set; }

    /// <summary>
    /// Puts the export buttons in the header bar, at its start or its end, and they are then not repeated below
    /// unless <see cref="FooterBarExport"/> is written too; <see cref="LyraDataGridBarExport.None"/> keeps them
    /// out of it. Null (the default), they are at the bottom right (see <see cref="FooterBarExport"/>). Ignored
    /// while <see cref="ShowHeaderBar"/> is false.
    /// </summary>
    [Parameter]
    public LyraDataGridBarExport? HeaderBarExport { get; set; }

    /// <summary>
    /// The side of the export buttons in the footer bar. Null (the default), they are at its end, the bottom
    /// right, as soon as <see cref="ShowFooterBar"/> or <see cref="ShowHeaderBar"/> is true, unless
    /// <see cref="HeaderBarExport"/> places them or keeps them out of a grid without a footer bar.
    /// <see cref="LyraDataGridBarExport.None"/> keeps them out of the footer: a header bar then carries them, at
    /// its end unless its own side is written.
    /// </summary>
    [Parameter]
    public LyraDataGridBarExport? FooterBarExport { get; set; }

    /// <summary>The host's content of the header bar, beside its export buttons.</summary>
    [Parameter]
    public RenderFragment? HeaderBarContent { get; set; }

    /// <summary>The host's content of the footer bar, beside its export buttons.</summary>
    [Parameter]
    public RenderFragment? FooterBarContent { get; set; }

    /// <summary>
    /// Offers the Markdown export, true by default. Each button exports every row the filters in force
    /// select, in the current sort order, not only the page or window on screen; the columns exported are
    /// the visible ones that read a value (see <see cref="LyraDataGridColumn{TItem}.ExportValue"/>).
    /// </summary>
    [Parameter]
    public bool ExportMarkdown { get; set; } = true;

    /// <summary>Offers the CSV export, true by default.</summary>
    [Parameter]
    public bool ExportCsv { get; set; } = true;

    /// <summary>Offers the Excel export (<c>.xlsx</c>), true by default.</summary>
    [Parameter]
    public bool ExportExcel { get; set; } = true;

    /// <summary>
    /// Offers the PDF export, true by default. The package writes no PDF: the button appears only when an
    /// <see cref="ILyraTableExportRenderer"/> of the host supports it.
    /// </summary>
    [Parameter]
    public bool ExportPdf { get; set; } = true;

    /// <summary>The title of the exported document; null uses <see cref="Caption"/>, then a localized "Table export".</summary>
    [Parameter]
    public string? ExportTitle { get; set; }

    /// <summary>
    /// Header lines of the exported document that say where the rows come from (the application, the
    /// period). The active column filters are added after them by the grid.
    /// </summary>
    [Parameter]
    public IReadOnlyList<LyraTableExportField> ExportFields { get; set; } = Array.Empty<LyraTableExportField>();

    /// <summary>
    /// The exported file's name without extension, best the application then the content
    /// (<c>shop-logs</c>); the generation time (UTC) and the format's extension are appended, as in
    /// <c>shop-logs-2026-10-01-0840.md</c>. Null, the default, derives it from <see cref="ExportTitle"/>,
    /// then <see cref="Caption"/>, in lowercase without accents and with hyphens between words
    /// (<c>export</c> when neither is set).
    /// </summary>
    [Parameter]
    public string? ExportFileName { get; set; }

    /// <summary>
    /// The variant of each format's button in the export bar; a format absent from it is
    /// <see cref="LyraButtonVariant.Secondary"/> (neutral grey), an export being one of the other actions of its zone. Each button carries
    /// the file icon of its format (<see cref="LyraIconName.FileMd"/>, <see cref="LyraIconName.FileCsv"/>,
    /// <see cref="LyraIconName.FileXls"/>, <see cref="LyraIconName.FilePdf"/>).
    /// </summary>
    [Parameter]
    public IReadOnlyDictionary<LyraTableExportFormat, LyraButtonVariant>? ExportVariants { get; set; }

    /// <summary>
    /// Writes the format's name beside each export button's icon ("Markdown", "CSV"), false by default:
    /// the buttons are then icons alone. The name and tooltip stay "Export as Markdown", which contains
    /// the visible text; the cancel button (<see cref="ShowExportCancel"/>) shows its "Cancel" the same way.
    /// </summary>
    [Parameter]
    public bool ShowExportButtonText { get; set; }

    /// <summary>
    /// Shows a cancel button beside the export buttons while an export runs, false by default: the button
    /// of the format being written is then busy and the others disabled, with no other control appearing
    /// An export the grid abandons (it leaves the page) is cancelled either way.
    /// </summary>
    [Parameter]
    public bool ShowExportCancel { get; set; }

    /// <summary>
    /// The size of the buttons of the header and footer bars: the export buttons, their cancel button and
    /// the column chooser. Null, the default, keeps them compact, a little smaller than a small button, so
    /// the bars stay low; a size makes them <see cref="LyraButton"/>s of that size, like the other buttons
    /// of the page (<see cref="LyraControlSize.Medium"/> for the default button size).
    /// </summary>
    [Parameter]
    public LyraControlSize? BarButtonSize { get; set; }

    /// <summary>Most rows an export reads, 5000 by default; beyond it the bar says the export is truncated.</summary>
    [Parameter]
    public int ExportRowLimit { get; set; } = 5000;

    /// <summary>
    /// Most rows for which the export bar also offers a copy button, 10 by default; 0 or less never offers it.
    /// Beside the Markdown export (<see cref="ExportMarkdown"/>), the button puts on the clipboard the same
    /// Markdown document the <c>.md</c> file holds, without downloading anything, when the rows the current
    /// filters select are known and at most this many (a <see cref="Load"/> grid counts its total, so one that
    /// announces none offers no copy). It says "Copied" for two seconds, or "Copy failed" when the browser
    /// refuses the clipboard. <see cref="OnExport"/> is not raised by a copy; a document that cannot be
    /// built raises <see cref="OnExportError"/> like an export.
    /// </summary>
    [Parameter]
    public int CopyMaxRows { get; set; } = 10;

    /// <summary>
    /// Reads the rows of an export, in place of <see cref="Load"/>: asked page after page, 200 rows at a
    /// time, with the sorts and filters in force. Set it when <see cref="Load"/> does more than answer
    /// its request (it keeps the page it served, say), which an export must not disturb. Null, the
    /// default, exports through <see cref="Load"/>, or from <see cref="Items"/> when there is none.
    /// </summary>
    [Parameter]
    public Func<LyraDataGridLoadRequest, Task<LyraDataGridResult<TItem>>>? ExportLoad { get; set; }

    /// <summary>Raised with the exported document after its file was handed to the browser.</summary>
    [Parameter]
    public EventCallback<LyraTableExportDocument> OnExport { get; set; }

    /// <summary>
    /// Raised with the exception when an export fails (a page that could not be read, a renderer that
    /// threw); no file is produced and the bar says the export failed. A cancelled export is not a failure.
    /// </summary>
    [Parameter]
    public EventCallback<Exception> OnExportError { get; set; }

    bool IGridHost<TItem>.DisposeRequested => _disposeRequested;

    /// <summary>The prefix of the ids inside the grid: <see cref="LyraComponentBase.Id"/>, else one of its own, so two grids never share one.</summary>
    string IGridHost<TItem>.BaseId => Id ?? _generatedId;

    ElementReference IGridHost<TItem>.Viewport => _viewport;

    /// <summary>The identity of a row: <see cref="KeyOf"/>, or the item itself.</summary>
    internal object ItemKey(TItem item) => KeyOf is not null ? KeyOf(item) : item!;

    void IGridHost<TItem>.Render() => StateHasChanged();

    Task IGridHost<TItem>.RenderLaterAsync() => InvokeAsync(StateHasChanged);

    Task IGridHost<TItem>.DispatchAsync(Func<Task> work) => InvokeAsync(work);

    /// <summary>
    /// Runs <paramref name="work"/> on the renderer for a caller that does not wait for it (a column that
    /// registers while the grid renders). A failure, an <see cref="OnLoadError"/> handler that throws say, reaches
    /// the renderer as one from a lifecycle method would, instead of vanishing with a discarded task.
    /// </summary>
    async Task IGridHost<TItem>.DispatchDetachedAsync(Func<Task> work)
    {
        try
        {
            await InvokeAsync(work);
        }
        catch (Exception exception) when (!_disposeRequested)
        {
            await InvokeAsync(() => DispatchExceptionAsync(exception));
        }
    }

    internal string Text(string name, params object[] arguments) => Localize(name, arguments);

    string IGridHost<TItem>.Text(string name, params object[] arguments) => Text(name, arguments);

    object IGridHost<TItem>.ItemKey(TItem item) => ItemKey(item);

    bool IGridHost<TItem>.SizesToContent => SizesToContent;

    void IGridHost<TItem>.RebuildRenderSnapshot() => RebuildRenderSnapshot();

    DateTimeOffset IGridHost<TItem>.Now() => Clock.GetUtcNow();

    TimeProvider IGridHost<TItem>.TimeSource => Clock;

    Task IGridHost<TItem>.OnHorizontalScrollChangedAsync(bool scrolled) => OnHorizontalScrollChangedAsync(scrolled);
    Task IGridHost<TItem>.OnContentResizedAsync() => OnContentResizedAsync();
    Task IGridHost<TItem>.OnViewportChangedAsync(double scrollTop, double viewportHeight) => OnViewportChangedAsync(scrollTop, viewportHeight);
    string[]? IGridHost<TItem>.GetColumnAutoFitTexts(string key) => GetColumnAutoFitTexts(key);
    Task IGridHost<TItem>.OnColumnAutoFitAsync(string key, double width) => OnColumnAutoFitAsync(key, width);
    Task IGridHost<TItem>.OnColumnResizedAsync(string key, double width) => OnColumnResizedAsync(key, width);
    Task IGridHost<TItem>.OnColumnDroppedAsync(string key, string targetKey, bool after) => OnColumnDroppedAsync(key, targetKey, after);

    /// <summary>Narrowest the table may become, as a CSS length (see <see cref="GridColumnLayout{TItem}.TableMinimumWidth"/>).</summary>
    internal string TableMinimumWidth() => ColumnLayout.TableMinimumWidth();

    private sealed class FilterEditorRequest(LyraDataGridColumnDefinition<TItem> column, string id, bool inPanel)
    {
        public LyraDataGridColumnDefinition<TItem> Column { get; } = column;
        public string Id { get; } = id;
        public bool InPanel { get; } = inPanel;
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _context = new LyraDataGridContext<TItem>
        {
            Register = ColumnSet.Register,
            Unregister = ColumnSet.Unregister,
            DelegatesAdopted = ColumnSet.RenderAdoptedDelegates
        };
        MirrorParameters();
    }

    /// <summary>
    /// Reads the saved state. A preference that answers at once is read before the first render; a slower
    /// one lets the grid render first, so the child <see cref="LyraDataGridColumn{TItem}"/> content registers
    /// its defaults and the restored filters, sorts, widths, order and visibility then replace them. The
    /// first request waits for both.
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        if (Persistence.ResolveInitialKey() is { } key)
        {
            await Persistence.LoadAsync(key);
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        Grouping.ObserveParameters();
        if (View.Virtualized && Load is not null && (DetailTemplate is not null || Grouping.ActiveGroups.Count > 0))
        {
            throw new InvalidOperationException(
                "LyraDataGrid cannot virtualize a remote (Load) grid that also declares Groups or DetailTemplate: "
                + "groups and detail rows need the whole row set, which a remote source only loads block by block. "
                + "Use Items for a grouped or detailed virtualized grid.");
        }

        if (Tree.Active && Load is not null)
        {
            throw new InvalidOperationException(
                "LyraDataGrid cannot build a tree (ChildrenOf) from a remote Load: the tree needs every row. Use Items.");
        }

        MirrorParameters();
    }

    /// <summary>
    /// Takes the page, page size and selection the host passes when they are new values. Also run from
    /// <see cref="OnInitialized"/>: a state restored asynchronously renders the grid once before
    /// <see cref="OnParametersSet"/>, and that render must already use the host's values.
    /// </summary>
    private void MirrorParameters()
    {
        Paging.Mirror();
        Grouping.Mirror();
        Selection.Mirror();
        Tree.Mirror();
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        ColumnSet.ResetImplicitColumn();
        View.InvalidateLocalProjection();
        View.ObserveItems();
        View.FollowLoadingBar();
        await View.ObserveLoaderAsync();
        RebuildRenderSnapshot();
        if (View.Virtualized)
        {
            await View.BootstrapVirtualizationAsync();
            return;
        }

        await Paging.ClampToLastPageAsync();
    }

    /// <summary>
    /// Recomputes what the next render reads: the visible columns, the selected and expanded keys, the
    /// slots and, while virtualizing, the window.
    /// </summary>
    internal void RebuildRenderSnapshot()
    {
        ColumnSet.Refresh();
        Selection.Reindex();
        Expansion.Reindex();
        Rows.ForgetSlots();
        if (View.Virtualized)
        {
            Virtual.Sync();
        }
    }

    /// <summary>
    /// Sets column filters from code (a summary shortcut, a link) exactly as the user would in the
    /// column headers, then reloads once. A null or empty value clears that column. With
    /// <paramref name="replace"/> every other filter is cleared too. A key whose column has not
    /// rendered yet is kept and applies when it does.
    /// </summary>
    /// <param name="values">Filter value per column key; the column's default operator applies (equality for a key without a column yet).</param>
    /// <param name="replace">True to clear every filter not in <paramref name="values"/> first.</param>
    /// <returns>A task that completes when the grid has reloaded and saved its state; at once, doing nothing, on a grid being disposed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is null.</exception>
    public async Task SetFiltersAsync(IReadOnlyDictionary<string, string?> values, bool replace = false)
    {
        ArgumentNullException.ThrowIfNull(values);
        // A grid being removed (its tab left the page) has no rows to load nor script to reach.
        if (_disposeRequested)
        {
            return;
        }

        Query.SetFilters(values, replace);
        await View.QueryChangedAsync();
        StateHasChanged();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Whatever began or ended a load rendered the grid: its bar follows here when nothing before did it.
        if (View.FollowLoadingBar())
        {
            StateHasChanged();
        }

        // The columns registered during this first render: the first request of a Load grid waits for
        // it, so it already carries their default filters and sorts.
        if (firstRender)
        {
            // A columns fragment that declared no column: the implicit column takes over from the loading row.
            if (ColumnSet.ColumnsFragmentRendered())
            {
                RebuildRenderSnapshot();
                await InvokeAsync(StateHasChanged);
            }

            // A state keyed by the signature of the columns: they are known now, before the first request.
            if (Persistence.ResolveDeferredKey() is { } key)
            {
                await Persistence.LoadAsync(key);
                RebuildRenderSnapshot();
                await InvokeAsync(StateHasChanged);
            }

            await View.ColumnsRenderedAsync();
        }

        await _lifecycleGate.WaitAsync();
        try
        {
            if (!_disposeRequested && !_contentSizingFailed)
            {
                await Script.AfterRenderAsync();
                await Script.FocusEditorAsync();
                await Chooser.AfterRenderAsync();
            }
        }
        catch (JSException exception) when (SizesToContent && !Script.ContentFitAttached && !_disposeRequested)
        {
            _contentSizingFailed = true;
            (Services.GetService(typeof(ILogger<LyraDataGrid<TItem>>)) as ILogger<LyraDataGrid<TItem>>)?.LogError(exception,
                "Grid content sizing could not initialize. The static table is shown until the grid is recreated.");
            StateHasChanged();
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    /// <summary>
    /// Invoked by the grid script when the viewport leaves its horizontal start or comes back to it.
    /// Coming back ends a detachment: the frozen columns are frozen again and the control hides.
    /// </summary>
    /// <param name="scrolled">True when the viewport has left its horizontal start.</param>
    /// <returns>A completed task.</returns>
    internal Task OnHorizontalScrollChangedAsync(bool scrolled) => FrozenState.HorizontalScrollChangedAsync(scrolled);

    /// <summary>
    /// Invoked by the grid script when the rendered rows changed size without any scroll (an image or a
    /// font arrived, a column was narrowed). Rows are only measured after a render, so one is asked for:
    /// the new heights move the spacers and the end of the list. A render that changes nothing leaves the
    /// table the same size, so the script does not ask again.
    /// </summary>
    internal Task OnContentResizedAsync()
    {
        if (View.Virtualized)
        {
            StateHasChanged();
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Invoked by the grid script when the viewport is scrolled or resized. Loads and renders the rows of
    /// the new window only when the window moved.
    /// </summary>
    /// <param name="scrollTop">Vertical scroll offset of the viewport, in CSS pixels.</param>
    /// <param name="viewportHeight">Height of the viewport, in CSS pixels.</param>
    /// <returns>A task that completes when the rows of the new window are loaded.</returns>
    internal Task OnViewportChangedAsync(double scrollTop, double viewportHeight) =>
        Virtual.ViewportChangedAsync(scrollTop, viewportHeight);

    /// <summary>
    /// Scrolls the virtualized viewport so that <paramref name="index"/> sits at its top edge. Does
    /// nothing when the grid is not virtualized, its script is not loaded yet, or it is being disposed.
    /// </summary>
    /// <param name="index">Zero-based index of the row in the virtualized rows.</param>
    /// <returns>A task that completes when the scroll was requested.</returns>
    public async Task ScrollToIndexAsync(int index)
    {
        if (_disposeRequested || !View.Virtualized || Script.Module is null)
        {
            return;
        }

        await Script.ScrollToOffsetAsync(Virtual.OffsetOf(index));
    }

    /// <summary>
    /// Puts a row in edit mode, honouring <see cref="EditMode"/> (in single mode the row previously
    /// edited leaves edit mode without any callback), then raises <see cref="OnRowEdit"/>.
    /// </summary>
    /// <param name="item">The row to edit, found by its key.</param>
    /// <returns>A task that completes when <see cref="OnRowEdit"/> has run.</returns>
    public Task EditRowAsync(TItem item) => Editing.EditAsync(item);

    /// <summary>Opens every tree row that has children and can be toggled, then reports the keys through <see cref="TreeExpandedKeysChanged"/>.</summary>
    /// <returns>A task that completes when the change is reported.</returns>
    public Task ExpandAllTreeRowsAsync() => Tree.SetAllAsync(true);

    /// <summary>Closes every tree row that can be toggled, then reports the keys through <see cref="TreeExpandedKeysChanged"/>.</summary>
    /// <returns>A task that completes when the change is reported.</returns>
    public Task CollapseAllTreeRowsAsync() => Tree.SetAllAsync(false);

    /// <summary>Opens every group of every level, replacing <see cref="AllGroupsExpanded"/> and the groups the reader closed one by one.</summary>
    /// <returns>A task that completes when the rows are drawn again.</returns>
    public Task ExpandAllGroupsAsync() => Grouping.SetAllAsync(true);

    /// <summary>Closes every group of every level, so only the group header rows and their footers remain.</summary>
    /// <returns>A task that completes when the rows are drawn again.</returns>
    public Task CollapseAllGroupsAsync() => Grouping.SetAllAsync(false);

    /// <summary>Closes the edit state of a row and reports the update through <see cref="OnRowUpdate"/>.</summary>
    /// <param name="item">The edited row, found by its key.</param>
    /// <returns>A task that completes when <see cref="OnRowUpdate"/> has run.</returns>
    public Task UpdateRowAsync(TItem item) => Editing.UpdateAsync(item);

    /// <summary>Closes the edit state of a row without reporting an update, and raises <see cref="OnRowEditCancel"/>.</summary>
    /// <param name="item">The edited row, found by its key.</param>
    /// <returns>A task that completes when <see cref="OnRowEditCancel"/> has run.</returns>
    public Task CancelEditAsync(TItem item) => Editing.CancelAsync(item);

    /// <summary>
    /// Fetches the rows again without leaving them, for live data (a row created, changed or
    /// removed on the server): no loading state, the scroll position and the page stay, and the
    /// rows on screen are replaced only once the new ones are in, so a new row slides in and moves
    /// the others down. A sort or filter change still restarts from the top through
    /// <see cref="ReloadAsync"/>. With <see cref="NewRowHighlight"/>, rows that were not held
    /// before read as new for that long. For a grid fed through <c>Items</c>, call it before handing
    /// the new rows: they are compared to the ones held at the call. Does nothing on a grid being disposed.
    /// </summary>
    public Task RefreshAsync() => _disposeRequested ? Task.CompletedTask : View.RefreshAsync();

    /// <summary>
    /// Fetches the rows of a <see cref="Load"/> grid again from the start of the current query, with the
    /// loading state (the bar by default); a virtualized grid starts again from its first block. Does
    /// nothing for a grid fed through <see cref="Items"/>, nor for a grid being disposed.
    /// </summary>
    public Task ReloadAsync() => _disposeRequested ? Task.CompletedTask : View.ReloadAsync();

    /// <summary>
    /// Text of the column for every loaded row, so lyra-grid.js can size the column on rows the
    /// virtualization never put in the page. Null for a templated column: its rendering is not a
    /// text .NET can produce, so only its rendered rows are measured. Distinct values only, the
    /// width depends on the text and not on how many rows carry it.
    /// </summary>
    /// <param name="key">Key of the column being fitted.</param>
    /// <returns>
    /// The distinct non-empty cell texts, or <c>null</c> when the column is not visible, does not fit
    /// to content, or has a template.
    /// </returns>
    internal string[]? GetColumnAutoFitTexts(string key) => ColumnLayout.AutoFitTexts(key);

    /// <summary>
    /// Width chosen by a fit to content, in CSS pixels measured by lyra-grid.js. Reported once per
    /// gesture, then applied, persisted and announced like the end of a drag.
    /// </summary>
    /// <param name="key">Key of the fitted column; ignored when that column is not visible or does not fit to content.</param>
    /// <param name="width">Measured width in CSS pixels, raised to 48 when smaller.</param>
    /// <returns>A task that completes when the width is applied, announced and saved.</returns>
    internal Task OnColumnAutoFitAsync(string key, double width) => ColumnLayout.AutoFitAsync(key, width);

    /// <summary>
    /// Final width of a pointer drag on a column's resize handle, in CSS pixels measured by
    /// lyra-grid.js. The gesture itself never round-trips to .NET; only its outcome does.
    /// </summary>
    /// <param name="key">Key of the resized column; ignored when resizing is off or that column is not visible.</param>
    /// <param name="width">Final width in CSS pixels, raised to 48 when smaller.</param>
    /// <returns>A task that completes when the width is applied, announced and saved.</returns>
    internal Task OnColumnResizedAsync(string key, double width) => ColumnLayout.ResizedAsync(key, width);

    /// <summary>
    /// End of a header drag (lyra-grid.js): the dragged column takes its place before or after the header it
    /// was dropped on. Ignored when reordering is off, when either column is unknown or when the move would
    /// cross the boundary of the frozen columns.
    /// </summary>
    /// <param name="key">Key of the dragged column.</param>
    /// <param name="targetKey">Key of the column it was dropped on.</param>
    /// <param name="after">True to place it after that column, false before it.</param>
    /// <returns>A task that completes when the order is applied, announced and saved.</returns>
    internal Task OnColumnDroppedAsync(string key, string targetKey, bool after) => Chooser.DropAsync(key, targetKey, after);

    /// <summary>
    /// Brings the columns back to their declared layout: order, visibility and widths. The filters and the
    /// sorts stay; with a <see cref="StateKey"/> the state is saved without the layout, so the reader's other
    /// devices follow. Does nothing on a grid being disposed.
    /// </summary>
    /// <returns>A task that completes when the layout is applied and the state saved.</returns>
    public Task ResetLayoutAsync() => _disposeRequested ? Task.CompletedTask : Persistence.ResetLayoutAsync();

    /// <summary>Cancels the loads still running and detaches the grid script.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposeRequested = true;
        Persistence.Dispose();
        // Cancelled before waiting for the gate: a render holding it may be awaiting a load that only
        // this cancellation ends, and a loader that ignores its token is no longer awaited once cancelled.
        View.CancelLoads();
        await Script.CancelPreparationAsync();
        // The gate may be held by a render whose script call the page will never answer (a WebView page that was reloaded):
        // the disposal does not wait for it without limit.
        _ = await ScriptCall.WithinLimitAsync(ReleaseCollaboratorsAsync);
    }

    private async Task ReleaseCollaboratorsAsync()
    {
        await _lifecycleGate.WaitAsync();
        try
        {
            await Script.DisposeAsync();
            await Highlight.DisposeAsync();
            await Export.DisposeAsync();
            Script.ReleasePreparation();
            await View.DisposeAsync();
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }
}
