using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>Typed column filters: a number read through a function, and a narrowed operator menu.</summary>
public sealed class DataGridTypedFilterTests : LyraBunitContext
{
    private sealed record Row(int Number, string Name);

    private static readonly Row[] Rows = [new(1, "Alpha"), new(12, "Beta"), new(28, "Gamma")];

    private static readonly IReadOnlyList<LyraDataGridFilterOperator> TextOperators =
    [
        LyraDataGridFilterOperator.Contains, LyraDataGridFilterOperator.StartsWith,
        LyraDataGridFilterOperator.EndsWith, LyraDataGridFilterOperator.DoesNotContain,
        // Not a text operator: dropped instead of offered.
        LyraDataGridFilterOperator.GreaterThan
    ];

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid() => Render<LyraDataGrid<Row>>(parameters => parameters
        .Add(grid => grid.Items, Rows)
        .Add(grid => grid.FilterPlacement, LyraDataGridFilterPlacement.Row)
        .Add(grid => grid.Filterable, true)
        .Add(grid => grid.FilterMode, LyraDataGridFilterMode.SimpleWithMenu)
        .Add(grid => grid.Columns, (RenderFragment)(builder =>
        {
            DataGridTestSetup.ValueColumn<Row>(builder, 0, "number", row => row.Number, (nameof(LyraDataGridColumn<Row>.Title), "N°"), (nameof(LyraDataGridColumn<Row>.Filterable), true), (nameof(LyraDataGridColumn<Row>.FilterType), LyraDataGridColumnFilterType.Number));
            DataGridTestSetup.PropertyColumn<Row>(builder, 10, nameof(Row.Name), "Name", (nameof(LyraDataGridColumn<Row>.Key), "name"), (nameof(LyraDataGridColumn<Row>.Filterable), true), (nameof(LyraDataGridColumn<Row>.FilterOperators), TextOperators));
        })));

    [Fact]
    public void Number_filter_is_a_number_input_that_starts_on_contains_then_offers_the_ordered_operators()
    {
        var grid = RenderGrid();
        var cell = grid.Find("thead td[data-lyra-col='number']");
        var input = cell.QuerySelector("input.lyra-data-grid__filter")!;
        Assert.Equal("number", input.GetAttribute("type"));
        var options = cell.QuerySelectorAll(".lyra-data-grid__filter-operator option");
        var operators = options.Select(option => option.GetAttribute("value")).ToArray();
        // The figure as shown comes first and is what an untouched filter selects: never an empty operator.
        Assert.Equal(nameof(LyraDataGridFilterOperator.Contains), operators[0]);
        Assert.Equal(nameof(LyraDataGridFilterOperator.Contains), options.Single(option => option.HasAttribute("selected")).GetAttribute("value"));
        Assert.Contains(nameof(LyraDataGridFilterOperator.GreaterThan), operators);
        Assert.DoesNotContain(nameof(LyraDataGridFilterOperator.StartsWith), operators);

        grid.Find("thead td[data-lyra-col='number'] input.lyra-data-grid__filter").Input("2");
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
        grid.Find("thead td[data-lyra-col='number'] input.lyra-data-grid__filter").Input(string.Empty);

        grid.Find("thead td[data-lyra-col='number'] .lyra-data-grid__filter-operator").Change(nameof(LyraDataGridFilterOperator.GreaterThan));
        grid.Find("thead td[data-lyra-col='number'] input.lyra-data-grid__filter").Input("10");
        Assert.Equal(2, grid.FindAll("tbody tr").Count);
    }

    [Fact]
    public void Text_column_offers_only_its_chosen_operators_in_their_order()
    {
        var grid = RenderGrid();
        var operators = grid.FindAll("thead td[data-lyra-col='name'] .lyra-data-grid__filter-operator option")
            .Select(option => option.GetAttribute("value") ?? string.Empty).ToArray();
        Assert.Equal<string>(
            [nameof(LyraDataGridFilterOperator.Contains), nameof(LyraDataGridFilterOperator.StartsWith),
             nameof(LyraDataGridFilterOperator.EndsWith), nameof(LyraDataGridFilterOperator.DoesNotContain)],
            operators);
    }
}
