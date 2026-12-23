using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// The journal page while the browser scrolls its lines back to the top: that takes a moment, during which a live answer
/// comes in, the page is left or the circuit is lost.
/// </summary>
public sealed class JournalScrollTests : JournalStageContext
{
    private readonly BunitJSModuleInterop _grid;

    public JournalScrollTests()
    {
        _grid = JSInterop.SetupModule(LyraModules.Grid);
        _grid.Mode = JSRuntimeMode.Loose;
    }

    private static Task ViewAsync(IRenderedComponent<JournalStage> stage, double top) =>
        stage.InvokeAsync(() => stage.FindComponent<LyraDataGrid<LyraJournalEntry>>().Instance.OnViewportChangedAsync(top, 400d));

    private void Arrive(int sequence)
    {
        _journal.Lines.Add(JournalTestSource.Line(sequence));
        _journal.Version = $"v{sequence}";
    }

    /// <summary>Chooses a level, which waits for the browser to scroll.</summary>
    private async Task<(Task Change, JSRuntimeInvocationHandler Scroll)> ChooseAndScrollAsync(IRenderedComponent<JournalStage> stage)
    {
        var scroll = _grid.SetupVoid("scrollToOffset", _ => true);
        var change = ChooseLevelAsync(stage, LyraLogLevel.Error);
        await Eventually.UntilAsync(() => scroll.Invocations.Count > 0);
        return (change, scroll);
    }

    // An answer of the live updates that lands meanwhile knows the instant it was read at, not the one of the new filter:
    // while the updates are paused, nothing would bring in the lines written since.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AFilter_IsReadAsOfNow_WhateverLandsWhileTheBrowserScrolls(bool paused)
    {
        using var culture = CultureScope.Use("en-IE");
        _journal.With(300);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        var turn = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.ReadAsync)] = _ => turn.Task;
        Arrive(301);
        var asked = _journal.Queries.Count;
        _journal.Changed!();
        await Eventually.UntilAsync(() => _journal.Queries.Count > asked);
        if (paused)
        {
            await Button(stage, "Pause live updates").ClickAsync(new());
        }

        var (change, scroll) = await ChooseAndScrollAsync(stage);
        _source.Holds.Clear();
        await stage.InvokeAsync(turn.SetResult);
        await NothingEscapesAsync(stage);
        Arrive(302);
        await stage.InvokeAsync(() => scroll.SetVoidResult());
        await change;
        await NothingEscapesAsync(stage);

        var first = _journal.Queries.Last(query => query.Page == 1);
        Assert.Equal((LyraLogLevel.Error, null), (first.Level, first.To));
        Assert.Contains("line 302", Rows(stage)[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ACircuitLostWhileTheBrowserScrolls_IsNoFailureOfTheFilter()
    {
        _journal.With(500);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        var late = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.ReadAsync)] = _ => late.Task;
        var asked = _journal.Queries.Count;
        var block = ViewAsync(stage, 200 * 40d);
        await Eventually.UntilAsync(() => _journal.Queries.Count > asked);
        var (change, scroll) = await ChooseAndScrollAsync(stage);
        var read = _journal.Queries.Count;

        stage.Render(parameters => parameters.Add(component => component.Shown, false));
        await stage.InvokeAsync(() => late.SetException(new IOException("gone")));
        await stage.InvokeAsync(() => scroll.SetException(new JSDisconnectedException("gone")));
        await change;
        await block;

        await NothingEscapesAsync(stage);
        Assert.Equal(read, _journal.Queries.Count);
    }

    [Fact]
    public async Task AScrollThatFails_IsNeverHidden()
    {
        _journal.With(5);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        var (change, scroll) = await ChooseAndScrollAsync(stage);

        await stage.InvokeAsync(() => scroll.SetException(new JSException("broken")));

        await Assert.ThrowsAsync<JSException>(() => change);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheNewestLines_AreReadOnceTheBrowserScrolled_UnlessNobodyIsLeft(bool lost)
    {
        _journal.With(5);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        await TellAsync(stage, atTop: false);
        Arrive(6);
        _journal.Changed!();
        stage.WaitForAssertion(() => Assert.NotEmpty(stage.FindAll(".lyra-journal__waiting button")));
        var read = _journal.Queries.Count;
        var scroll = _grid.SetupVoid("scrollToOffset", _ => true);
        var shown = stage.Find(".lyra-journal__waiting button").ClickAsync(new());
        await Eventually.UntilAsync(() => scroll.Invocations.Count > 0);

        await stage.InvokeAsync(() =>
        {
            if (lost)
            {
                scroll.SetException(new JSDisconnectedException("gone"));
            }
            else
            {
                scroll.SetVoidResult();
            }
        });
        await shown;

        await NothingEscapesAsync(stage);
        Assert.Equal(lost, _journal.Queries.Count == read);
        Assert.Equal(!lost, Rows(stage)[0].Contains("line 6", StringComparison.Ordinal));
    }

    // The scroll was asked for the lines of the first source: once it ends, those of the other keep the instant they were read at.
    [Fact]
    public async Task AnotherSourceShownWhileTheBrowserScrolls_IsNotReadAgain()
    {
        _journal.With(5);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        var (change, scroll) = await ChooseAndScrollAsync(stage);
        var other = new JournalTestSource().With(300);
        stage.Render(parameters => parameters.Add(component => component.Source, other));
        stage.WaitForAssertion(() => Assert.Contains("line 300", Rows(stage)[0], StringComparison.Ordinal));
        await NothingEscapesAsync(stage);
        var read = other.Queries.Count;

        await stage.InvokeAsync(() => scroll.SetVoidResult());
        await change;
        await NothingEscapesAsync(stage);
        Assert.Equal(read, other.Queries.Count);
        await ViewAsync(stage, 150 * 40d);

        Assert.Equal(other.Lines[^1].Timestamp, other.Queries[^1].To);
    }

    // The button that opened the dialog may be gone with its line: the script is asked to keep the focus in the page.
    [Fact]
    public async Task ADialogOpenedFromTheLines_KeepsTheFocusInThePage_OnceClosed()
    {
        using var culture = CultureScope.Use("en-IE");
        _journal.With(2);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));

        var entry = Button(stage, "View the line").ClickAsync(new());
        stage.WaitForAssertion(() => Assert.Single(stage.FindComponents<LyraJournalEntryView>()));
        Assert.DoesNotContain(_script.Invocations, call => call.Identifier == "keepFocus");
        await Button(stage, "Close").ClickAsync(new());
        await entry;
        Assert.Single(_script.Invocations, call => call.Identifier == "keepFocus");

        var rules = await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Single(stage.FindComponents<LyraJournalRules>()));
        stage.Render(parameters => parameters.Add(component => component.Shown, false));
        await Button(stage, "Close").ClickAsync(new());
        await rules;
        // The page is left: there is nothing to focus in it any more.
        Assert.Single(_script.Invocations, call => call.Identifier == "keepFocus");
    }
}
