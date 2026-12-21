using Bunit;
using Microsoft.Extensions.DependencyInjection;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class LoadingBarTests : LyraBunitContext
{
    // The finish ends when this clock says so, never on the time a busy machine takes.
    private readonly ManualTimeProvider _clock = new();

    public LoadingBarTests() => Services.AddSingleton<TimeProvider>(_clock);

    [Fact]
    public void LoadingBar_TakesNoPlaceOutsideALoad()
    {
        var bar = Render<LyraLoadingBar>();

        Assert.Empty(bar.FindAll(".lyra-loading-bar__track"));
        Assert.Null(bar.Find(".lyra-loading-bar").GetAttribute("role"));
    }

    [Fact]
    public void LoadingBar_EndedLoad_GoesToTheEndBeforeLeaving()
    {
        var state = Services.GetRequiredService<LyraLoadingState>();
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Mode, LyraLoadingBarMode.Continuous));

        state.Begin();
        bar.WaitForAssertion(() => Assert.Single(bar.FindAll(".lyra-loading-bar__track")));
        Assert.DoesNotContain("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal);

        state.End();

        // Right after the load, the bar is still drawn, marked as finishing, and carries no bucket
        // class that would pin it at the width the curve had reached.
        bar.WaitForAssertion(() => Assert.Contains("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal));
        Assert.Equal("lyra-loading-bar__indicator", bar.Find(".lyra-loading-bar__indicator").ClassName);

        bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));
        _clock.Advance(LyraLoadingBar.FinishDuration);

        bar.WaitForAssertion(() => Assert.Empty(bar.FindAll(".lyra-loading-bar__track")));
        Assert.DoesNotContain("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadingBar_NewLoadDuringTheFinish_TakesTheBarBack()
    {
        var state = Services.GetRequiredService<LyraLoadingState>();
        var bar = Render<LyraLoadingBar>();

        state.Begin();
        state.End();
        bar.WaitForAssertion(() => Assert.Contains("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal));

        state.Begin();

        bar.WaitForAssertion(() => Assert.DoesNotContain("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal));
        Assert.Contains("lyra-loading-bar--active", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal);
        Assert.Single(bar.FindAll(".lyra-loading-bar__track"));
    }

    [Fact]
    public void LoadingBar_MeasuredLoad_FinishesFromItsLastFigure()
    {
        var state = Services.GetRequiredService<LyraLoadingState>();
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Mode, LyraLoadingBarMode.Continuous));

        state.Begin();
        state.Report(62);
        bar.WaitForAssertion(() => Assert.Contains("lyra-loading-bar__indicator--60", bar.Find(".lyra-loading-bar__indicator").ClassName, StringComparison.Ordinal));

        state.End();

        // The store forgets its figure at the end; the bar keeps the last one for its finish, rather
        // than dropping back to the animation's start.
        bar.WaitForAssertion(() => Assert.Contains("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal));
        Assert.Contains("lyra-loading-bar__indicator--60", bar.Find(".lyra-loading-bar__indicator").ClassName, StringComparison.Ordinal);
    }
}
