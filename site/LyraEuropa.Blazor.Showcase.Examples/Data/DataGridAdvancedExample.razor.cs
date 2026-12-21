using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>The grid with every feature on, its display settings driven by a row of selectors.</summary>
public partial class DataGridAdvancedExample
{
    // A text column can narrow its operator menu to the conditions that make sense for it.
    private static readonly IReadOnlyList<LyraDataGridFilterOperator> ReferenceOperators =
    [
        LyraDataGridFilterOperator.Contains, LyraDataGridFilterOperator.StartsWith,
        LyraDataGridFilterOperator.EndsWith, LyraDataGridFilterOperator.DoesNotContain
    ];

    private readonly IReadOnlyList<LyraOption<LyraDensity>> _densityOptions =
    [
        new(LyraDensity.Compact, "Compact"),
        new(LyraDensity.Comfortable, "Comfortable"),
        new(LyraDensity.Spacious, "Spacious")
    ];

    private readonly IReadOnlyList<LyraOption<LyraDataGridPlacement>> _pagerOptions =
    [
        new(LyraDataGridPlacement.Bottom, "Bottom"),
        new(LyraDataGridPlacement.Top, "Top"),
        new(LyraDataGridPlacement.TopAndBottom, "Top and bottom")
    ];

    private readonly IReadOnlyList<LyraOption<LyraDataGridSelectionMode>> _selectionOptions =
    [
        new(LyraDataGridSelectionMode.None, "None"),
        new(LyraDataGridSelectionMode.Single, "Single"),
        new(LyraDataGridSelectionMode.Multiple, "Multiple")
    ];

    private readonly IReadOnlyList<LyraOption<LyraDataGridFilterMode>> _filterOptions =
    [
        new(LyraDataGridFilterMode.Simple, "Simple"),
        new(LyraDataGridFilterMode.SimpleWithMenu, "Simple with menu"),
        new(LyraDataGridFilterMode.Advanced, "Advanced")
    ];

    private readonly IReadOnlyList<LyraOption<LyraDataGridRowMode>> _editOptions =
    [
        new(LyraDataGridRowMode.Single, "One row at a time"),
        new(LyraDataGridRowMode.Multiple, "Several rows")
    ];

    private readonly IReadOnlyList<LyraOption<LyraDataGridRowMode>> _expandOptions =
    [
        new(LyraDataGridRowMode.Single, "One row at a time"),
        new(LyraDataGridRowMode.Multiple, "Several rows")
    ];

    private readonly IReadOnlyList<LyraOption<LyraDataGridPlacement>> _footerOptions =
    [
        new(LyraDataGridPlacement.Bottom, "Bottom"),
        new(LyraDataGridPlacement.Top, "Top"),
        new(LyraDataGridPlacement.TopAndBottom, "Top and bottom")
    ];

    private readonly IReadOnlyList<LyraOption<LyraDataGridAggregate>> _aggregateOptions =
    [
        new(LyraDataGridAggregate.None, "None"),
        new(LyraDataGridAggregate.Sum, "Sum"),
        new(LyraDataGridAggregate.Average, "Average"),
        new(LyraDataGridAggregate.Min, "Minimum"),
        new(LyraDataGridAggregate.Max, "Maximum"),
        new(LyraDataGridAggregate.Count, "Count")
    ];

    // Grouped by country from the start, so each group closes on its subtotal row.
    private IReadOnlyList<LyraDataGridGroup> _grouping = [new(nameof(CaseRow.Country))];

    private IReadOnlyList<CaseRow> _selection = [];

    private LyraDataGridAggregate _aggregate = LyraDataGridAggregate.Sum;

    private LyraDataGridLines _lines = LyraDataGridLines.Both;

    private LyraDensity _density = LyraDensity.Comfortable;

    private LyraDataGridPlacement _pager = LyraDataGridPlacement.Bottom;

    private LyraDataGridSelectionMode _mode = LyraDataGridSelectionMode.Multiple;

    private LyraDataGridFilterMode _filters = LyraDataGridFilterMode.Advanced;

    private LyraDataGridRowMode _edit = LyraDataGridRowMode.Single;

    private LyraDataGridRowMode _expand = LyraDataGridRowMode.Multiple;

    private LyraDataGridPlacement _footer = LyraDataGridPlacement.Bottom;

    private string? _cellRead;

    // A count is a number of rows, not an amount; a sum reads as the total in the grid footer.
    private string AggregateFormat => _aggregate switch
    {
        LyraDataGridAggregate.Sum => "Total {0:C0}",
        LyraDataGridAggregate.Count => "{0}",
        _ => "{0:C0}"
    };

    private string GroupAggregateFormat => _aggregate == LyraDataGridAggregate.Count ? "{0}" : "{0:C0}";

    // The cell double-clicked, read back as the host of a drill-down would: its column, its row, its value.
    private void ReadCell(LyraDataGridCellMouseEventArgs<CaseRow> cell) =>
        _cellRead = $"Cell {cell.ColumnTitle} of {cell.Item.Reference}: {cell.Value}";
}
