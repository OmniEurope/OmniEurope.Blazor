using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A column whose <c>SortValue</c> orders the rows by something other than the text it shows: the rank
/// text stays what the cells, the multiple-selection filter and the export read.
/// </summary>
public sealed class DataGridSortValueTests : LyraBunitContext
{
    private sealed record Card(string Name, string Rank);

    private static readonly string[] Tiers = ["S", "A", "B", "C"];

    // Alphabetical order of the ranks (A, B, C, S) differs from the tier order (S, A, B, C).
    private static readonly IReadOnlyList<Card> Cards = [new("one", "B"), new("two", "S"), new("three", "C"), new("four", "A")];

    public DataGridSortValueTests() =>
        JSInterop.SetupModule(LyraModules.DocumentEditor).SetupVoid("download", _ => true).SetVoidResult();

    private IRenderedComponent<LyraDataGrid<Card>> RenderGrid(bool withSortValue, Action<ComponentParameterCollectionBuilder<LyraDataGrid<Card>>>? more = null)
    {
        RenderFragment columns = builder =>
        {
            DataGridTestSetup.PropertyColumn<Card>(builder, 0, nameof(Card.Name), "Nom", (nameof(LyraDataGridColumn<Card>.Key), "name"));

            builder.OpenComponent<LyraDataGridColumn<Card>>(4);
            builder.AddComponentParameter(5, nameof(LyraDataGridColumn<Card>.Key), "rank");
            builder.AddComponentParameter(6, nameof(LyraDataGridColumn<Card>.Title), "Rang");
            builder.AddComponentParameter(7, nameof(LyraDataGridColumn<Card>.Value), (Func<Card, object?>)(card => card.Rank));
            builder.AddComponentParameter(8, nameof(LyraDataGridColumn<Card>.Filterable), true);
            builder.AddComponentParameter(9, nameof(LyraDataGridColumn<Card>.FilterType), LyraDataGridColumnFilterType.MultiSelect);
            if (withSortValue)
            {
                builder.AddComponentParameter(10, nameof(LyraDataGridColumn<Card>.SortValue), (Func<Card, IComparable?>)(card => Array.IndexOf(Tiers, card.Rank)));
            }

            builder.CloseComponent();
        };

        return Render<LyraDataGrid<Card>>(parameters =>
        {
            parameters
                .Add(component => component.Items, Cards)
                .Add(component => component.KeyOf, card => card.Name)
                .Add(component => component.FilterPlacement, LyraDataGridFilterPlacement.HeaderMenu)
                .Add(component => component.Columns, columns);
            more?.Invoke(parameters);
        });
    }

    private static string[] Ranks(IRenderedComponent<LyraDataGrid<Card>> grid) =>
        [.. grid.FindAll("tbody tr td[data-lyra-col='rank']").Select(cell => cell.TextContent.Trim())];

    private static void ClickRankSort(IRenderedComponent<LyraDataGrid<Card>> grid) =>
        grid.Find("th[data-lyra-col='rank'] .lyra-data-grid__sort").Click();

    [Fact]
    public void SortValue_OrdersByPositionAscendingThenDescending_AndCellsKeepTheText()
    {
        var grid = RenderGrid(withSortValue: true);

        ClickRankSort(grid);
        Assert.Equal(["S", "A", "B", "C"], Ranks(grid));

        ClickRankSort(grid);
        Assert.Equal(["C", "B", "A", "S"], Ranks(grid));
    }

    [Fact]
    public void WithoutSortValue_TheColumnStillSortsByItsValue()
    {
        var grid = RenderGrid(withSortValue: false);

        ClickRankSort(grid);
        Assert.Equal(["A", "B", "C", "S"], Ranks(grid));
    }

    [Fact]
    public void SortValue_LeavesTheMultiSelectOptionsReadingTheText()
    {
        var grid = RenderGrid(withSortValue: true);

        var labels = grid.FindAll("th[data-lyra-col='rank'] .lyra-multi-select__option").Select(option => option.TextContent.Trim()).ToArray();
        Assert.Equal(4, labels.Length);
        Assert.All(labels, label => Assert.Contains(label, new[] { "S", "A", "B", "C" }));
    }

    [Fact]
    public async Task SortValue_LeavesTheExportReadingTheText()
    {
        LyraTableExportDocument? exported = null;
        var grid = RenderGrid(withSortValue: true, parameters => parameters.ExportingCsvOnlyTo(document => exported = document));

        ClickRankSort(grid);
        await grid.Find(".lyra-data-grid__export-button").ClickAsync(new());

        var rank = exported!.Columns.Select(column => column.Title).ToList().IndexOf("Rang");
        Assert.Equal(["S", "A", "B", "C"], exported.Rows.Select(row => row[rank].Text).ToArray());
    }
}
