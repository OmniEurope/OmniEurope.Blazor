using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

public sealed class LoadingBarTests : LyraBunitContext
{
    // The finish ends when this clock says so, never on the time a busy machine takes.
    private readonly ManualTimeProvider _clock = new();

    public LoadingBarTests() => Services.AddSingleton<TimeProvider>(_clock);

    private LyraLoadingState State => Services.GetRequiredService<LyraLoadingState>();

    private static bool Drawn(IRenderedComponent<LyraLoadingBar> bar) => bar.FindAll(".lyra-loading-bar__track").Count == 1;

    private static bool Active(IRenderedComponent<LyraLoadingBar> bar) => bar.Find(".lyra-loading-bar").ClassList.Contains("lyra-loading-bar--active");

    private void Advance(IRenderedComponent<LyraLoadingBar> bar, int milliseconds, int pending = 1)
    {
        bar.WaitForAssertion(() => Assert.Equal(pending, _clock.Pending));
        _clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
    }

    [Fact]
    public void AQuickCall_NeverDrawsTheBar()
    {
        var bar = Render<LyraLoadingBar>();
        var renders = bar.RenderCount;

        for (var call = 0; call < 5; call++)
        {
            using (State.Track())
            {
                Advance(bar, 399);
            }

            bar.WaitForAssertion(() => Assert.Equal(0, _clock.Pending));
            _clock.Advance(TimeSpan.FromSeconds(2));
        }

        Assert.Equal(renders, bar.RenderCount);
        Assert.False(Drawn(bar));
        Assert.Null(bar.Find(".lyra-loading-bar").GetAttribute("role"));
    }

    [Fact]
    public void ASlowCall_DrawsTheBarAfterTheDelay_ThenForItsFinishAtLeast()
    {
        var bar = Render<LyraLoadingBar>();

        var call = State.Track();
        Advance(bar, 400);
        bar.WaitForAssertion(() => Assert.True(Active(bar)));
        Assert.Equal("progressbar", bar.Find(".lyra-loading-bar").GetAttribute("role"));

        // Ended the moment it was drawn, the bar still stays for the whole of its finish.
        call.Dispose();
        Advance(bar, 999);
        Assert.True(Drawn(bar));
        Assert.False(Active(bar));
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        bar.WaitForAssertion(() => Assert.False(Drawn(bar)));
    }

    [Fact]
    public void Delay_IsTheHostsChoice_AndNeverNegative()
    {
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Delay, TimeSpan.FromSeconds(2)));
        using var call = State.Track();
        Advance(bar, 1999);
        Assert.False(Drawn(bar));
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        bar.WaitForAssertion(() => Assert.True(Active(bar)));

        Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Delay, TimeSpan.FromTicks(-1))));
    }

    [Fact]
    public void CallsAwaitedOneAfterTheOther_CountAsOneLoad()
    {
        var bar = Render<LyraLoadingBar>();

        using (State.Track())
        {
            Advance(bar, 300);
        }

        using var second = State.Track();
        Advance(bar, 100);

        bar.WaitForAssertion(() => Assert.True(Active(bar)));
    }

    [Fact]
    public void OverlappingCalls_AreTimedFromTheFirst()
    {
        var bar = Render<LyraLoadingBar>();

        var first = State.Track();
        Advance(bar, 200);
        using var second = State.Track();
        first.Dispose();
        Advance(bar, 200);

        bar.WaitForAssertion(() => Assert.True(Active(bar)));
    }

    [Fact]
    public void AQuickCallDuringTheFinish_LetsTheBarGo_AndASlowOneTakesItBack()
    {
        var bar = Render<LyraLoadingBar>();
        var slow = State.Track();
        Advance(bar, 400);
        bar.WaitForAssertion(() => Assert.True(Active(bar)));
        slow.Dispose();
        Advance(bar, 100);

        // The finish and the delay of the new call run side by side.
        using (State.Track())
        {
            Advance(bar, 100, pending: 2);
            Assert.False(Active(bar));
        }

        Advance(bar, 100);
        using var second = State.Track();
        Advance(bar, 400, pending: 2);

        bar.WaitForAssertion(() => Assert.True(Active(bar)));
        // The finish was cancelled with it: its end no longer takes the bar away.
        bar.WaitForAssertion(() => Assert.Equal(0, _clock.Pending));
        _clock.Advance(TimeSpan.FromSeconds(2));
        Assert.True(Active(bar));
    }

    [Fact]
    public void ALoadAlreadyRunning_WhenTheBarIsFirstDrawn_IsFollowed()
    {
        using var call = State.Track();
        var bar = Render<LyraLoadingBar>();

        Advance(bar, 400);

        bar.WaitForAssertion(() => Assert.True(Active(bar)));
    }

    [Fact]
    public void AFigureReportedDuringTheDelay_IsDrawnWhenItEnds()
    {
        var bar = Render<LyraLoadingBar>();
        using var call = State.Track();
        State.Report(40);
        Assert.False(Drawn(bar));

        Advance(bar, 400);

        bar.WaitForAssertion(() => Assert.Equal("40", bar.Find(".lyra-loading-bar").GetAttribute("aria-valuenow")));
    }

    [Fact]
    public void ABarRemovedDuringItsDelay_LeavesNoTimerBehind()
    {
        var bar = Render<LyraLoadingBar>();
        using var call = State.Track();
        bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));

        bar.Instance.Dispose();

        Assert.Equal(0, _clock.Pending);
    }

    // The renderer is kept busy while the clock moves on another thread, so the wait that elapses can only queue behind
    // what follows on the renderer. A thread of its own: a waited task would run in place and hide the order.
    private static void OnAnotherThread(Action action)
    {
        var thread = new Thread(() => action());
        thread.Start();
        thread.Join();
    }

    // What was queued runs before this does.
    private static Task CatchUpAsync(IRenderedComponent<LyraLoadingBar> bar) => bar.InvokeAsync(() => { });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ALoadThatEnds_WhileItsElapsedDelayWaitsForTheRenderer_NeverDrawsTheBar(bool endsOnTheRenderer)
    {
        var bar = Render<LyraLoadingBar>();
        var call = State.Track();
        bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));
        var renders = bar.RenderCount;

        await bar.InvokeAsync(() =>
        {
            OnAnotherThread(() =>
            {
                _clock.Advance(TimeSpan.FromMilliseconds(400));
                if (!endsOnTheRenderer)
                {
                    call.Dispose();
                }
            });
            call.Dispose();
        });
        await CatchUpAsync(bar);

        Assert.False(State.Loading);
        Assert.False(Drawn(bar));
        Assert.Equal(renders, bar.RenderCount);
        Assert.Equal(0, _clock.Pending);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ALoadThatStarts_WhileTheElapsedFinishWaitsForTheRenderer_KeepsTheBar(bool startsOnTheRenderer)
    {
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Delay, TimeSpan.Zero));
        State.Track().Dispose();
        bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));
        var removed = 0;
        bar.OnMarkupUpdated += (_, _) => removed += Drawn(bar) ? 0 : 1;

        await bar.InvokeAsync(() =>
        {
            OnAnotherThread(() =>
            {
                _clock.Advance(LoadingBarTimeline.FinishDuration);
                if (!startsOnTheRenderer)
                {
                    State.Begin();
                }
            });
            if (startsOnTheRenderer)
            {
                State.Begin();
            }
        });
        await CatchUpAsync(bar);

        Assert.True(Active(bar));
        Assert.Equal(0, removed);
        Assert.Equal(0, _clock.Pending);
    }

    [Fact]
    public async Task TwoLoadsInARow_WhileTheElapsedDelayOfTheFirstWaits_AreTimedFromTheSecond()
    {
        var bar = Render<LyraLoadingBar>();
        var first = State.Track();
        bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));

        await bar.InvokeAsync(() =>
        {
            OnAnotherThread(() => _clock.Advance(TimeSpan.FromMilliseconds(400)));
            first.Dispose();
            _clock.Advance(TimeSpan.FromMilliseconds(60));
            State.Begin();
        });
        await CatchUpAsync(bar);
        Assert.False(Drawn(bar));

        Advance(bar, 399);
        await CatchUpAsync(bar);
        Assert.False(Drawn(bar));
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        bar.WaitForAssertion(() => Assert.True(Active(bar)));
    }

    [Fact]
    public async Task ALoadThatStartsAndEnds_WhileTheElapsedFinishWaits_GetsAWholeFinish()
    {
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Delay, TimeSpan.Zero));
        State.Track().Dispose();
        bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));

        await bar.InvokeAsync(() =>
        {
            OnAnotherThread(() => _clock.Advance(LoadingBarTimeline.FinishDuration));
            State.Track().Dispose();
        });
        await CatchUpAsync(bar);

        Assert.True(Drawn(bar));
        Advance(bar, 1000);
        bar.WaitForAssertion(() => Assert.False(Drawn(bar)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ABarRemoved_WhileAnElapsedDelayOrANewLoadWaits_IsNeitherDrawnNorTimed(bool elapsed)
    {
        var bar = Render<LyraLoadingBar>();
        if (elapsed)
        {
            State.Begin();
            bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));
        }

        var renders = bar.RenderCount;
        await bar.InvokeAsync(() =>
        {
            OnAnotherThread(() =>
            {
                if (elapsed)
                {
                    _clock.Advance(TimeSpan.FromMilliseconds(400));
                }
                else
                {
                    State.Begin();
                }
            });
            bar.Instance.Dispose();
        });
        await CatchUpAsync(bar);

        Assert.Equal(renders, bar.RenderCount);
        Assert.Equal(0, _clock.Pending);
    }

    [Fact]
    public async Task ABackgroundCall_IsNeverCounted_HoweverDeepTheHandlerThatTracksIt()
    {
        var state = State;
        var changes = 0;
        state.Changed += () => changes++;

        // An HTTP handler of the host: it tracks every call and knows nothing of the scope its caller opened.
        async Task SendAsync()
        {
            using var tracked = state.Track();
            state.Report(50);
            await Task.Yield();
            Assert.False(state.Loading);
        }

        async Task RefreshAsync()
        {
            using var background = LyraLoadingState.Background();
            await SendAsync();
            state.Begin();
            state.End();
        }

        await RefreshAsync();
        Assert.Equal(0, changes);

        // The scope ended with the method that opened it.
        using var foreground = state.Track();
        Assert.True(state.Loading);

        // A background call beside a load that runs neither ends it nor moves its figure.
        await RefreshBesideAsync();
        Assert.True(state.Loading);
        Assert.Equal(0, state.Value);

        async Task RefreshBesideAsync()
        {
            using var background = LyraLoadingState.Background();
            using (LyraLoadingState.Background())
            {
                state.End();
            }

            // The inner scope gave the outer one back.
            state.End();
            state.Report(80);
            await Task.Yield();
        }
    }

    [Fact]
    public void ALoadStartedOutside_AndDisposedInABackgroundScope_StillEnds()
    {
        var tracked = State.Track();

        using (LyraLoadingState.Background())
        {
            tracked.Dispose();
        }

        Assert.False(State.Loading);
    }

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
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Mode, LyraLoadingBarMode.Continuous).Add(component => component.Delay, TimeSpan.Zero));

        state.Begin();
        bar.WaitForAssertion(() => Assert.Single(bar.FindAll(".lyra-loading-bar__track")));
        Assert.DoesNotContain("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal);

        state.End();

        // Right after the load, the bar is still drawn, marked as finishing, and carries no bucket
        // class that would pin it at the width the curve had reached.
        bar.WaitForAssertion(() => Assert.Contains("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal));
        Assert.Equal("lyra-loading-bar__indicator", bar.Find(".lyra-loading-bar__indicator").ClassName);

        bar.WaitForAssertion(() => Assert.Equal(1, _clock.Pending));
        _clock.Advance(LoadingBarTimeline.FinishDuration);

        bar.WaitForAssertion(() => Assert.Empty(bar.FindAll(".lyra-loading-bar__track")));
        Assert.DoesNotContain("lyra-loading-bar--done", bar.Find(".lyra-loading-bar").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadingBar_NewLoadDuringTheFinish_TakesTheBarBack()
    {
        var state = Services.GetRequiredService<LyraLoadingState>();
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Delay, TimeSpan.Zero));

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
        var bar = Render<LyraLoadingBar>(parameters => parameters.Add(component => component.Mode, LyraLoadingBarMode.Continuous).Add(component => component.Delay, TimeSpan.Zero));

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
