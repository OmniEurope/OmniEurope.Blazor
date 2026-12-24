using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class DataGridComponentTests : LyraBunitContext
{
    [Fact]
    public void FillAvailableHeight_DefaultsToTenCompactRows()
    {
        var grid = Render<LyraDataGrid<int>>();

        Assert.Equal("60dvh", grid.Instance.MinHeight);
        Assert.False(grid.Instance.FillAvailableHeight);
    }

    [Fact]
    public void DataGridColumn_ReregistersWhenItsParametersChange()
    {
        var grid = Render<DataGridTestHost>();

        grid.InvokeAsync(grid.Instance.RenameColumn);

        grid.WaitForAssertion(() => Assert.Contains("Nom complet", grid.Find("thead").TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void DataGrid_SortsByTheRequestedColumn()
    {
        var grid = RenderLoadedHostSortedBySecondColumn();
        Assert.Contains("Alice", grid.FindAll("tbody tr")[0].TextContent, StringComparison.Ordinal);
        Assert.Equal("ascending", grid.FindAll("thead th")[2].GetAttribute("aria-sort"));

    }

    [Fact]
    public void DataGrid_CyclesAColumnThroughAscendingDescendingAndUnsorted()
    {
        var grid = RenderLoadedHostSortedBySecondColumn();
        Assert.Equal("ascending", grid.FindAll("thead th")[2].GetAttribute("aria-sort"));

        grid.FindAll(".lyra-data-grid__sort")[1].Click();
        Assert.Equal("descending", grid.FindAll("thead th")[2].GetAttribute("aria-sort"));

        // Third click drops the sort entirely instead of looping back to ascending, so the grid can
        // be returned to its natural order.
        grid.FindAll(".lyra-data-grid__sort")[1].Click();
        Assert.Null(grid.FindAll("thead th")[2].GetAttribute("aria-sort"));
        // The indicator keeps its slot on every sortable column; unsorted it is the hidden idle one.
        Assert.All(
            grid.FindAll(".lyra-data-grid__sort-icon"),
            icon => Assert.Contains("lyra-data-grid__sort-icon--idle", icon.ClassName, StringComparison.Ordinal));
    }

    [Fact]
    public void DataGrid_SelectsByStableKey()
    {
        var grid = Render<DataGridTestHost>();

        grid.Find("tbody input[type=checkbox]").Change(true);

        Assert.Equal([1], grid.Instance.Selected.Select(person => person.Id));
    }

    [Fact]
    public void DataGrid_FiltersRows()
    {
        var grid = Render<DataGridTestHost>();

        grid.Find(".lyra-data-grid__filter").Input("bo");
        Assert.Single(grid.FindAll("tbody tr"));
        Assert.Contains("Bob", grid.Find("tbody tr").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("style=", grid.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DataGrid_ExplainsWhenFiltersLeaveNoRows()
    {
        var grid = Render<DataGridTestHost>();

        grid.Find(".lyra-data-grid__filter").Input("Nobody");

        Assert.Contains("Aucun résultat ne correspond aux filtres.",
            grid.Find("tbody .lyra-data-grid__state").TextContent, StringComparison.Ordinal);
    }
    [Fact]
    public void DataGrid_PaginatesToTheNextSubset()
    {
        var grid = Render<DataGridTestHost>();

        grid.Find(".lyra-pager button[aria-label=\"Page suivante\"]").Click();

        Assert.Equal(2, grid.Instance.Page);
        Assert.Single(grid.FindAll("tbody tr"));
        Assert.Contains("Bob", grid.Find("tbody tr").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void DataGrid_GroupsRowsAndExpandsDetails()
    {
        var grid = Render<DataGridAdvancedTestHost>();

        Assert.Equal(2, grid.FindAll(".lyra-data-grid__group").Count);
        Assert.Contains("A (2)", grid.Markup, StringComparison.Ordinal);
        grid.Find(".lyra-data-grid__expand").Click();

        Assert.Equal([1], grid.Instance.ExpandedKeys);
        Assert.Contains("Détail Alice", grid.Find(".lyra-data-grid__detail").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void DataGrid_TransitionsThroughEditAndResizeCallbacks()
    {
        var grid = Render<DataGridAdvancedTestHost>();

        grid.Find(".lyra-data-grid__actions button").Click();
        Assert.Equal(1, grid.Instance.EditingId);
        Assert.Single(grid.FindAll(".advanced-edit"));
        grid.FindAll(".lyra-data-grid__actions button")[0].Click();
        Assert.Equal("Alice", grid.Instance.UpdatedName);

        // The pointer drag itself lives in lyra-grid.js, out of bUnit's reach; the arrow-key path on
        // the same handle goes through the identical .NET width-change code.
        grid.FindAll(".lyra-data-grid__resize-handle")[0].KeyDown("ArrowRight");
        Assert.Equal("name", grid.Instance.WidthChange?.Key);
        Assert.Equal("192px", grid.Instance.WidthChange?.Width);
    }

    [Fact]
    public void DataGrid_ReprojectsFilteringSortingAndPagingAsOneConsistentView()
    {
        var grid = Render<DataGridTestHost>();
        grid.Instance.Page = 2;
        grid.Render();
        grid.WaitForAssertion(() => Assert.Contains("Bob", grid.Find("tbody").TextContent, StringComparison.Ordinal));

        grid.Find(".lyra-data-grid__filter").Input("ali");

        Assert.Equal(1, grid.Instance.Page);
        Assert.Single(grid.FindAll("tbody tr"));
        Assert.Contains("Alice", grid.Find("tbody tr").TextContent, StringComparison.Ordinal);
        Assert.Empty(grid.FindAll(".lyra-pager"));
    }

    [Fact]
    public void DataGrid_UsesCancelableRemoteRequestsAndTotalCount()
    {
        LyraDataGridLoadRequest? received = null;
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.PageSize, 10)
            .Add(component => component.Load, request =>
            {
                received = request;
                return Task.FromResult(new LyraDataGridResult<int>([1, 2], 25));
            }));

        Assert.NotNull(received);
        Assert.Equal(10, received.PageSize);
        Assert.False(received.CancellationToken.IsCancellationRequested);
        Assert.Contains("Page 1 sur 3", grid.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DataGrid_TreatsAnEmptyRemoteResultAsLoadedAndReloadsWhenTheDelegateChanges()
    {
        var firstCalls = 0;
        var secondCalls = 0;
        Func<LyraDataGridLoadRequest, Task<LyraDataGridResult<int>>> first = _ =>
        {
            firstCalls++;
            return Task.FromResult(new LyraDataGridResult<int>([], 0));
        };
        Func<LyraDataGridLoadRequest, Task<LyraDataGridResult<int>>> second = _ =>
        {
            secondCalls++;
            return Task.FromResult(new LyraDataGridResult<int>([], 0));
        };

        var grid = Render<LyraDataGrid<int>>(parameters => parameters.Add(component => component.Load, first));
        grid.Render(parameters => parameters.Add(component => component.Load, first));
        Assert.Equal(1, firstCalls);

        grid.Render(parameters => parameters.Add(component => component.Load, second));
        Assert.Equal(1, secondCalls);
        Assert.Contains("Aucune donnée.", grid.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DataGrid_RemovingAColumnPurgesItsRemoteFilterAndSort()
    {
        var host = Render<DynamicDataGridTestHost>();
        // As below: a busy renderer handles an event later, so each one is let through before what it asked is read.
        host.Find(".lyra-data-grid__filter").Input("ali");
        await host.InvokeAsync(() => { });
        host.Find(".lyra-data-grid__sort").Click();
        await host.InvokeAsync(() => { });

        Assert.Contains(host.Instance.Requests[^1].Filters, filter => filter.Key == "name");
        Assert.Contains(host.Instance.Requests[^1].Sorts, sort => sort.Key == "name");

        await host.InvokeAsync(host.Instance.RemoveNameColumn);

        host.WaitForAssertion(() =>
        {
            var request = host.Instance.Requests[^1];
            Assert.DoesNotContain(request.Filters, filter => filter.Key == "name");
            Assert.DoesNotContain(request.Sorts, sort => sort.Key == "name");
            Assert.DoesNotContain("Nom", host.Find("thead").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task DataGrid_IgnoresAnOlderRemoteRequestThatCompletesLast()
    {
        var stale = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var latest = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callCount = 0;
        CancellationToken staleToken = default;
        CancellationToken latestToken = default;
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, request =>
            {
                callCount++;
                if (callCount == 1) return Task.FromResult(new LyraDataGridResult<int>([0], 1));
                if (callCount == 2) { staleToken = request.CancellationToken; return stale.Task; }
                latestToken = request.CancellationToken;
                return latest.Task;
            }));

        // A renderer that is busy (the end of the wait of the loading bar) runs a reload later, in the order asked: work
        // queued after it has run once the reload has asked for its rows.
        var staleReload = grid.InvokeAsync(() => grid.Instance.ReloadAsync());
        await grid.InvokeAsync(() => { });
        Assert.Equal(2, callCount);
        var latestReload = grid.InvokeAsync(() => grid.Instance.ReloadAsync());
        await grid.InvokeAsync(() => { });
        Assert.Equal(3, callCount);
        Assert.True(staleToken.IsCancellationRequested);
        Assert.False(latestToken.IsCancellationRequested);

        latest.SetResult(new LyraDataGridResult<int>([2], 1));
        await latestReload;
        stale.SetResult(new LyraDataGridResult<int>([1, 1], 2));
        await staleReload;
        grid.Render(parameters => { });

        var row = Assert.Single(grid.FindAll("tbody tr"));
        Assert.Contains("2", row.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("0", row.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("1", row.TextContent, StringComparison.Ordinal);
        Assert.Equal(3, callCount);
    }

    [Fact]
    public void DataGrid_ReportsARecoverableLocalizedLoadFailureAndRetries()
    {
        var calls = 0;
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, _ =>
            {
                calls++;
                return calls == 1
                    ? Task.FromException<LyraDataGridResult<int>>(new InvalidOperationException("sensitive details"))
                    : Task.FromResult(new LyraDataGridResult<int>([7], 1));
            }));

        grid.WaitForAssertion(() =>
        {
            Assert.Equal("alert", grid.Find(".lyra-data-grid__state").GetAttribute("role"));
            Assert.Contains("Le chargement de la grille a échoué.", grid.Markup, StringComparison.Ordinal);
            Assert.DoesNotContain("sensitive details", grid.Markup, StringComparison.Ordinal);
        });

        grid.Find(".lyra-data-grid__state button").Click();

        grid.WaitForAssertion(() =>
        {
            Assert.Equal(2, calls);
            Assert.Contains("7", Assert.Single(grid.FindAll("tbody tr")).TextContent, StringComparison.Ordinal);
            Assert.Empty(grid.FindAll("[role=alert]"));
        });
    }

    [Fact]
    public async Task GridRemoteState_IgnoresAStaleFailureAfterANewerSuccess()
    {
        await using var state = new GridRemoteState<int>();
        var (stale, staleLoad) = await StartAStaleLoadThenSucceedAsync(state, 9);
        stale.SetException(new InvalidOperationException("obsolete"));
        await staleLoad;

        Assert.Equal([9], state.Items);
        Assert.Null(state.Error);
        Assert.False(state.Loading);
    }

    [Fact]
    public void GridProjection_FiltersSortsAndPagesWithoutRendering()
    {
        var columns = new[]
        {
            new LyraDataGridColumnDefinition<GridRow>
            {
                Key = "name",
                Title = "Name",
                Value = row => row.Name,
                Filterable = true,
                FilterOperator = LyraDataGridFilterOperator.Contains
            },
            new LyraDataGridColumnDefinition<GridRow>
            {
                Key = "score",
                Title = "Score",
                Value = row => row.Score
            }
        };

        var result = GridProjection<GridRow>.Create(
            [new("Alice", 20), new("Bob", 10), new("Aline", 30)],
            columns,
            new Dictionary<string, GridColumnFilter>
            {
                ["name"] = GridColumnFilter.Empty with { Operator = LyraDataGridFilterOperator.Contains, Value = "ali" }
            },
            [new LyraDataGridSort("score", true)],
            false,
            ignoreDiacritics: false,
            page: 1,
            pageSize: 1);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal("Aline", Assert.Single(result.Items).Name);
    }

    [Fact]
    public async Task GridRemoteState_KeepsOnlyTheLatestGeneration()
    {
        await using var state = new GridRemoteState<int>();
        var (stale, staleLoad) = await StartAStaleLoadThenSucceedAsync(state, 2);
        stale.SetResult(new LyraDataGridResult<int>([1, 1], 2));
        await staleLoad;

        Assert.Equal([2], state.Items);
        Assert.Equal(1, state.TotalCount);
        Assert.False(state.Loading);
        Assert.Null(state.Error);
        Assert.True(state.HasLoaded);
    }

    private IRenderedComponent<DataGridTestHost> RenderLoadedHostSortedBySecondColumn()
    {
        var grid = Render<DataGridTestHost>();
        grid.WaitForAssertion(() => Assert.Equal(2, grid.FindAll("tbody tr").Count));

        grid.FindAll(".lyra-data-grid__sort")[1].Click();
        return grid;
    }

    private static async Task<(TaskCompletionSource<LyraDataGridResult<int>> Stale, Task StaleLoad)> StartAStaleLoadThenSucceedAsync(
        GridRemoteState<int> state,
        int newer)
    {
        var stale = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var staleLoad = state.LoadAsync(_ => stale.Task);
        await state.LoadAsync(_ => Task.FromResult(new LyraDataGridResult<int>([newer], 1)));
        return (stale, staleLoad);
    }

    private sealed record GridRow(string Name, int Score);
}
