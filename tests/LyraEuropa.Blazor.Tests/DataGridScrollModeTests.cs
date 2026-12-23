using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The grid's single scroll setting (<see cref="LyraDataGrid{TItem}.ScrollMode"/>), its case rule for
/// filters (<see cref="LyraDataGrid{TItem}.CaseSensitiveFilters"/>) and its fixed row height, each
/// driven through the rendered grid.
/// </summary>
public sealed class DataGridScrollModeTests : LyraBunitContext
{
    private const string GridModule = LyraModules.Grid;

    // <paramref name="count"/> numbers, ten to a page, the scripts answering anything.
    private IRenderedComponent<LyraDataGrid<int>> RenderTenPerPage(int count, Action<ComponentParameterCollectionBuilder<LyraDataGrid<int>>>? more = null)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;

        return Render<LyraDataGrid<int>>(parameters =>
        {
            parameters
                .Add(component => component.Items, Enumerable.Range(0, count).ToArray())
                .Add(component => component.PageSize, 10);
            more?.Invoke(parameters);
        });
    }

    // Five thousand numbers in a virtual window of 36 px rows, the grid module recorded.
    private (BunitJSModuleInterop Module, IRenderedComponent<LyraDataGrid<int>> Grid) RenderVirtualFiveThousand(bool fixedRowHeight)
    {
        var module = JSInterop.SetupModule(GridModule);
        module.Mode = JSRuntimeMode.Loose;

        var grid = Render<LyraDataGrid<int>>(parameters =>
        {
            parameters
                .Add(component => component.Items, Enumerable.Range(0, 5_000).ToArray())
                .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
                .Add(component => component.EstimatedRowHeight, 36d);
            if (fixedRowHeight)
                parameters.Add(component => component.FixedRowHeight, true);
        });
        return (module, grid);
    }

    [Fact]
    public void Paged_IsTheDefault_AndRendersOnePageUnderAPager()
    {
        var grid = RenderTenPerPage(25);

        Assert.Equal(LyraDataGridScrollMode.Paged, grid.Instance.ScrollMode);
        Assert.Equal(10, grid.FindAll("tbody tr[data-lyra-row-index]").Count);
        Assert.NotEmpty(grid.FindAll(".lyra-pager"));
    }

    [Fact]
    public void Virtual_RendersAWindowOfTheWholeCount_WithoutAPager()
    {
        var grid = RenderTenPerPage(10_000, parameters => parameters
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
            .Add(component => component.EstimatedRowHeight, 40d));

        Assert.InRange(grid.FindAll("tbody tr[data-lyra-row-index]").Count, 1, 64);
        Assert.Equal("10000", grid.Find("table").GetAttribute("aria-rowcount"));
        Assert.Empty(grid.FindAll(".lyra-pager"));
    }

    [Fact]
    public void All_RendersEveryRow_WithoutPagerOrWindow()
    {
        var grid = RenderTenPerPage(25, parameters => parameters
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.All));

        Assert.Equal(25, grid.FindAll("tbody tr[data-lyra-row-index]").Count);
        Assert.Empty(grid.FindAll(".lyra-pager"));
        Assert.Contains(">24</td>", grid.Markup, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 1)]
    public void CaseSensitiveFilters_DecidesWhetherCapitalsMatter(bool caseSensitive, int expected)
    {
        var grid = Render<LyraDataGrid<City>>(parameters => parameters
            .Add(component => component.Items, [new City(1, "Paris"), new City(2, "paris"), new City(3, "Lyon")])
            .Add(component => component.CaseSensitiveFilters, caseSensitive)
            .Add(component => component.Columns, (RenderFragment)(builder =>
            {
                DataGridTestSetup.ValueColumn<City>(builder, 0, "name", city => city.Name, (nameof(LyraDataGridColumn<City>.Title), "Ville"), (nameof(LyraDataGridColumn<City>.Filterable), true));
            })));

        grid.Find(".lyra-data-grid__filter").Input("Paris");

        Assert.Equal(expected, grid.FindAll("tbody tr[data-lyra-row-index]").Count);
        Assert.Equal(StringComparison.CurrentCultureIgnoreCase, LyraDataGridFilterText.Comparison(false));
        Assert.Equal(StringComparison.CurrentCulture, LyraDataGridFilterText.Comparison(true));
    }

    [Fact]
    public void FixedRowHeight_UsesTheEstimateAsTheRowHeight_AndStopsMeasuringRows()
    {
        var (module, grid) = RenderVirtualFiveThousand(fixedRowHeight: true);

        grid.WaitForAssertion(() =>
        {
            // The second argument of sync says whether rows are to be measured; the spacers follow it.
            var sync = module.Invocations["sync"][0];
            Assert.Equal(false, sync.Arguments[1]);
            Assert.Equal(4, sync.Arguments.Count);
            Assert.Equal(36d, module.Invocations["applyRowHeight"][0].Arguments[1]);
        });
        Assert.Contains("lyra-data-grid--fixed-row-height", grid.Find(".lyra-data-grid").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutFixedRowHeight_RowsAreMeasured_AndNoRowHeightIsImposed()
    {
        var (module, grid) = RenderVirtualFiveThousand(fixedRowHeight: false);

        grid.WaitForAssertion(() => Assert.Equal(true, module.Invocations["sync"][0].Arguments[1]));
        Assert.DoesNotContain("lyra-data-grid--fixed-row-height", grid.Find(".lyra-data-grid").ClassName, StringComparison.Ordinal);
        Assert.All(module.Invocations["applyRowHeight"], call => Assert.Null(call.Arguments[1]));
    }

    [Fact]
    public void Cards_and_tiles_count_border_and_padding_inside_their_size()
    {
        // A tile stretched to its column (height: 100%) overflowed by its border and padding and ate
        // the gap to the next block (recette R2-006).
        var tiles = ShippedLookTests.Body(".lyra-card, .lyra-settings-tile, .lyra-stat-tile");

        Assert.Equal("border-box", ShippedLookTests.Value(tiles, "box-sizing"));
    }

    [Fact]
    public void A_fixed_row_is_exactly_the_declared_height_padding_and_rule_included()
    {
        // The scroll total is computed from the declared height: a cell that added its padding and its
        // rule on top of it made every row taller than the spacers count.
        var cell = ShippedLookTests.Body(".lyra-data-grid--fixed-row-height tbody tr:not(.lyra-data-grid__spacer),\n.lyra-data-grid--fixed-row-height tbody tr:not(.lyra-data-grid__spacer) td");

        Assert.Equal("var(--lyra-row-height)", ShippedLookTests.Value(cell, "block-size"));
        Assert.Equal("border-box", ShippedLookTests.Value(cell, "box-sizing"));
    }

    [Fact]
    public void The_sticky_header_is_opaque_whatever_the_fill_of_the_frame()
    {
        // Under a theme whose grid frame is translucent, the rows scrolling under the header must not
        // show through its titles: the surface colour, which no theme makes translucent, sits behind them.
        var header = ShippedLookTests.Body(".lyra-data-grid__table thead");

        Assert.Equal("sticky", ShippedLookTests.Value(header, "position"));
        Assert.Equal("var(--lyra-color-surface)", ShippedLookTests.Value(header, "background"));
    }

    public sealed record City(int Id, string Name);
}
