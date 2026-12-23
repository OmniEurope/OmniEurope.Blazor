using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The loading and error contract of the grid (R-432 and the remote-data convention): by default every
/// load that lasts, the grid's own requests and a host load signalled by <see cref="LyraDataGrid{TItem}.Busy"/>,
/// shows the bar over the table only, the rows staying in place; a failure is shown with a retry and
/// reported through <see cref="LyraDataGrid{TItem}.OnLoadError"/>.
/// </summary>
public sealed class DataGridLoadingContractTests : LyraBunitContext
{
    private const string ProgressRow = "thead > tr.lyra-data-grid__progress";

    // The delay and the finish of the bar end when this clock says so, never on the time a busy machine takes.
    private readonly ManualTimeProvider _clock = new();

    public DataGridLoadingContractTests() => Services.AddSingleton<TimeProvider>(_clock);

    private static bool Drawn<TItem>(IRenderedComponent<LyraDataGrid<TItem>> grid) => grid.FindAll(ProgressRow).Count == 1;

    private static bool Reads<TItem>(IRenderedComponent<LyraDataGrid<TItem>> grid, string busy) => grid.Find(".lyra-data-grid").GetAttribute("aria-busy") == busy;

    // The wait asked for by the load, then the time it takes.
    private async Task AdvanceAsync(TimeSpan by)
    {
        await Eventually.UntilAsync(() => _clock.Pending == 1);
        _clock.Advance(by);
    }

    private static TimeSpan Milliseconds(int value) => TimeSpan.FromMilliseconds(value);

    [Fact]
    public async Task AQuickReload_NeverShowsTheBar_AndNeverReadsAsBusy()
    {
        TaskCompletionSource<LyraDataGridResult<int>>? pending = null;
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, _ => pending?.Task ?? Task.FromResult(new LyraDataGridResult<int>([1, 2], 2))));
        await Eventually.UntilAsync(() => grid.FindAll("tbody tr[data-lyra-row-index]").Count == 2);
        _clock.Advance(TimeSpan.FromSeconds(1));
        var seen = new List<string>();
        grid.OnMarkupUpdated += (_, _) => seen.Add(grid.Markup);

        for (var click = 0; click < 3; click++)
        {
            pending = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var reload = grid.InvokeAsync(grid.Instance.ReloadAsync);
            await AdvanceAsync(Milliseconds(399));
            Assert.False(Drawn(grid));
            Assert.True(Reads(grid, "false"));
            pending.SetResult(new LyraDataGridResult<int>([click], 1));
            await reload;
            Assert.Equal(0, _clock.Pending);
            _clock.Advance(TimeSpan.FromSeconds(2));
        }

        Assert.NotEmpty(seen);
        Assert.DoesNotContain(seen, markup => markup.Contains("lyra-loading-bar", StringComparison.Ordinal) || markup.Contains("aria-busy=\"true\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheWaitOfAQuickLoad_LeavesTheRendererAlone_OnceCancelled()
    {
        var loading = true;
        var dispatched = 0;
        using var bar = new LoadingBarTimeline(() => loading, () => LoadingBarTimeline.DefaultDelay, () => _clock, work =>
        {
            dispatched++;
            work();
            return Task.CompletedTask;
        }, () => { });

        for (var load = 0; load < 3; load++)
        {
            loading = true;
            Assert.False(bar.Follow());
            Assert.Equal(1, _clock.Pending);
            loading = false;
            Assert.False(bar.Follow());
            Assert.Equal(0, _clock.Pending);
            _clock.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(0, dispatched);
        loading = true;
        bar.Follow();
        _clock.Advance(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => bar.Active);
        Assert.Equal(1, dispatched);
    }

    [Fact]
    public async Task ASlowReload_ShowsTheBarAfterTheDelay_ThenForItsFinish()
    {
        TaskCompletionSource<LyraDataGridResult<int>>? pending = null;
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, _ => pending?.Task ?? Task.FromResult(new LyraDataGridResult<int>([1, 2], 2))));
        await Eventually.UntilAsync(() => grid.FindAll("tbody tr[data-lyra-row-index]").Count == 2);
        _clock.Advance(TimeSpan.FromSeconds(1));

        pending = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reload = grid.InvokeAsync(grid.Instance.ReloadAsync);
        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));
        Assert.True(Reads(grid, "true"));
        Assert.Contains("lyra-loading-bar--active", grid.Find(ProgressRow + " .lyra-loading-bar").ClassList);

        // Over the moment it was drawn: the rows are in and the grid is no longer busy, the bar runs to its end.
        pending.SetResult(new LyraDataGridResult<int>([7], 1));
        await reload;
        Assert.Equal("7", grid.Find("tbody tr[data-lyra-row-index]").TextContent.Trim());
        Assert.True(Reads(grid, "false"));
        Assert.Contains("lyra-loading-bar--done", grid.Find(ProgressRow + " .lyra-loading-bar").ClassList);
        Assert.DoesNotContain("lyra-loading-bar--active", grid.Find(ProgressRow + " .lyra-loading-bar").ClassList);
        await AdvanceAsync(LoadingBarTimeline.FinishDuration);
        await Eventually.UntilAsync(() => !Drawn(grid));
        Assert.Equal(0, _clock.Pending);
    }

    [Fact]
    public async Task ABlockOfAVirtualizedGrid_ShowsItsPlaceholdersAtOnce_AndTheBarOnlyWhenItLasts()
    {
        TaskCompletionSource? hold = null;
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
            .Add(component => component.Height, "400px")
            .Add(component => component.Load, async request =>
            {
                if (hold is { } wait)
                {
                    await wait.Task;
                }

                return new LyraDataGridResult<int>([.. Enumerable.Range((request.Page - 1) * request.PageSize, request.PageSize)], 10_000);
            }));
        await Eventually.UntilAsync(() => grid.FindAll("tbody tr[data-lyra-row-index]").Count > 0);
        _clock.Advance(TimeSpan.FromSeconds(1));

        hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var scroll = grid.InvokeAsync(() => grid.Instance.OnViewportChangedAsync(100_000, 400));
        await Eventually.UntilAsync(() => grid.FindAll("tbody tr.lyra-data-grid__row--placeholder").Count > 0);
        Assert.False(Drawn(grid));
        Assert.True(Reads(grid, "false"), "Busy within the delay: " + grid.Markup);

        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));
        Assert.True(Reads(grid, "true"), "Not busy under the bar: " + grid.Markup);

        hold.SetResult();
        await scroll;
        // The window left behind may have asked for a block of its own: busy until that one is let go too.
        await Eventually.UntilAsync(() => Reads(grid, "false") && grid.FindAll("tbody tr.lyra-data-grid__row--placeholder").Count == 0);
    }

    [Fact]
    public async Task ALoaderTakenAwayUnderTheBar_EndsItsLoad()
    {
        var pending = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var grid = Render<LyraDataGrid<int>>(parameters => parameters.Add(component => component.Load, _ => pending.Task));
        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));

        grid.Render(parameters => parameters
            .Add(component => component.Load, null)
            .Add(component => component.Items, [1, 2]));

        await Eventually.UntilAsync(() => Reads(grid, "false"));
        Assert.Equal(2, grid.FindAll("tbody tr[data-lyra-row-index]").Count);
        await AdvanceAsync(LoadingBarTimeline.FinishDuration);
        await Eventually.UntilAsync(() => !Drawn(grid));
    }

    [Fact]
    public async Task Busy_OnAVirtualizedGridOfItems_ReadsAsBusyWithTheBarOnly()
    {
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
            .Add(component => component.Height, "400px")
            .Add(component => component.Items, [.. Enumerable.Range(0, 500)])
            .Add(component => component.Busy, true));

        Assert.NotEmpty(grid.FindAll("tbody tr[data-lyra-row-index]"));
        Assert.False(Drawn(grid));
        Assert.True(Reads(grid, "false"));

        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));
        Assert.True(Reads(grid, "true"));
    }

    [Fact]
    public async Task AGridThatLeavesDuringTheDelay_ReleasesItsTimer()
    {
        var grid = Render<LyraDataGrid<string>>(parameters => parameters
            .Add(component => component.Items, ["alpha"])
            .Add(component => component.Busy, true));
        await Eventually.UntilAsync(() => _clock.Pending == 1);

        await DisposeComponentsAsync();

        Assert.Equal(0, _clock.Pending);
        Assert.True(grid.IsDisposed);
    }

    [Fact]
    public async Task Busy_WithRows_ShowsTheBar_AndKeepsTheRowsInPlace()
    {
        var grid = Render<LyraDataGrid<string>>(parameters => parameters
            .Add(component => component.Items, ["alpha", "beta"])
            .Add(component => component.Busy, true));

        Assert.False(Drawn(grid));
        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));
        Assert.Single(grid.FindAll(ProgressRow));
        Assert.Equal(["alpha", "beta"], grid.FindAll("tbody tr[data-lyra-row-index]").Select(row => row.TextContent.Trim()));
        Assert.Empty(grid.FindAll("tbody .lyra-data-grid__state"));
        Assert.Equal("true", grid.Find(".lyra-data-grid").GetAttribute("aria-busy"));
        Assert.DoesNotContain("lyra-data-grid--preparing", grid.Find(".lyra-data-grid").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Busy_OnAGridWithNoRowYet_ShowsTheBar_AndNeitherTheEmptyMessageNorAVisibleLoadingRow()
    {
        var grid = Render<LyraDataGrid<string>>(parameters => parameters
            .Add(component => component.Items, Array.Empty<string>())
            .Add(component => component.Busy, true));

        // Within the delay: the body waits empty, busy, and the reader is not told of a load that may be over at once.
        Assert.False(Drawn(grid));
        Assert.True(Reads(grid, "true"));
        Assert.Equal("", grid.Find("tbody tr.lyra-data-grid__pending td[role=status]").TextContent.Trim());

        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));
        Assert.Single(grid.FindAll(ProgressRow));
        Assert.DoesNotContain("Aucune donnée", grid.Find("tbody").TextContent, StringComparison.Ordinal);
        var pending = grid.Find("tbody tr.lyra-data-grid__pending td");
        Assert.Equal("status", pending.GetAttribute("role"));
        // Read to screen readers only: the bar is the visible indicator.
        Assert.Equal("Chargement…", pending.QuerySelector(".lyra-visually-hidden")!.TextContent);
        Assert.Equal(pending.TextContent.Trim(), pending.QuerySelector(".lyra-visually-hidden")!.TextContent);

        grid.Render(parameters => parameters.Add(component => component.Busy, false));
        Assert.Contains("Aucune donnée", grid.Find("tbody").TextContent, StringComparison.Ordinal);
        await AdvanceAsync(LoadingBarTimeline.FinishDuration);
        await Eventually.UntilAsync(() => !Drawn(grid));
    }

    [Fact]
    public async Task RemoteFirstLoad_ShowsOnlyTheBar_ThenTheRows()
    {
        var pending = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, _ => pending.Task));

        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));
        Assert.Single(grid.FindAll("tbody tr.lyra-data-grid__pending"));
        Assert.Empty(grid.FindAll("tbody tr[data-lyra-row-index]"));

        pending.SetResult(new LyraDataGridResult<int>([1, 2, 3], 3));

        await Eventually.UntilAsync(() => grid.FindAll("tbody tr[data-lyra-row-index]").Count == 3);
        Assert.Empty(grid.FindAll("tbody tr.lyra-data-grid__pending"));
        await AdvanceAsync(LoadingBarTimeline.FinishDuration);
        await Eventually.UntilAsync(() => !Drawn(grid));
    }

    [Fact]
    public async Task RemoteReload_KeepsTheRowsOnScreenUnderTheBar()
    {
        TaskCompletionSource<LyraDataGridResult<int>>? pending = null;
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, _ => pending?.Task ?? Task.FromResult(new LyraDataGridResult<int>([1, 2], 2))));
        await Eventually.UntilAsync(() => grid.FindAll("tbody tr[data-lyra-row-index]").Count == 2);

        pending = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reload = grid.InvokeAsync(grid.Instance.ReloadAsync);

        await AdvanceAsync(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => Drawn(grid));
        Assert.Equal(2, grid.FindAll("tbody tr[data-lyra-row-index]").Count);
        Assert.Empty(grid.FindAll("tbody .lyra-data-grid__state"));

        pending.SetResult(new LyraDataGridResult<int>([7], 1));
        await reload;
        Assert.Equal("7", grid.Find("tbody tr[data-lyra-row-index]").TextContent.Trim());
        await AdvanceAsync(LoadingBarTimeline.FinishDuration);
        await Eventually.UntilAsync(() => !Drawn(grid));
    }

    [Fact]
    public void ShowLoadingBarOff_Busy_ReplacesTheRowsWithTheLoadingRow()
    {
        var grid = Render<LyraDataGrid<string>>(parameters => parameters
            .Add(component => component.Items, ["alpha", "beta"])
            .Add(component => component.ShowLoadingBar, false)
            .Add(component => component.Busy, true));

        Assert.Empty(grid.FindAll(ProgressRow));
        Assert.Empty(grid.FindAll("tbody tr[data-lyra-row-index]"));
        Assert.Equal("Chargement…", grid.Find("tbody .lyra-data-grid__state--loading").TextContent.Trim());
    }

    [Fact]
    public void LoadFailure_IsReportedOnce_AndShownThroughErrorContent_WithTheRetry()
    {
        var failures = new List<Exception>();
        var boom = new InvalidOperationException("serveur indisponible");
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, _ => Task.FromException<LyraDataGridResult<int>>(boom))
            .Add(component => component.OnLoadError, EventCallback.Factory.Create<Exception>(this, failures.Add))
            .Add(component => component.ErrorContent, (RenderFragment<Exception>)(exception => builder =>
                builder.AddMarkupContent(0, $"<span class=\"probe-error\">{exception.Message}</span>"))));

        grid.WaitForAssertion(() => Assert.Equal("serveur indisponible", grid.Find(".lyra-data-grid__state .probe-error").TextContent));
        Assert.Equal("alert", grid.Find(".lyra-data-grid__state").GetAttribute("role"));
        Assert.NotNull(grid.Find(".lyra-data-grid__state button"));
        Assert.Same(boom, Assert.Single(failures));

        grid.Render(parameters => parameters.Add(component => component.Caption, "Relu"));
        Assert.Single(failures);
    }

    [Fact]
    public void LoadFailure_WithoutErrorContent_KeepsTheLocalizedMessage()
    {
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Load, _ => Task.FromException<LyraDataGridResult<int>>(new InvalidOperationException("x"))));

        grid.WaitForAssertion(() => Assert.Contains("Le chargement de la grille a échoué.", grid.Find(".lyra-data-grid__state").TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void DataList_LoadFailure_IsReportedThroughOnLoadError()
    {
        var failures = new List<Exception>();
        var boom = new InvalidOperationException("liste indisponible");
        var list = Render<LyraDataList<string>>(parameters => parameters
            .Add(component => component.ItemTemplate, item => builder => builder.AddContent(0, item))
            .Add(component => component.Load, _ => Task.FromException<IReadOnlyList<string>>(boom))
            .Add(component => component.OnLoadError, EventCallback.Factory.Create<Exception>(this, failures.Add)));

        list.WaitForAssertion(() => Assert.Single(list.FindAll(".lyra-data-list__state--error")));
        Assert.Same(boom, Assert.Single(failures));
    }
}
