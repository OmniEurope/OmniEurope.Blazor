using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The columns of a grid: the ones its column components registered, the implicit single column of a
/// grid that declares none, and the visible set with the control columns that widen each row.
/// </summary>
internal sealed class GridColumnSet<TItem>(IGridHost<TItem> grid) : IGridColumnSet<TItem>
{
    private readonly List<LyraDataGridColumnDefinition<TItem>> _columns = [];
    private LyraDataGridColumnDefinition<TItem>? _implicitColumn;
    private IReadOnlyList<LyraDataGridColumnDefinition<TItem>> _visibleColumns = Array.Empty<LyraDataGridColumnDefinition<TItem>>();
    private bool _hasEditing;
    private int _columnSpan;
    // The columns fragment whose adopted delegates already queued a render (see RenderAdoptedDelegates).
    private RenderFragment? _adoptedFor;
    // Set once the grid has rendered its columns fragment for the first time (see ColumnsFragmentRendered).
    private bool _columnsFragmentRendered;

    /// <summary>The columns registered by the column components, in registration order.</summary>
    public IReadOnlyList<LyraDataGridColumnDefinition<TItem>> Declared => _columns;

    /// <summary>
    /// A grid that declares columns, before they registered: its column components only run after the grid's
    /// first render, so that render has no column yet. It must not draw the items through the implicit column
    /// (their raw text, replaced a moment later by the real cells): the body shows its loading row instead.
    /// </summary>
    internal bool AwaitingColumns => _columns.Count == 0 && grid.Columns is not null && !_columnsFragmentRendered;

    /// <summary>The registered columns, none while they are awaited, or the implicit column when there is none.</summary>
    public IReadOnlyList<LyraDataGridColumnDefinition<TItem>> EffectiveColumns =>
        _columns.Count > 0 ? (_columns.Exists(column => column.ExportOnly) ? [.. _columns.Where(column => !column.ExportOnly)] : _columns)
        : AwaitingColumns ? Array.Empty<LyraDataGridColumnDefinition<TItem>>()
        : [ImplicitColumn];

    /// <summary>
    /// Called after the first render: the columns fragment ran. True when it registered no column, so the grid
    /// renders once more with its implicit column instead of keeping the loading row.
    /// </summary>
    internal bool ColumnsFragmentRendered()
    {
        _columnsFragmentRendered = true;
        return _columns.Count == 0 && grid.Columns is not null;
    }

    private LyraDataGridColumnDefinition<TItem> ImplicitColumn => _implicitColumn ??= new LyraDataGridColumnDefinition<TItem>
    {
        Key = "value",
        Title = grid.Text("GridValueColumn"),
        Value = item => item,
        HasValueSource = true
    };

    /// <summary>The columns shown, in the reader's order (see <see cref="GridColumnArrangement{TItem}"/>): every part of the grid draws these.</summary>
    public IReadOnlyList<LyraDataGridColumnDefinition<TItem>> VisibleColumns => _visibleColumns;

    /// <summary>Whether the grid appends its own edit column.</summary>
    public bool HasEditing => _hasEditing;

    /// <summary>Cells in a row, control columns included.</summary>
    internal int ColumnSpan => _columnSpan;

    public bool ShowDetailColumn => grid.DetailTemplate is not null && grid.ShowExpandColumn;

    public bool HasFrozenColumns => VisibleColumns.Any(grid.Arrangement.IsFrozen);

    internal bool HasFooter => VisibleColumns.Any(column => column.FooterContent is not null || column.Aggregate != LyraDataGridAggregate.None);

    /// <summary>Whether a grouped grid closes each group with a footer row: a visible column fills it.</summary>
    public bool HasGroupFooter => VisibleColumns.Any(column => column.GroupFooterTemplate is not null || column.Aggregate != LyraDataGridAggregate.None);

    internal bool HasTopFooter => HasFooter && grid.FooterPlacement is LyraDataGridPlacement.Top or LyraDataGridPlacement.TopAndBottom;

    internal bool HasBottomFooter => HasFooter && grid.FooterPlacement is LyraDataGridPlacement.Bottom or LyraDataGridPlacement.TopAndBottom;

    /// <summary>The column of a key among the effective columns, or null.</summary>
    public LyraDataGridColumnDefinition<TItem>? Find(string key) =>
        EffectiveColumns.FirstOrDefault(candidate => candidate.Key == key);

    /// <summary>The visible column of a key, or null.</summary>
    public LyraDataGridColumnDefinition<TItem>? FindVisible(string key) =>
        VisibleColumns.FirstOrDefault(candidate => candidate.Key == key);

    /// <summary>Forgets the implicit column, so its localized title is read again.</summary>
    internal void ResetImplicitColumn() => _implicitColumn = null;

    /// <summary>Recomputes the visible columns, the edit column and the span of a row.</summary>
    internal void Refresh()
    {
        _visibleColumns = grid.Arrangement.Visible(grid.Arrangement.Arrange(EffectiveColumns));
        _hasEditing = grid.ShowEditColumn && _visibleColumns.Any(column => column.EditTemplate is not null);
        _columnSpan = _visibleColumns.Count
            + (grid.SelectionMode == LyraDataGridSelectionMode.None ? 0 : 1)
            + (_hasEditing ? 1 : 0)
            + (ShowDetailColumn ? 1 : 0);
    }

    internal void Register(LyraDataGridColumnDefinition<TItem> definition)
    {
        // The render this registration asks for runs the columns fragment it came from: delegates
        // adopted during it are equivalent and need no render of their own.
        _adoptedFor = grid.Columns;
        var index = _columns.FindIndex(column => column.Key == definition.Key);
        if (index >= 0)
        {
            _columns[index] = definition;
        }
        else
        {
            _columns.Add(definition);
        }
        grid.FilterEditor.ForgetValues();
        var sorted = grid.Query.ApplyInitialSort(definition);
        var filtered = grid.Query.ApplyDefaultFilter(definition);
        grid.View.InvalidateLocalProjection();
        grid.RebuildRenderSnapshot();
        if ((sorted || filtered) && grid.Load is not null && grid.View.FirstRequestReady)
        {
            // A column rendered after the first request (under a condition, or added later) brings a
            // default the rows on screen were not loaded with: they are loaded again with it.
            _ = grid.DispatchDetachedAsync(async () =>
            {
                await grid.ReloadAsync();
                grid.Render();
            });
            return;
        }

        _ = grid.RenderLaterAsync();
    }

    /// <summary>
    /// The grid renders its cells before its columns receive their parameters, so a column declared in a
    /// <c>@foreach</c> hands over the delegates of the new parent render only after the cells were drawn
    /// with the previous ones. One more render, queued in the same batch, draws them with the new ones.
    /// It is asked once per columns fragment: a parent render brings a new fragment, while the grid's
    /// own render runs the same one again, so the render it queues does not queue another.
    /// </summary>
    internal void RenderAdoptedDelegates()
    {
        if (ReferenceEquals(_adoptedFor, grid.Columns))
        {
            return;
        }

        _adoptedFor = grid.Columns;
        grid.Render();
    }

    internal void Unregister(string key)
    {
        _columns.RemoveAll(column => column.Key == key);
        grid.Query.Forget(key);
        grid.FilterEditor.ForgetValues();
        grid.ColumnLayout.Forget(key);
        grid.View.InvalidateLocalProjection();
        grid.RebuildRenderSnapshot();
        _ = grid.DispatchDetachedAsync(async () =>
        {
            if (grid.Load is not null)
            {
                await grid.ReloadAsync();
            }

            grid.Render();
        });
    }
}
