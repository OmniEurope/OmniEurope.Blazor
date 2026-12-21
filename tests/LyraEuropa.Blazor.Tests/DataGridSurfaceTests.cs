using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Covers the grid surface consuming applications actually use.
/// </summary>
public sealed class DataGridSurfaceTests : LyraBunitContext
{
    [Fact]
    public void Loading_template_stays_inside_the_table_below_its_header()
    {
        var grid = Render<LyraDataGrid<string>>(parameters => parameters
            .Add(component => component.Busy, true)
            .Add(component => component.LoadingContent, builder => builder.AddContent(0, "Brand loading")));

        Assert.NotEmpty(grid.FindAll("thead th"));
        Assert.Equal("Brand loading", grid.Find("tbody .lyra-data-grid__state--loading").TextContent);
        Assert.Equal("true", grid.Find(".lyra-data-grid").GetAttribute("aria-busy"));
        // No veil over it while the rows load: it hid the headers the markup keeps.
        Assert.Empty(grid.FindAll(".lyra-data-grid__preparation"));
        Assert.DoesNotContain("lyra-data-grid--preparing", grid.Find(".lyra-data-grid").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void PropertyAccessor_ReadsNestedPathsAndToleratesNullLinks()
    {
        var accessor = GridPropertyAccessor.Create<Order>("Customer.Name");

        Assert.NotNull(accessor);
        Assert.Equal("Alice", accessor!(new Order(1, new Customer("Alice"), 12.5m)));
        Assert.Null(accessor(new Order(2, null, 0m)));
        Assert.Null(GridPropertyAccessor.Create<Order>("Nope.Nope"));
        Assert.Null(GridPropertyAccessor.Create<Order>(null));
    }

    [Fact]
    public void Column_DeclaredByPropertyAndFormatStringRendersTheFormattedValue()
    {
        var grid = Render<DataGridSurfaceTestHost>();

        var cells = grid.FindAll("tbody tr td");
        Assert.Contains(cells, cell => cell.TextContent.Contains("Alice", StringComparison.Ordinal));
        Assert.Contains(cells, cell => cell.TextContent.Contains("12,50", StringComparison.Ordinal));
    }

    [Fact]
    public void Column_WithoutAnExplicitKeyFallsBackToItsProperty()
    {
        var grid = Render<DataGridSurfaceTestHost>();

        Assert.Equal("customer", grid.FindAll("thead th[data-lyra-col]")[0].GetAttribute("data-lyra-col"));
        Assert.Equal("Total", grid.FindAll("thead th[data-lyra-col]")[1].GetAttribute("data-lyra-col"));
    }

    [Fact]
    public void Column_SortOrderAppliesTheInitialSort()
    {
        var grid = Render<DataGridSurfaceTestHost>();

        Assert.Equal("descending", grid.FindAll("thead th[data-lyra-col]")[1].GetAttribute("aria-sort"));
        Assert.Contains("30,00", grid.FindAll("tbody tr")[0].TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LyraDataGridFilterOperator.Equals, "Alice", true)]
    [InlineData(LyraDataGridFilterOperator.NotEquals, "Alice", false)]
    [InlineData(LyraDataGridFilterOperator.DoesNotContain, "zz", true)]
    [InlineData(LyraDataGridFilterOperator.StartsWith, "Al", true)]
    [InlineData(LyraDataGridFilterOperator.EndsWith, "ce", true)]
    [InlineData(LyraDataGridFilterOperator.IsNotEmpty, "", true)]
    [InlineData(LyraDataGridFilterOperator.IsEmpty, "", false)]
    public void FilterOperators_MatchTheExpectedValues(LyraDataGridFilterOperator candidate, string filter, bool expected) =>
        Assert.Equal(expected, GridProjection<string>.MatchesFilter("Alice", filter, candidate, StringComparison.CurrentCultureIgnoreCase));

    [Fact]
    public void FilterOperators_HonourCaseSensitivity()
    {
        Assert.True(GridProjection<string>.MatchesFilter("Alice", "alice", LyraDataGridFilterOperator.Equals, StringComparison.CurrentCultureIgnoreCase));
        Assert.False(GridProjection<string>.MatchesFilter("Alice", "alice", LyraDataGridFilterOperator.Equals, StringComparison.CurrentCulture));
    }

    [Fact]
    public void Grid_FiltersOnTheOperatorPickedInTheMenu()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.FilterMode, LyraDataGridFilterMode.SimpleWithMenu));

        grid.Find(".lyra-data-grid__filter-operator").Change(nameof(LyraDataGridFilterOperator.Equals));
        grid.Find(".lyra-data-grid__filter").Input("Bob");

        Assert.Single(grid.FindAll("tbody tr"));
        Assert.Contains("Bob", grid.Find("tbody tr").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Grid_AdvancedFilterWaitsForTheApplyAction()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.FilterMode, LyraDataGridFilterMode.Advanced));

        grid.Find(".lyra-data-grid__filter").Input("Bob");
        Assert.Equal(3, grid.FindAll("tbody tr").Count);

        grid.Find(".lyra-data-grid__filter-apply").Click();
        Assert.Single(grid.FindAll("tbody tr"));

        grid.Find(".lyra-data-grid__filter-clear").Click();
        Assert.Equal(3, grid.FindAll("tbody tr").Count);
    }

    [Fact]
    public void Grid_GroupsByColumnKeyAndCollapsesAGroup()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.AllowGrouping, true)
            .Add(component => component.ShowGroupPanel, true));

        Assert.Empty(grid.FindAll(".lyra-data-grid__group"));

        grid.Find(".lyra-data-grid__group-toggle").Click();

        var headers = grid.FindAll(".lyra-data-grid__group");
        // Alice appears twice and the rows are ordered by group value, so two groups open.
        Assert.Equal(2, headers.Count);
        Assert.Contains("Client", grid.Find(".lyra-data-grid__group-chip").TextContent, StringComparison.Ordinal);

        headers[0].QuerySelector(".lyra-data-grid__group-expand")!.Click();

        Assert.Single(grid.FindAll("tbody tr[data-lyra-row-index]"));

        // A second click reopens the group.
        grid.FindAll(".lyra-data-grid__group")[0].QuerySelector(".lyra-data-grid__group-expand")!.Click();
        Assert.Equal(3, grid.FindAll("tbody tr[data-lyra-row-index]").Count);

        // The chip's remove action ungroups the column, as the header toggle would.
        grid.Find(".lyra-data-grid__group-remove").Click();
        Assert.Empty(grid.FindAll(".lyra-data-grid__group"));
        Assert.Empty(grid.Instance.Groups);
    }

    [Fact]
    public void Grid_RowRenderCanStyleARowAndVetoItsSelection()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.SelectionMode, LyraDataGridSelectionMode.Multiple)
            .Add(component => component.RowRender, args =>
            {
                args.Class = "flagged";
                args.Selectable = args.Index != 0;
            }));

        Assert.All(grid.FindAll("tbody tr[data-lyra-row-index]"), row =>
            Assert.Contains("flagged", row.GetAttribute("class") ?? string.Empty, StringComparison.Ordinal));
        Assert.True(grid.FindAll("tbody input[type=checkbox]")[0].HasAttribute("disabled"));
    }

    [Fact]
    public void Grid_ShowsThePagingSummaryAndTheRequestedPageSizes()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.PageSize, 2)
            .Add(component => component.ShowPagingSummary, true)
            .Add(component => component.PageSizeOptions, new[] { 2, 5 }));

        Assert.Contains("1", grid.Find(".lyra-data-grid__summary").TextContent, StringComparison.Ordinal);
        Assert.Equal(2, grid.FindAll(".lyra-pager__page-size option").Count);

        grid.Find(".lyra-pager__page-size").Change("5");

        Assert.Equal(5, grid.Instance.PageSize);
    }

    [Fact]
    public void Grid_PagingSummary_ReadsTheLocalizedRange()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.PageSize, 2)
            .Add(component => component.ShowPagingSummary, true));

        Assert.Equal("1 à 2 sur 3", grid.Find(".lyra-data-grid__summary").TextContent);
    }

    [Fact]
    public void Grid_AllowFlagsSuppressSortingFilteringAndPaging()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.PageSize, 1)
            .Add(component => component.AllowSorting, false)
            .Add(component => component.Filterable, false)
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.All));

        Assert.Empty(grid.FindAll(".lyra-data-grid__sort"));
        Assert.Empty(grid.FindAll(".lyra-data-grid__filter"));
        Assert.Empty(grid.FindAll(".lyra-pager"));
        Assert.Equal(3, grid.FindAll("tbody tr").Count);

        // The whole header cell carries the sort handler: on a grid that does not sort, a click is turned away.
        var order = grid.Find("tbody").TextContent;
        grid.Find("th[data-lyra-col=\"customer\"]").Click();
        Assert.Null(grid.Find("th[data-lyra-col=\"customer\"]").GetAttribute("aria-sort"));
        Assert.Equal(order, grid.Find("tbody").TextContent);
    }

    [Fact]
    public void Grid_ProjectsGridLinesDensityAndResponsiveAsClassesOnly()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.GridLines, LyraDataGridLines.Both)
            .Add(component => component.Density, LyraDensity.Compact)
            .Add(component => component.Responsive, true));

        var root = grid.Find(".lyra-data-grid");
        Assert.Contains("lyra-data-grid--lines-both", root.GetAttribute("class") ?? string.Empty, StringComparison.Ordinal);
        Assert.Contains("lyra-data-grid--responsive", root.GetAttribute("class") ?? string.Empty, StringComparison.Ordinal);
        Assert.Equal("compact", root.GetAttribute("data-lyra-density"));
        Assert.DoesNotContain("style=", grid.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Grid_WithoutADensity_WritesNone_AndSoFollowsTheDensityOfItsThemeScope()
    {
        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Density, LyraDensity.Compact)
            .AddChildContent<DataGridSurfaceTestHost>());

        var root = scope.Find(".lyra-data-grid");

        Assert.False(root.HasAttribute("data-lyra-density"));
        // The nearest data-lyra-density up the tree governs the grid's row height and padding (the stylesheet
        // reads it as an inherited custom property): here the scope's, not a comfortable one of the grid.
        var governing = root.Closest("[data-lyra-density]");
        Assert.NotNull(governing);
        Assert.Equal("compact", governing.GetAttribute("data-lyra-density"));
        Assert.Contains("lyra-theme-scope", governing.ClassList);
    }

    [Fact]
    public void Grid_WithADensityOfItsOwn_KeepsItInsideAThemeScope()
    {
        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Density, LyraDensity.Compact)
            .AddChildContent<DataGridSurfaceTestHost>(grid => grid.Add(component => component.Density, LyraDensity.Spacious)));

        var root = scope.Find(".lyra-data-grid");

        Assert.Equal("spacious", root.GetAttribute("data-lyra-density"));
        // The grid is its own nearest density, ahead of the compact scope around it.
        Assert.Contains("lyra-data-grid", root.Closest("[data-lyra-density]")!.ClassList);
    }
    [Fact]
    public void Grid_TracksItsOwnEditStateInSingleEditMode()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.EditMode, LyraDataGridRowMode.Single));

        grid.FindAll(".lyra-data-grid__actions button")[0].Click();
        Assert.Single(grid.FindAll(".surface-edit"));

        grid.FindAll("tbody tr")[1].QuerySelectorAll(".lyra-data-grid__actions button")[0].Click();
        Assert.Single(grid.FindAll(".surface-edit"));
    }

    [Fact]
    public void Grid_CountOverridesTheLocalTotalForPaging()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.PageSize, 2)
            .Add(component => component.Count, 40)
            .Add(component => component.ShowPagingSummary, true));

        Assert.Contains("40", grid.Find(".lyra-data-grid__summary").TextContent, StringComparison.Ordinal);
        Assert.NotEmpty(grid.FindAll(".lyra-pager"));
    }

    [Fact]
    public void PropertyAccessor_NullLinkBeforeAValueTypeYieldsNull_NotItsDefault()
    {
        var age = GridPropertyAccessor.Create<Holder>("Account.Age");
        var nullableAge = GridPropertyAccessor.Create<Holder>("Account.Bonus");

        Assert.NotNull(age);
        Assert.Equal(42, age!(new Holder(new Account(42, 3))));
        Assert.Null(age(new Holder(null)));
        Assert.Null(nullableAge!(new Holder(null)));
        Assert.Null(age(null!));
    }

    public sealed record Customer(string Name);

    public sealed record Order(int Id, Customer? Customer, decimal Total);

    public sealed record Account(int Age, int? Bonus);

    public sealed record Holder(Account? Account);
}
