using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A virtualized grid backed by a loader asks each block once, even when the window is asked again
/// while that block is still on its way (reported by a client application: two identical requests after every
/// header sort or filter).
/// </summary>
public sealed class DataGridVirtualLoadDedupTests : LyraBunitContext
{
    [Fact]
    public async Task A_block_asked_again_while_it_loads_is_fetched_once()
    {
        var calls = 0;
        var answer = new TaskCompletionSource<LyraDataGridResult<int>>();
        await using var source = new GridVirtualDataSource<int>();
        Task<LyraDataGridResult<int>> Loader(int skip, int take, CancellationToken _)
        {
            calls++;
            return answer.Task;
        }

        var first = source.EnsureRangeAsync(0, 10, 50, Loader);
        var second = source.EnsureRangeAsync(0, 10, 50, Loader);
        answer.SetResult(new LyraDataGridResult<int>(Enumerable.Range(0, 50).ToArray(), 500));
        await Task.WhenAll(first, second);

        Assert.Equal(1, calls);
        Assert.True(source.TryGet(5, out var item));
        Assert.Equal(5, item);
        Assert.False(source.Loading);
    }

    [Fact]
    public async Task A_reset_while_a_block_loads_lets_the_next_query_fetch_it_again()
    {
        var calls = 0;
        var stale = new TaskCompletionSource<LyraDataGridResult<int>>();
        await using var source = new GridVirtualDataSource<int>();

        var first = source.EnsureRangeAsync(0, 10, 50, (_, _, _) => { calls++; return stale.Task; });
        source.Reset();
        await source.EnsureRangeAsync(0, 10, 50, (skip, take, _) =>
        {
            calls++;
            return Task.FromResult(new LyraDataGridResult<int>(Enumerable.Range(100, take).ToArray(), 500));
        });
        stale.SetResult(new LyraDataGridResult<int>(Enumerable.Range(0, 50).ToArray(), 500));
        await first;

        Assert.Equal(2, calls);
        Assert.True(source.TryGet(0, out var item));
        Assert.Equal(100, item);
    }

    [Fact]
    public void A_header_sort_on_a_virtual_remote_grid_loads_once()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var requests = new List<LyraDataGridLoadRequest>();
        var pending = new List<TaskCompletionSource<LyraDataGridResult<Row>>>();

        var grid = Render<LyraDataGrid<Row>>(parameters => parameters
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
            .Add(component => component.EstimatedRowHeight, 40d)
            .Add(component => component.FillAvailableHeight, true)
            .Add(component => component.Columns, (RenderFragment)(builder =>
            {
                DataGridTestSetup.PropertyColumn<Row>(builder, 0, nameof(Row.Name), "Nom", (nameof(LyraDataGridColumn<Row>.Sortable), true));
            }))
            .Add(component => component.Load, request =>
            {
                requests.Add(request);
                var answer = new TaskCompletionSource<LyraDataGridResult<Row>>();
                pending.Add(answer);
                return answer.Task;
            }));

        grid.WaitForAssertion(() => Assert.Single(requests));
        grid.InvokeAsync(() => pending[0].SetResult(new LyraDataGridResult<Row>([new Row("Alice"), new Row("Bob")], 2)));
        grid.WaitForAssertion(() => Assert.Contains("Alice", grid.Find("tbody").TextContent, StringComparison.Ordinal));

        grid.Find(".lyra-data-grid__sort").Click();

        grid.WaitForAssertion(() => Assert.Equal(2, requests.Count));
        Assert.Single(requests[1].Sorts);
        // Every render the sort causes (loading bar, after-render window sync) asks the window again
        // while the block is still on its way: none of them may send a second request.
        grid.Render();
        Assert.Equal(2, requests.Count);

        grid.InvokeAsync(() => pending[1].SetResult(new LyraDataGridResult<Row>([new Row("Bob"), new Row("Alice")], 2)));
        grid.WaitForAssertion(() =>
        {
            var body = grid.Find("tbody").TextContent;
            Assert.True(body.IndexOf("Bob", StringComparison.Ordinal) is >= 0 and var bob && bob < body.IndexOf("Alice", StringComparison.Ordinal), body);
        });
        Assert.Equal(2, requests.Count);
    }

    [Fact]
    public async Task A_block_that_failed_is_asked_again_by_the_reader_only()
    {
        var calls = 0;
        TaskCompletionSource<LyraDataGridResult<Row>>? answer = null;
        var failures = new List<Exception>();
        var grid = Render<LyraDataGrid<Row>>(parameters => parameters
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
            .Add(component => component.Columns, (RenderFragment)(builder => DataGridTestSetup.PropertyColumn<Row>(builder, 0, nameof(Row.Name), "Nom")))
            .Add(component => component.OnLoadError, failures.Add)
            .Add(component => component.Load, _ =>
            {
                calls++;
                answer = new TaskCompletionSource<LyraDataGridResult<Row>>();
                return answer.Task;
            }));
        grid.WaitForAssertion(() => Assert.Equal(1, calls));

        await grid.InvokeAsync(() => answer!.SetException(new InvalidOperationException("down")));
        grid.WaitForAssertion(() => Assert.NotEmpty(failures));
        // The render that shows the failure, and any other after it, used to ask again: a server that is down was asked without end.
        grid.Render();
        Assert.Equal(1, calls);

        grid.Find(".lyra-data-grid__state button").Click();
        Assert.Equal(2, calls);
    }

    /// <summary>
    /// The reader clicks Retry while the failed load is not over: the host is still taking in the failure, and the grid has
    /// more to do after it. The click counts at once, and the end of the failed load leaves the new one alone.
    /// </summary>
    [Theory]
    [InlineData(LyraDataGridScrollMode.Virtual)]
    [InlineData(LyraDataGridScrollMode.Paged)]
    public async Task A_retry_while_the_failure_is_still_being_reported_asks_again(LyraDataGridScrollMode mode)
    {
        var answers = new List<TaskCompletionSource<LyraDataGridResult<Row>>>();
        var reported = new TaskCompletionSource();
        var grid = Render<LyraDataGrid<Row>>(parameters => parameters
            .Add(component => component.ScrollMode, mode)
            .Add(component => component.Columns, (RenderFragment)(builder => DataGridTestSetup.PropertyColumn<Row>(builder, 0, nameof(Row.Name), "Nom")))
            .Add(component => component.OnLoadError, _ => reported.Task)
            .Add(component => component.Load, _ =>
            {
                var answer = new TaskCompletionSource<LyraDataGridResult<Row>>();
                answers.Add(answer);
                return answer.Task;
            }));
        grid.WaitForAssertion(() => Assert.Single(answers));
        await grid.InvokeAsync(() => answers[0].SetException(new InvalidOperationException("down")));
        grid.WaitForAssertion(() =>
        {
            grid.Render();
            Assert.Single(grid.FindAll(".lyra-data-grid__state button"));
        });

        grid.Find(".lyra-data-grid__state button").Click();
        Assert.Equal(2, answers.Count);

        await grid.InvokeAsync(reported.SetResult);
        await grid.InvokeAsync(() => answers[1].SetResult(new LyraDataGridResult<Row>([new Row("Alice")], 1)));
        grid.WaitForAssertion(() => Assert.Contains("Alice", grid.Find("tbody").TextContent, StringComparison.Ordinal));
        Assert.Equal(2, answers.Count);
    }

    private sealed record Row(string Name);
}
