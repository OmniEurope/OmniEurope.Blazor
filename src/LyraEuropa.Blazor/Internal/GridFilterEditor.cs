using System.Globalization;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The column filter editors of a grid: where they appear (inline row, header menu, popovers), which
/// shape each column gets, their labels, ids and summary, and the staging of a change until it is
/// applied.
/// </summary>
internal sealed class GridFilterEditor<TItem>(IGridHost<TItem> grid) : IGridFilterEditor<TItem>
{
    // The values offered by the list filters of the columns that derive them from the rows, by column key.
    private readonly Dictionary<string, DerivedValues> _derivedValues = new(StringComparer.Ordinal);

    private bool UsesAdvancedFilter => grid.FilterMode == LyraDataGridFilterMode.Advanced;

    private bool ShowsOperatorSelector => grid.FilterMode != LyraDataGridFilterMode.Simple;

    /// <summary>
    /// A column that says nothing follows its grid, provided it has something to filter on; a column that
    /// says true or false decides for itself.
    /// </summary>
    internal bool IsFilterable(LyraDataGridColumnDefinition<TItem> column) =>
        column.Filterable ?? (grid.Filterable && column.HasFilterSource);

    /// <summary>Whether the filter of each column sits in the menu of its header.</summary>
    internal bool InHeaderMenu => grid.FilterPlacement == LyraDataGridFilterPlacement.HeaderMenu;

    /// <summary>Whether the filter row shows each column's condition in a popover (advanced mode).</summary>
    internal bool EditsInPopover => UsesAdvancedFilter;

    /// <summary>
    /// The inline filter row and the per-column header menu are two entry points to the same
    /// filter, so only one of them is ever rendered: turning the header menu on moves the value
    /// control into the header and drops the row.
    /// </summary>
    internal bool HasFilterRow => !InHeaderMenu && grid.ColumnSet.VisibleColumns.Any(IsFilterable);

    /// <summary>Whether any filter editor of this grid opens something over the rows.</summary>
    public bool HasPopovers => grid.ColumnSet.VisibleColumns.Any(column => IsFilterable(column)
        && (InHeaderMenu
            || UsesAdvancedFilter
            || column.FilterTemplate is not null
            || column.FilterType is LyraDataGridColumnFilterType.MultiSelect or LyraDataGridColumnFilterType.Combo
            || ShowsRangeMenu(column)));

    /// <summary>
    /// Whether a date column of the inline filter row asks for its From and To range in a calendar menu of
    /// its header, beside the text input. In the header filter menu, or in the advanced mode, the filter already
    /// sits in a popover and always holds the range itself, under the text input.
    /// </summary>
    internal bool ShowsRangeMenu(LyraDataGridColumnDefinition<TItem> column) =>
        column is { AdvancedFilter: true, FilterType: LyraDataGridColumnFilterType.Date, FilterTemplate: null }
        && IsFilterable(column)
        && !InHeaderMenu
        && !UsesAdvancedFilter;

    /// <summary>
    /// The editor of the header filter menu for a date column: its own choice, else the grid's.
    /// </summary>
    private LyraDataGridDateFilterEditor HeaderMenuDateEditor(LyraDataGridColumnDefinition<TItem> column) =>
        column.HeaderMenuDateFilter ?? grid.HeaderMenuDateFilter;

    private bool ChoosesDateEditor(LyraDataGridColumnDefinition<TItem> column) =>
        InHeaderMenu && column.FilterType == LyraDataGridColumnFilterType.Date;

    /// <summary>
    /// Whether a date column shows its typed field: in the inline row and its popovers always, in the header menu
    /// unless the column holds the range alone.
    /// </summary>
    public bool ShowsDateText(LyraDataGridColumnDefinition<TItem> column) =>
        !ChoosesDateEditor(column) || HeaderMenuDateEditor(column) == LyraDataGridDateFilterEditor.Single;

    /// <summary>
    /// Whether a date column's editor holds its From and To range. In the header menu, the range is the editor
    /// unless the column picks the typed field. In the inline row, the advanced mode popover holds it under the
    /// typed field only for a column with <c>AdvancedFilter</c>; the row itself never does (its calendar menu
    /// is separate, see <see cref="ShowsRangeMenu"/>). Asked only for a column whose filter type is Date.
    /// </summary>
    public bool HoldsRange(LyraDataGridColumnDefinition<TItem> column, bool inPanel) =>
        InHeaderMenu
            ? HeaderMenuDateEditor(column) == LyraDataGridDateFilterEditor.Range
            : inPanel && column.AdvancedFilter;

    /// <summary>
    /// Whether this column's editor is the two-condition one of the advanced mode. A checkable list,
    /// a date range and a date already express their whole condition (any of these values, between
    /// these dates, within this period), so they keep their single editor and apply as they change, in
    /// every mode.
    /// </summary>
    internal bool UsesAdvancedEditor(LyraDataGridColumnDefinition<TItem> column) =>
        UsesAdvancedFilter && !HasSelfContainedEditor(column);

    internal bool ShowsOperatorSelectorFor(LyraDataGridColumnDefinition<TItem> column) =>
        ShowsOperatorSelector && !HasSelfContainedEditor(column);

    private static bool HasSelfContainedEditor(LyraDataGridColumnDefinition<TItem> column) =>
        column.FilterTemplate is null
        && column.FilterType is LyraDataGridColumnFilterType.MultiSelect or LyraDataGridColumnFilterType.DateRange or LyraDataGridColumnFilterType.Date;

    internal bool IsOneConditionPanel(LyraDataGridColumnDefinition<TItem> column) =>
        !UsesAdvancedEditor(column) && !HasSelfContainedEditor(column);

    /// <summary>
    /// In a popover, a one-condition editor puts its operator on the first line and its value with
    /// the square clear action on the second; the two-condition editor and the self-contained ones
    /// (a list, a range) stack their parts.
    /// </summary>
    internal string FilterEditorClass(LyraDataGridColumnDefinition<TItem> column, bool inPanel) => !inPanel
        ? "lyra-data-grid__filter-editor"
        : IsOneConditionPanel(column)
            ? "lyra-data-grid__filter-editor lyra-data-grid__filter-editor--panel lyra-data-grid__filter-editor--row"
            : "lyra-data-grid__filter-editor lyra-data-grid__filter-editor--panel";

    internal IReadOnlyList<LyraDataGridFilterOperator> OperatorsFor(LyraDataGridColumnDefinition<TItem> column) =>
        GridFilterOperators<TItem>.OperatorsFor(column);

    internal GridColumnFilter DraftOf(LyraDataGridColumnDefinition<TItem> column) => grid.Query.DraftOf(column);

    internal string FilterValue(LyraDataGridColumnDefinition<TItem> column) => DraftOf(column).Value;

    internal string SecondFilterValue(LyraDataGridColumnDefinition<TItem> column) => DraftOf(column).SecondValue;

    internal string FilterId(LyraDataGridColumnDefinition<TItem> column) => $"{grid.BaseId}-filter-{column.Key}";

    /// <summary>
    /// Whether the value editor of the column is a form control a label can point to: a MultiSelect
    /// without its search box is a summary or a list, named by its content or its own label instead.
    /// </summary>
    internal static bool HasLabelableControl(LyraDataGridColumnDefinition<TItem> column) =>
        column.FilterType != LyraDataGridColumnFilterType.MultiSelect || column.FilterSearchable;

    internal string HeaderFilterId(LyraDataGridColumnDefinition<TItem> column) => $"{FilterId(column)}-menu";

    /// <summary>What the advanced filter trigger reads: the applied condition, or the placeholder.</summary>
    public string FilterSummary(LyraDataGridColumnDefinition<TItem> column)
    {
        if (!grid.Query.Filters.TryGetValue(column.Key, out var filter) || !filter.IsActive)
        {
            return grid.Text("GridFilterPlaceholder");
        }

        var first = filter.HasFirst ? Condition(filter.Operator, filter.Value) : null;
        var second = filter.HasSecond ? Condition(filter.SecondOperator, filter.SecondValue) : null;
        return first is not null && second is not null
            ? $"{first} {LogicalLabel(filter.LogicalOperator).ToLower(CultureInfo.CurrentCulture)} {second}"
            : first ?? second ?? string.Empty;

        string Condition(LyraDataGridFilterOperator candidate, string value) => GridColumnFilter.IsValueless(candidate)
            ? OperatorLabel(candidate)
            : $"{OperatorLabel(candidate)} {DisplayFilterValue(column, value)}";
    }

    /// <summary>A multi-valued filter travels encoded; the summary shows its values, not the encoding.</summary>
    private static string DisplayFilterValue(LyraDataGridColumnDefinition<TItem> column, string value) => column.FilterType switch
    {
        LyraDataGridColumnFilterType.DateRange => string.Join(" - ", LyraDataGridDateRange.Split(value).Start, LyraDataGridDateRange.Split(value).End),
        LyraDataGridColumnFilterType.Date => LyraDataGridDateText.Format(value, CultureInfo.CurrentCulture),
        _ => string.Join(", ", LyraDataGridFilterValues.Split(value).Select(candidate => CandidateText(column, candidate)))
    };

    /// <summary>What one filter candidate reads as: the column's text for it, or the value itself.</summary>
    internal static string CandidateText(LyraDataGridColumnDefinition<TItem> column, string candidate) =>
        column.FormatFilterValue?.Invoke(candidate) ?? candidate;

    internal string OperatorLabel(LyraDataGridFilterOperator candidate) => candidate switch
    {
        LyraDataGridFilterOperator.Contains => grid.Text("GridFilterContains"),
        LyraDataGridFilterOperator.DoesNotContain => grid.Text("GridFilterDoesNotContain"),
        LyraDataGridFilterOperator.Equals => grid.Text("GridFilterEquals"),
        LyraDataGridFilterOperator.NotEquals => grid.Text("GridFilterNotEquals"),
        LyraDataGridFilterOperator.StartsWith => grid.Text("GridFilterStartsWith"),
        LyraDataGridFilterOperator.EndsWith => grid.Text("GridFilterEndsWith"),
        LyraDataGridFilterOperator.GreaterThan => grid.Text("GridFilterGreaterThan"),
        LyraDataGridFilterOperator.GreaterThanOrEquals => grid.Text("GridFilterGreaterThanOrEquals"),
        LyraDataGridFilterOperator.LessThan => grid.Text("GridFilterLessThan"),
        LyraDataGridFilterOperator.LessThanOrEquals => grid.Text("GridFilterLessThanOrEquals"),
        LyraDataGridFilterOperator.IsNull => grid.Text("GridFilterIsNull"),
        LyraDataGridFilterOperator.IsNotNull => grid.Text("GridFilterIsNotNull"),
        LyraDataGridFilterOperator.IsEmpty => grid.Text("GridFilterIsEmpty"),
        _ => grid.Text("GridFilterIsNotEmpty")
    };

    internal string LogicalLabel(LyraDataGridLogicalOperator candidate) => candidate == LyraDataGridLogicalOperator.Or
        ? grid.Text("GridFilterOr")
        : grid.Text("GridFilterAnd");

    /// <summary>
    /// Distinct string values for a Select/Combo filter, read from the locally held items. A remote
    /// grid only ever sees the current page, so Select/Combo on such a grid is a known limitation
    /// rather than a silent wrong answer.
    /// </summary>
    public IReadOnlyList<string> DistinctFilterValues(LyraDataGridColumnDefinition<TItem> column) =>
        column.FilterValues is { } declared
            // Declared values keep their order, as an enum's members do: a host lists them in their own
            // sense (severity, workflow), which an alphabetical sort would break.
            ? declared.Where(value => !string.IsNullOrEmpty(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray()
            : DerivedFilterValues(column);

    /// <summary>
    /// A column reading an enum offers every member, in declaration order, whatever rows are held:
    /// a remote grid only holds a page, and a member absent from it is still a valid choice.
    /// </summary>
    private IReadOnlyList<string> DerivedFilterValues(LyraDataGridColumnDefinition<TItem> column) => column.EnumType is { } enumType
        ? Enum.GetNames(enumType)
        : ValuesOfRows(column);

    /// <summary>
    /// The distinct texts the column reads from the rows, sorted. Reading every row at each render is what
    /// made a large grid slow, so they are kept until the rows may have changed: another list or another
    /// count, or <see cref="ForgetValues"/>.
    /// </summary>
    private IReadOnlyList<string> ValuesOfRows(LyraDataGridColumnDefinition<TItem> column)
    {
        var items = grid.Items;
        var reread = false;
        if (_derivedValues.TryGetValue(column.Key, out var held) && ReferenceEquals(held.Items, items) && held.Count == items.Count)
        {
            // A column hands over the accessor of a new host render after the filter was drawn with the
            // previous one, so another accessor reads the rows once more. Once only: a column declared in a
            // loop brings a new one at every render of the grid.
            if (held.Reread || held.Read.Equals(column.Value))
            {
                return held.Values;
            }

            reread = true;
        }

        var values = items
            .Select(item => column.Value(item)?.ToString())
            .Where(value => !string.IsNullOrEmpty(value))
            .Select(value => value!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        _derivedValues[column.Key] = new(items, items.Count, column.Value, reread, values);
        return values;
    }

    /// <summary>
    /// The values are read from the rows again: new parameters of the host (rows changed in place), another
    /// set of columns, or a row edit saved or cancelled. A sort, a filter or a page change nothing to them.
    /// </summary>
    public void ForgetValues() => _derivedValues.Clear();

    private sealed record DerivedValues(
        IReadOnlyList<TItem> Items, int Count, Func<TItem, object?> Read, bool Reread, IReadOnlyList<string> Values);

    internal Task FilterValueChangedAsync(LyraDataGridColumnDefinition<TItem> column, string value) =>
        StageAsync(column, DraftOf(column) with { Value = value });

    internal Task SecondFilterValueChangedAsync(LyraDataGridColumnDefinition<TItem> column, string value) =>
        StageAsync(column, DraftOf(column) with { SecondValue = value });

    internal Task FilterOperatorChangedAsync(LyraDataGridColumnDefinition<TItem> column, string? value) =>
        StageAsync(column, DraftOf(column) with { Operator = GridFilterOperators<TItem>.Parse(value, column.FilterOperator) });

    internal Task SecondFilterOperatorChangedAsync(LyraDataGridColumnDefinition<TItem> column, string? value) =>
        StageAsync(column, DraftOf(column) with
        {
            SecondOperator = GridFilterOperators<TItem>.Parse(value, GridFilterOperators<TItem>.DefaultFilter(column).SecondOperator)
        });

    internal Task LogicalOperatorChangedAsync(LyraDataGridColumnDefinition<TItem> column, string? value) =>
        StageAsync(column, DraftOf(column) with
        {
            LogicalOperator = Enum.TryParse<LyraDataGridLogicalOperator>(value, out var parsed) ? parsed : LyraDataGridLogicalOperator.And
        });

    /// <summary>
    /// Stores a pending filter change. In advanced mode it waits for the explicit apply action; in
    /// the other modes it applies immediately.
    /// </summary>
    private Task StageAsync(LyraDataGridColumnDefinition<TItem> column, GridColumnFilter filter)
    {
        grid.Query.Stage(column, filter);
        return UsesAdvancedEditor(column) ? Task.CompletedTask : ApplyFilterAsync(column);
    }

    internal async Task ApplyFilterAsync(LyraDataGridColumnDefinition<TItem> column)
    {
        grid.Query.Commit(column);
        await grid.View.QueryChangedAsync();
    }

    internal async Task ClearFilterAsync(LyraDataGridColumnDefinition<TItem> column)
    {
        grid.Query.Clear(column);
        await grid.View.QueryChangedAsync();
    }
}
