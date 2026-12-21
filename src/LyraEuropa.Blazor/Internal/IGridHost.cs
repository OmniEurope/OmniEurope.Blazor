using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What the internal collaborators of an <see cref="LyraDataGrid{TItem}"/> need from the grid: its parameters,
/// its services and render requests, the callbacks of its script, and the other collaborators, reached through
/// their role interfaces only. The grid creates the collaborators and hands itself to them as this host, so no
/// collaborator depends on the component nor on another collaborator's class.
/// </summary>
/// <typeparam name="TItem">The type of the rows.</typeparam>
internal interface IGridHost<TItem>
{
    // ---- collaborators ----------------------------------------------------------------------------

    IGridColumnSet<TItem> ColumnSet { get; }

    IGridColumnArrangement<TItem> Arrangement { get; }

    IGridQueryState<TItem> Query { get; }

    IGridFilterEditor<TItem> FilterEditor { get; }

    IGridDataView<TItem> View { get; }

    IGridVirtualViewport Virtual { get; }

    IGridRowBuilder<TItem> Rows { get; }

    IGridGrouping<TItem> Grouping { get; }

    IGridSelection Selection { get; }

    IGridExpansion Expansion { get; }

    IGridRowEditing<TItem> Editing { get; }

    IGridPaging Paging { get; }

    IGridColumnLayout<TItem> ColumnLayout { get; }

    IGridLayoutInterop LayoutInterop { get; }

    IGridScriptBridge Script { get; }

    IGridFrozenState FrozenState { get; }

    IGridNewRowHighlight<TItem> Highlight { get; }

    IGridStatePersistence Persistence { get; }

    IGridCssClasses Classes { get; }

    IGridTree<TItem> Tree { get; }

    IGridColumnChooser Chooser { get; }

    // ---- services and rendering -------------------------------------------------------------------

    IJSRuntime JavaScript { get; }

    LyraPreferences Preferences { get; }

    IServiceProvider Services { get; }

    /// <summary>The logger of the grid's category (<c>ILogger&lt;LyraDataGrid&lt;TItem&gt;&gt;</c>), or a null logger without logging.</summary>
    ILogger Logger { get; }

    TimeProvider TimeSource { get; }

    bool DisposeRequested { get; }

    string BaseId { get; }

    ElementReference Viewport { get; }

    bool SizesToContent { get; }

    string? Class { get; }

    object ItemKey(TItem item);

    void Render();

    Task RenderLaterAsync();

    Task DispatchAsync(Func<Task> work);

    Task DispatchDetachedAsync(Func<Task> work);

    string Text(string name, params object[] arguments);

    DateTimeOffset Now();

    void RebuildRenderSnapshot();

    Task ReloadAsync();

    Task ResetLayoutAsync();

    // ---- script callbacks (forwarded by GridInteropBridge) ------------------------------------------

    Task OnHorizontalScrollChangedAsync(bool scrolled);

    Task OnContentResizedAsync();

    Task OnViewportChangedAsync(double scrollTop, double viewportHeight);

    string[]? GetColumnAutoFitTexts(string key);

    Task OnColumnAutoFitAsync(string key, double width);

    Task OnColumnResizedAsync(string key, double width);

    Task OnColumnDroppedAsync(string key, string targetKey, bool after);

    // ---- data and paging parameters -----------------------------------------------------------------

    IReadOnlyList<TItem> Items { get; }

    Func<LyraDataGridLoadRequest, Task<LyraDataGridResult<TItem>>>? Load { get; }

    RenderFragment? Columns { get; }

    string? Caption { get; }

    int Page { get; }

    EventCallback<int> PageChanged { get; }

    int PageSize { get; }

    EventCallback<int> PageSizeChanged { get; }

    IReadOnlyList<int> PageSizeOptions { get; }

    LyraDataGridScrollMode ScrollMode { get; }

    LyraDataGridPlacement PagerPlacement { get; }

    bool AlwaysShowPager { get; }

    int? Count { get; }

    // ---- selection and row events -------------------------------------------------------------------

    LyraDataGridSelectionMode SelectionMode { get; }

    Func<TItem, object>? KeyOf { get; }

    TimeSpan? NewRowHighlight { get; }

    IReadOnlyList<TItem> Value { get; }

    EventCallback<IReadOnlyList<TItem>> ValueChanged { get; }

    bool AllowRowSelectOnRowClick { get; }

    EventCallback<LyraDataGridRowMouseEventArgs<TItem>> OnRowClick { get; }

    EventCallback<LyraDataGridRowMouseEventArgs<TItem>> OnRowDoubleClick { get; }

    EventCallback<LyraDataGridRowMouseEventArgs<TItem>> OnRowContextMenu { get; }

    EventCallback<LyraDataGridCellMouseEventArgs<TItem>> OnCellClick { get; }

    EventCallback<LyraDataGridCellMouseEventArgs<TItem>> OnCellDoubleClick { get; }

    Action<LyraDataGridRowRenderArgs<TItem>>? RowRender { get; }

    // ---- editing and detail rows ----------------------------------------------------------------------

    LyraDataGridRowMode EditMode { get; }

    LyraDataGridEditTrigger EditTrigger { get; }

    EventCallback<TItem> OnRowEdit { get; }

    EventCallback<TItem> OnRowUpdate { get; }

    EventCallback<TItem> OnRowEditCancel { get; }

    RenderFragment<TItem>? DetailTemplate { get; }

    IReadOnlyList<object> ExpandedKeys { get; }

    EventCallback<IReadOnlyList<object>> ExpandedKeysChanged { get; }

    LyraDataGridRowMode ExpandMode { get; }

    bool ShowExpandColumn { get; }

    bool ShowEditColumn { get; }

    bool ShowExpandAll { get; }

    EventCallback<TItem> OnRowExpand { get; }

    EventCallback<TItem> OnRowCollapse { get; }

    // ---- tree rows --------------------------------------------------------------------------------------

    Func<TItem, IReadOnlyList<TItem>?>? ChildrenOf { get; }

    string? TreeColumnKey { get; }

    IReadOnlyList<object> TreeExpandedKeys { get; }

    EventCallback<IReadOnlyList<object>> TreeExpandedKeysChanged { get; }

    Func<TItem, bool>? InitiallyExpanded { get; }

    Func<TItem, bool>? CanToggleTreeRow { get; }

    bool ToggleTreeOnRowClick { get; }

    // ---- grouping ---------------------------------------------------------------------------------------

    bool AllowGrouping { get; }

    bool ShowGroupPanel { get; }

    IReadOnlyList<LyraDataGridGroup> Groups { get; }

    EventCallback<IReadOnlyList<LyraDataGridGroup>> GroupsChanged { get; }

    bool AllGroupsExpanded { get; }

    bool ShowExpandAllGroups { get; }

    Func<object?, int, string>? GroupLabel { get; }

    // ---- sorting and filtering --------------------------------------------------------------------------

    bool AllowSorting { get; }

    bool Filterable { get; }

    LyraDataGridFilterMode FilterMode { get; }

    LyraDataGridFilterPlacement FilterPlacement { get; }

    LyraDataGridDateFilterEditor HeaderMenuDateFilter { get; }

    bool HideFilterMenuOnSelect { get; }

    bool CaseSensitiveFilters { get; }

    bool IgnoreDiacritics { get; }

    // ---- presentation -----------------------------------------------------------------------------------

    bool AllowColumnResize { get; }

    bool AllowColumnAutoFit { get; }

    LyraDataGridColumnSizing ColumnSizing { get; }

    EventCallback<LyraDataGridColumnWidthChange> OnColumnResize { get; }

    bool AllowColumnReorder { get; }

    bool AllowColumnHide { get; }

    bool ShowResetLayout { get; }

    bool AllowColumnFreeze { get; }

    EventCallback<LyraDataGridColumnOrderChange> OnColumnReorder { get; }

    bool AllowAlternatingRows { get; }

    bool HighlightActiveColumn { get; }

    bool HighlightRowOnHover { get; }

    bool HighlightColumnOnHover { get; }

    LyraDataGridLines GridLines { get; }

    bool Responsive { get; }

    string? EmptyText { get; }

    RenderFragment? LoadingContent { get; }

    EventCallback<Exception> OnLoadError { get; }

    bool Busy { get; }

    bool ShowLoadingBar { get; }

    LyraLoadingBarMode LoadingBarMode { get; }

    string? Height { get; }

    bool FillAvailableHeight { get; }

    string MinHeight { get; }

    string? WheelScrollScope { get; }

    string? MaxHeight { get; }

    // ---- virtualization and state -----------------------------------------------------------------------

    int VirtualizationOverscanCount { get; }

    double? EstimatedRowHeight { get; }

    bool FixedRowHeight { get; }

    LyraDataGridHeaderWrap HeaderWrap { get; }

    int VirtualBlockSize { get; }

    string? StateKey { get; }

    bool? PersistState { get; }

    /// <summary>The id the host gave the grid (<c>LyraComponentBase.Id</c>), or null.</summary>
    string? Id { get; }

    LyraDataGridPlacement FooterPlacement { get; }

    // ---- bars and export --------------------------------------------------------------------------------

    bool ShowHeaderBar { get; }

    bool ShowFooterBar { get; }

    LyraDataGridBarExport HeaderBarExport { get; }

    LyraDataGridBarExport FooterBarExport { get; }

    bool ExportMarkdown { get; }

    bool ExportCsv { get; }

    bool ExportExcel { get; }

    bool ExportPdf { get; }

    string? ExportTitle { get; }

    IReadOnlyList<LyraTableExportField> ExportFields { get; }

    string? ExportFileName { get; }

    IReadOnlyDictionary<LyraTableExportFormat, LyraButtonVariant>? ExportVariants { get; }

    bool ShowExportButtonText { get; }

    LyraControlSize? BarButtonSize { get; }

    int ExportRowLimit { get; }

    int CopyMaxRows { get; }

    Func<LyraDataGridLoadRequest, Task<LyraDataGridResult<TItem>>>? ExportLoad { get; }

    EventCallback<LyraTableExportDocument> OnExport { get; }

    EventCallback<Exception> OnExportError { get; }
}
