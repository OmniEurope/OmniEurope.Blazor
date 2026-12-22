using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// <see cref="LyraSystemJournalPage"/> over a source that is slow, ignores a cancellation, fails after the reader left,
/// or is replaced by another: nothing late reaches the reader, and nothing the reader asked for stays without an answer.
/// </summary>
public sealed class SystemJournalRobustnessTests : LyraBunitContext
{
    private readonly JournalTestSource _journal = new();
    private readonly HeldJournalSource _source;
    private readonly BunitJSModuleInterop _script;

    public SystemJournalRobustnessTests()
    {
        _source = new HeldJournalSource(_journal);
        Services.AddSingleton<TimeProvider>(new FixedTimeProvider(JournalTestSource.Now));
        _script = JSInterop.SetupModule(LyraModules.SystemJournal);
        _script.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<JournalStage> RenderStage(Dictionary<string, object>? more = null) => Render<JournalStage>(stage => stage
        .Add(component => component.Source, _source)
        .Add(component => component.More, more ?? []));

    private static string[] Rows(IRenderedComponent<JournalStage> stage) =>
        [.. stage.FindAll("tbody tr[data-lyra-row-index]").Select(row => row.TextContent)];

    private Task TellAsync(IRenderedComponent<JournalStage> stage, bool atTop)
    {
        var browser = (DotNetObjectReference<JournalBrowser>)_script.Invocations["attach"][0].Arguments[1]!;
        return stage.InvokeAsync(() => browser.Value.OnBrowserChangedAsync(true, atTop));
    }

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<JournalStage> stage, string name) => stage.FindAll("button")
        .First(button => button.TextContent.Trim() == name || button.GetAttribute("aria-label") == name);

    /// <summary>Chooses an entry of the menu of the page; the task it gives completes with what the entry started.</summary>
    private static async Task<Task> ChooseAsync(IRenderedComponent<JournalStage> stage, string entry)
    {
        await stage.Find(".lyra-page-header__menu button").ClickAsync(new());
        stage.WaitForAssertion(() => Assert.Contains(stage.FindAll("[role=menuitem]"), item => item.TextContent.Trim() == entry));
        return stage.FindAll("[role=menuitem]").First(item => item.TextContent.Trim() == entry).ClickAsync(new());
    }

    private static Task ChooseLevelAsync(IRenderedComponent<JournalStage> stage, LyraLogLevel level) =>
        stage.InvokeAsync(() => stage.FindComponent<LyraDropDown<LyraLogLevel?>>().Instance.ValueChanged.InvokeAsync(level));

    /// <summary>Lets what waits for the dispatcher run, then checks that nothing reached the renderer.</summary>
    private async Task NothingEscapesAsync(IRenderedComponent<JournalStage> stage)
    {
        for (var pass = 0; pass < 10; pass++)
        {
            await stage.InvokeAsync(async () => await Task.Yield());
        }

        Assert.False(Renderer.UnhandledException.IsCompleted, Renderer.UnhandledException.IsCompleted ? (await Renderer.UnhandledException).ToString() : null);
    }

    public static TheoryData<string, bool> ReadingMembers { get; } = new MatrixTheoryData<string, bool>(
        [
            nameof(ILyraJournalSource.GetCapabilitiesAsync), nameof(ILyraJournalSource.GetFilesAsync), nameof(ILyraJournalSource.ReadAsync),
            nameof(ILyraJournalSource.GetVersionAsync), nameof(ILyraJournalSource.WatchAsync)
        ],
        [false, true]);

    // On Blazor Server an exception that reaches the renderer ends the circuit, whatever page is then on screen.
    [Theory]
    [MemberData(nameof(ReadingMembers))]
    public async Task OnceThePageIsLeft_AReadingThatFails_ReachesNobody(string member, bool wrapsTheCancellation)
    {
        _journal.With(3);
        var late = new TaskCompletionSource();
        _source.Holds[member] = wrapsTheCancellation ? HeldJournalSource.WrapCancellationAsync : _ => late.Task;
        var stage = RenderStage();
        if (member == nameof(ILyraJournalSource.GetVersionAsync))
        {
            stage.WaitForAssertion(() => Assert.NotNull(_journal.Changed));
            _journal.Changed!();
        }

        stage.WaitForAssertion(() => Assert.Contains(member, _source.Asked));
        stage.Render(parameters => parameters.Add(component => component.Shown, false));
        await stage.InvokeAsync(() => late.SetException(new HttpRequestException("gone")));

        await NothingEscapesAsync(stage);
    }

    [Fact]
    public async Task ASubscription_ThatCannotEnd_ReachesNobody()
    {
        _source.Holds[HeldJournalSource.Unwatch] = _ => throw new HttpRequestException("gone");
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.Contains(nameof(ILyraJournalSource.WatchAsync), _source.Asked));

        stage.Render(parameters => parameters.Add(component => component.Shown, false));

        await stage.WaitForAssertionAsync(() => Assert.Contains(HeldJournalSource.Unwatch, _source.Asked));
        await NothingEscapesAsync(stage);
    }

    [Fact]
    public async Task OnceThePageIsLeft_APreviewOfAPurgeThatFails_ReachesNobody()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Holds[nameof(ILyraJournalSource.PreviewPurgeAsync)] = HeldJournalSource.WrapCancellationAsync;
        var stage = RenderStage();
        var purge = await ChooseAsync(stage, "Purge old files");
        stage.WaitForAssertion(() => Assert.Contains(nameof(ILyraJournalSource.PreviewPurgeAsync), _source.Asked));
        stage.Render(parameters => parameters.Add(component => component.Shown, false));

        await NothingEscapesAsync(stage);
        Assert.False(purge.IsFaulted);
    }

    // What was confirmed is deleted whether the reader waits or not: they are told either way.
    [Theory]
    [InlineData(false, "Log files deleted: 2.")]
    [InlineData(true, "The log service did not answer as expected.")]
    public async Task APurge_GoesToItsEnd_AndIsTold_OnceThePageIsLeft(bool fails, string told)
    {
        using var culture = CultureScope.Use("en-IE");
        var answer = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.PurgeAsync)] = token => answer.Task.WaitAsync(token);
        var stage = RenderStage();
        var purge = await ChooseAsync(stage, "Purge old files");
        stage.WaitForAssertion(() => Assert.Contains("deleted for good: 2", stage.Markup, StringComparison.Ordinal));
        await Button(stage, "Delete").ClickAsync(new());
        stage.Render(parameters => parameters.Add(component => component.Shown, false));

        await stage.InvokeAsync(() =>
        {
            if (fails)
            {
                answer.SetException(new HttpRequestException("gone"));
            }
            else
            {
                answer.SetResult();
            }
        });
        await purge;

        stage.WaitForAssertion(() => Assert.Contains(told, stage.Markup, StringComparison.Ordinal));
        await NothingEscapesAsync(stage);
    }

    [Fact]
    public async Task OnceThePageIsLeft_ADownloadThatFails_ReachesNobody()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Holds[nameof(ILyraJournalSource.OpenFileAsync)] = HeldJournalSource.WrapCancellationAsync;
        var stage = RenderStage();
        await stage.InvokeAsync(() => stage.FindComponent<LyraDropDown<string>>().Instance.ValueChanged.InvokeAsync("app-2.json"));
        var download = Button(stage, "Download").ClickAsync(new());

        stage.Render(parameters => parameters.Add(component => component.Shown, false));

        await NothingEscapesAsync(stage);
        await download;
    }

    [Fact]
    public async Task OnceTheRulesAreClosed_AReadingThatFails_ReachesNobody()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Holds[nameof(ILyraJournalSource.GetRulesAsync)] = HeldJournalSource.WrapCancellationAsync;
        var stage = RenderStage();
        var rules = await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Contains(nameof(ILyraJournalSource.GetRulesAsync), _source.Asked));

        await Button(stage, "Close").ClickAsync(new());

        await NothingEscapesAsync(stage);
        await rules;
    }

    // The service of LyraEuropa.Diagnostics may take eleven seconds to change a rule.
    [Theory]
    [InlineData(false, "Exclusion rule added.")]
    [InlineData(true, "This rule already exists.")]
    public async Task RulesClosedDuringAChange_LetItFinish_AndSayHowItEnded(bool refused, string told)
    {
        using var culture = CultureScope.Use("en-IE");
        _journal.With(1);
        var answer = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = token => answer.Task.WaitAsync(token);
        var stage = RenderStage();
        var rules = await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Single(stage.FindComponents<LyraJournalRules>()));
        await stage.InvokeAsync(() => stage.FindComponent<LyraJournalRules>().FindComponents<LyraTextBox>()[0].Instance.ValueChanged.InvokeAsync("heartbeat"));
        var adding = Button(stage, "Add the rule").ClickAsync(new());
        await Button(stage, "Close").ClickAsync(new());
        await rules;
        Assert.Empty(stage.FindComponents<LyraJournalRules>());
        var read = _journal.Queries.Count;

        await stage.InvokeAsync(() =>
        {
            if (refused)
            {
                answer.SetException(new LyraJournalException(LyraJournalError.Conflict));
            }
            else
            {
                answer.SetResult();
            }
        });
        await adding;

        stage.WaitForAssertion(() => Assert.Contains(told, stage.Markup, StringComparison.Ordinal));
        Assert.Equal(refused ? 0 : 1, _journal.Rules.Count);
        if (!refused)
        {
            // The lines the rule filters out leave the page without waiting for the next live update.
            stage.WaitForAssertion(() => Assert.True(_journal.Queries.Count > read));
        }

        await NothingEscapesAsync(stage);
    }

    [Fact]
    public async Task AFilterChangedDuringALiveTurn_IsReadAsOfNow()
    {
        _journal.With(500);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        var turn = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.ReadAsync)] = token => turn.Task.WaitAsync(token);
        _journal.Lines.Add(JournalTestSource.Line(501, message: "late"));
        _journal.Version = "2";
        var asked = _journal.Queries.Count;
        _journal.Changed!();
        stage.WaitForAssertion(() => Assert.True(_journal.Queries.Count > asked));

        var filtered = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.ReadAsync)] = token => filtered.Task.WaitAsync(token);
        var change = ChooseLevelAsync(stage, LyraLogLevel.Information);
        // The turn ends without its answer while the lines of the new filter are on their way.
        await NothingEscapesAsync(stage);
        _source.Holds.Clear();
        await stage.InvokeAsync(filtered.SetResult);
        await change;
        await stage.InvokeAsync(() => stage.FindComponent<LyraDataGrid<LyraJournalEntry>>().Instance.OnViewportChangedAsync(150 * 40d, 400d));

        var further = _journal.Queries[^1];
        Assert.True(further.Page > 1);
        Assert.Equal((LyraLogLevel.Information, _journal.Lines[^1].Timestamp), (further.Level, further.To));
    }

    [Fact]
    public async Task AFilterChangedWhileNewLinesAreCounted_CountsNothing()
    {
        _journal.With(5);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        await TellAsync(stage, atTop: false);
        var count = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.ReadAsync)] = _ => count.Task;
        _journal.Lines.Add(JournalTestSource.Line(6));
        _journal.Version = "2";
        var asked = _journal.Queries.Count;
        _journal.Changed!();
        stage.WaitForAssertion(() => Assert.True(_journal.Queries.Count > asked));

        _source.Holds.Clear();
        // Nothing of the level chosen: compared with it, the count of the previous lines would announce them all.
        _journal.Lines.Clear();
        await ChooseLevelAsync(stage, LyraLogLevel.Critical);
        await stage.InvokeAsync(count.SetResult);
        await NothingEscapesAsync(stage);

        Assert.Empty(stage.FindAll(".lyra-journal__waiting button"));
    }

    // The browser may report a scroll while the page goes away: the lines that waited are not read for nobody.
    [Fact]
    public async Task AScrollReportedOnceThePageIsLeft_ReadsNothing()
    {
        _journal.With(5);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        await TellAsync(stage, atTop: false);
        _journal.Lines.Add(JournalTestSource.Line(6));
        _journal.Version = "2";
        _journal.Changed!();
        stage.WaitForAssertion(() => Assert.NotEmpty(stage.FindAll(".lyra-journal__waiting button")));
        var browser = ((DotNetObjectReference<JournalBrowser>)_script.Invocations["attach"][0].Arguments[1]!).Value;
        stage.Render(parameters => parameters.Add(component => component.Shown, false));
        var read = _journal.Queries.Count;

        await stage.InvokeAsync(() => browser.OnBrowserChangedAsync(true, true));

        await NothingEscapesAsync(stage);
        Assert.Equal(read, _journal.Queries.Count);
    }

    [Fact]
    public async Task AnotherSource_IsReadFromItsTop_WhereverTheReaderWas()
    {
        _journal.With(3);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        await TellAsync(stage, atTop: false);
        var other = new JournalTestSource().With(2);

        stage.Render(parameters => parameters.Add(component => component.Source, other));
        stage.WaitForAssertion(() => Assert.NotNull(other.Changed));
        stage.WaitForAssertion(() => Assert.Equal(2, Rows(stage).Length));
        other.Lines.Add(JournalTestSource.Line(3, message: "fresh"));
        other.Version = "2";
        other.Changed!();

        stage.WaitForAssertion(() => Assert.Contains("fresh", Rows(stage)[0], StringComparison.Ordinal));
    }

    [Fact]
    public async Task AnotherSource_StartsWithTheFiltersOfAFreshPage()
    {
        _journal.With(1);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        await ChooseLevelAsync(stage, LyraLogLevel.Critical);
        await stage.InvokeAsync(() => stage.FindComponent<LyraTextBox>().Instance.ValueChanged.InvokeAsync("boom"));
        await stage.InvokeAsync(() => stage.FindComponents<LyraDateTimePicker>()[0].Instance.ValueChanged.InvokeAsync(null));
        await stage.InvokeAsync(() => stage.FindComponents<LyraDateTimePicker>()[1].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 1, 30)));
        var other = new JournalTestSource().With(2);

        stage.Render(parameters => parameters.Add(component => component.Source, other));

        stage.WaitForAssertion(() => Assert.NotEmpty(other.Queries));
        var first = other.Queries[0];
        Assert.Equal((null, null, null), (first.Level, first.Text, first.To));
        Assert.Equal(JournalTestSource.Now.AddHours(-72), first.From);
    }

    [Theory]
    [InlineData(nameof(ILyraJournalSource.GetVersionAsync))]
    [InlineData(HeldJournalSource.Unwatch)]
    public void ASourceThatNeverAnswers_DoesNotDelayTheNextOne(string member)
    {
        _journal.With(1);
        _source.Holds[member] = _ => Task.Delay(Timeout.Infinite, CancellationToken.None);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.NotNull(_journal.Changed));
        stage.WaitForAssertion(() => Assert.NotEmpty(Rows(stage)));
        if (member != HeldJournalSource.Unwatch)
        {
            _journal.Changed!();
            stage.WaitForAssertion(() => Assert.Contains(member, _source.Asked));
        }

        var other = new JournalTestSource().With(2);
        stage.Render(parameters => parameters.Add(component => component.Source, other));

        stage.WaitForAssertion(() => Assert.Equal(2, Rows(stage).Length));
    }

    [Fact]
    public async Task APurgeConfirmedAfterTheSourceChanged_DeletesWhatWasOnScreen()
    {
        using var culture = CultureScope.Use("en-IE");
        var stage = RenderStage();
        var purge = await ChooseAsync(stage, "Purge old files");
        stage.WaitForAssertion(() => Assert.Contains("deleted for good: 2", stage.Markup, StringComparison.Ordinal));
        var other = new JournalTestSource { Files = [new("other.json", 1, JournalTestSource.Now)] }.With(1);
        stage.Render(parameters => parameters.Add(component => component.Source, other));
        stage.WaitForAssertion(() => Assert.Single(Rows(stage)));

        await Button(stage, "Delete").ClickAsync(new());
        await purge;

        Assert.Empty(other.Writes);
        Assert.Equal(["PurgeAsync 14"], _journal.Writes);
        Assert.Equal(["other.json"], stage.FindComponent<LyraDropDown<string>>().Instance.Options.Select(option => option.Value));
    }

    // A disabled button that holds the focus loses it to the page, where Escape no longer reaches the dialog.
    [Fact]
    public async Task ThePurgeButton_KeepsTheFocus_WhileWhatItDeletesIsUnknown()
    {
        using var culture = CultureScope.Use("en-IE");
        var stage = RenderStage();
        var purge = await ChooseAsync(stage, "Purge old files");
        stage.WaitForAssertion(() => Assert.Contains("deleted for good: 2", stage.Markup, StringComparison.Ordinal));
        Assert.False(Button(stage, "Delete").HasAttribute("aria-disabled"));
        var slow = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.PreviewPurgeAsync)] = _ => slow.Task;

        var typed = stage.InvokeAsync(() => stage.FindComponent<LyraNumeric<int>>().Instance.ValueChanged.InvokeAsync(3));

        stage.WaitForAssertion(() => Assert.Equal("true", Button(stage, "Delete").GetAttribute("aria-disabled")));
        Assert.False(Button(stage, "Delete").HasAttribute("disabled"));
        await Button(stage, "Delete").ClickAsync(new());
        Assert.False(purge.IsCompleted);
        await stage.InvokeAsync(slow.SetResult);
        await typed;
        await Button(stage, "Delete").ClickAsync(new());
        await purge;
        Assert.Equal(["PurgeAsync 3"], _journal.Writes);
    }

    [Fact]
    public void ASourceWithoutRules_IsNeverAskedForTheFilteredLines()
    {
        _journal.Capabilities = new LyraJournalCapabilities();
        _journal.With(1);

        var stage = RenderStage(new() { [nameof(LyraSystemJournalPage.Excluded)] = true });

        stage.WaitForAssertion(() => Assert.NotEmpty(_journal.Queries));
        Assert.All(_journal.Queries, query => Assert.False(query.Excluded));
    }

    [Fact]
    public void TheStateOfTheLiveUpdates_IsOutsideWhatAPhoneFolds()
    {
        using var culture = CultureScope.Use("en-IE");
        var stage = RenderStage();

        var state = Assert.Single(stage.FindAll(".lyra-page-header .lyra-badge"));

        Assert.Equal("Live", state.TextContent.Trim());
        Assert.Null(state.Closest(".lyra-page-header__details"));
    }

    [Fact]
    public async Task ARow_ShowsTwoActions_AndKeepsTheOthersInItsMenu()
    {
        using var culture = CultureScope.Use("en-IE");
        _journal.With(1);
        var stage = RenderStage();
        stage.WaitForAssertion(() => Assert.Single(Rows(stage)));

        var actions = stage.FindAll("tbody tr[data-lyra-row-index] button");
        Assert.Equal(["View the line", "More actions"], actions.Select(action => action.GetAttribute("aria-label")));
        await actions[1].ClickAsync(new());

        stage.WaitForAssertion(() => Assert.Equal(
            ["Copy the message", "Copy the correlation ID", "Exclude lines like this one"],
            stage.FindAll("[role=menuitem]").Select(item => item.TextContent.Trim())));
    }

    [Fact]
    public void APeriodWithoutEnd_IsNoPeriod()
    {
        _journal.With(1);

        var stage = RenderStage(new() { [nameof(LyraSystemJournalPage.Period)] = TimeSpan.MaxValue });

        stage.WaitForAssertion(() => Assert.NotEmpty(_journal.Queries));
        Assert.Null(_journal.Queries[0].From);
    }

    [Fact]
    public void ALongMessage_IsNeverCutInsideACharacter()
    {
        var message = new string('x', 299) + "\U0001F600 and more";
        _journal.Lines.Add(JournalTestSource.Line(1, message: message));

        var stage = RenderStage();

        stage.WaitForAssertion(() => Assert.Contains(new string('x', 299) + "…", Rows(stage)[0], StringComparison.Ordinal));
        Assert.Equal(new string('x', 299), JournalLineText.SuggestPattern(message, 300));
        Assert.Equal(new string('x', 299) + "\U0001F600", JournalLineText.SuggestPattern(message, 301));
    }

    // The reader closed the rules, then went elsewhere or saw another source open: the change still says how it ended,
    // and there are no lines of that source left to read again.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARuleAddedOnceItsLinesAreGone_IsTold_AndReadsNothing(bool leaves)
    {
        using var culture = CultureScope.Use("en-IE");
        var answer = new TaskCompletionSource();
        _source.Holds[nameof(ILyraJournalSource.AddRuleAsync)] = token => answer.Task.WaitAsync(token);
        var stage = RenderStage();
        var rules = await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Single(stage.FindComponents<LyraJournalRules>()));
        await stage.InvokeAsync(() => stage.FindComponent<LyraJournalRules>().FindComponents<LyraTextBox>()[0].Instance.ValueChanged.InvokeAsync("heartbeat"));
        var adding = Button(stage, "Add the rule").ClickAsync(new());
        await Button(stage, "Close").ClickAsync(new());
        await rules;
        var other = new HeldJournalSource(new JournalTestSource());
        other.Holds[nameof(ILyraJournalSource.GetCapabilitiesAsync)] = token => Task.Delay(Timeout.Infinite, token);
        stage.Render(parameters => parameters.Add(component => component.Shown, !leaves).Add(component => component.Source, other));
        var read = _journal.Queries.Count;

        await stage.InvokeAsync(answer.SetResult);
        await adding;

        stage.WaitForAssertion(() => Assert.Contains("Exclusion rule added.", stage.Markup, StringComparison.Ordinal));
        Assert.Single(_journal.Rules);
        await NothingEscapesAsync(stage);
        Assert.Equal(read, _journal.Queries.Count);
    }

    [Fact]
    public async Task TheOpenRules_ShowNoForm_UntilTheNewSourceSaysWhatItCanDo()
    {
        using var culture = CultureScope.Use("en-IE");
        var stage = RenderStage();
        var rules = await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Single(stage.FindComponents<LyraJournalRules>()));
        var answer = new TaskCompletionSource();
        var other = new HeldJournalSource(new JournalTestSource());
        other.Holds[nameof(ILyraJournalSource.GetCapabilitiesAsync)] = token => answer.Task.WaitAsync(token);

        stage.Render(parameters => parameters.Add(component => component.Source, other));

        stage.WaitForAssertion(() => Assert.Empty(stage.FindComponents<LyraJournalRules>()));
        await stage.InvokeAsync(answer.SetResult);
        stage.WaitForAssertion(() => Assert.Same(other, stage.FindComponent<LyraJournalRules>().Instance.Source));
        await Button(stage, "Close").ClickAsync(new());
        await rules;
    }

    [Fact]
    public async Task ASourceChosenInTheOpenRules_ReachesThem()
    {
        using var culture = CultureScope.Use("en-IE");
        _journal.Rules.Add(new LyraJournalRule("a", new LyraJournalRuleDraft("of the first")));
        var stage = RenderStage();
        var rules = await ChooseAsync(stage, "Exclusion rules");
        stage.WaitForAssertion(() => Assert.Contains("of the first", stage.Markup, StringComparison.Ordinal));
        var other = new JournalTestSource();
        other.Rules.Add(new LyraJournalRule("b", new LyraJournalRuleDraft("of the second")));

        stage.Render(parameters => parameters.Add(component => component.Source, other));
        stage.WaitForAssertion(() => Assert.Contains("of the second", stage.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("of the first", stage.Markup, StringComparison.Ordinal);

        stage.Render(parameters => parameters.Add(component => component.Source, new JournalTestSource { Capabilities = new LyraJournalCapabilities() }));
        stage.WaitForAssertion(() => Assert.Contains("The log service does not offer this action.", stage.Markup, StringComparison.Ordinal));
        await Button(stage, "Close").ClickAsync(new());
        await rules;
    }
}
