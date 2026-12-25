using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// <see cref="LyraSystemJournalPage"/> over a source the test holds: what it asks, what it shows and hides, and the live
/// updates, which never blank the rows, never light the loading bar and never move what is read.
/// </summary>
public sealed class SystemJournalPageTests : LyraBunitContext
{
    private readonly JournalTestSource _source = new();
    private readonly BunitJSModuleInterop _script;
    private int _warnings;

    public SystemJournalPageTests()
    {
        Services.AddSingleton<TimeProvider>(new FixedTimeProvider(JournalTestSource.Now));
        Services.AddSingleton<ILoggerFactory>(new CallbackLoggerFactory(() => _warnings++));
        _script = JSInterop.SetupModule(LyraModules.SystemJournal);
        _script.Mode = JSRuntimeMode.Loose;
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private IRenderedComponent<LyraComponentsHost> RenderPage(Action<ComponentParameterCollectionBuilder<LyraSystemJournalPage>>? more = null) =>
        Render<LyraComponentsHost>(host => host
            .Add(component => component.OverlayService, Services.GetRequiredService<LyraOverlayService>())
            .AddChildContent<LyraSystemJournalPage>(page =>
            {
                page.Add(component => component.Source, _source).Add(component => component.TimeZone, TimeZoneInfo.Utc);
                more?.Invoke(page);
            }));

    private static IRenderedComponent<LyraDataGrid<LyraJournalEntry>> Grid(IRenderedComponent<LyraComponentsHost> page) =>
        page.FindComponent<LyraDataGrid<LyraJournalEntry>>();

    private static string[] Rows(IRenderedComponent<LyraComponentsHost> page) =>
        [.. page.FindAll("tbody tr[data-lyra-row-index]").Select(row => row.TextContent)];

    /// <summary>Tells the page what its script would: the tab shown or not, the lines at their top or not.</summary>
    private Task TellAsync(IRenderedComponent<LyraComponentsHost> page, bool visible, bool atTop)
    {
        var browser = (DotNetObjectReference<JournalBrowser>)_script.Invocations["attach"][0].Arguments[1]!;
        return page.InvokeAsync(() => browser.Value.OnBrowserChangedAsync(visible, atTop));
    }

    /// <summary>Clicks the button that carries <paramref name="name"/>, as its text or as its accessible name.</summary>
    private static Task ClickAsync(IRenderedComponent<LyraComponentsHost> page, string name) => page.FindAll("button")
        .First(button => button.TextContent.Trim() == name || button.GetAttribute("aria-label") == name)
        .ClickAsync(new());

    /// <summary>Opens the menu of the first line.</summary>
    private static async Task OpenRowMenuAsync<TComponent>(IRenderedComponent<TComponent> page)
        where TComponent : IComponent
    {
        // Not WaitForAssertion: it blocks a thread for a second at most, which a busy machine may not give it.
        await Eventually.UntilAsync(() => page.FindAll(".lyra-journal__actions .lyra-overflow-menu").Count > 0);
        await page.Find(".lyra-journal__actions .lyra-overflow-menu button").ClickAsync(new());
        await Eventually.UntilAsync(() => page.FindAll("[role=menuitem]").Count > 0);
    }

    private void Arrive(string message, LyraLogLevel level = LyraLogLevel.Error)
    {
        _source.Lines.Add(JournalTestSource.Line(_source.Lines.Count + 1, level, message));
        _source.Version = $"v{_source.Lines.Count}";
        _source.Changed!();
    }

    [Fact]
    public void ThePage_AsksForTheLastThreeDays_NewestFirst()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(3);

        var page = RenderPage();

        page.WaitForAssertion(() => Assert.Equal(3, Rows(page).Length));
        Assert.Contains("line 3", Rows(page)[0], StringComparison.Ordinal);
        var query = _source.Queries[0];
        Assert.Equal(JournalTestSource.Now.AddHours(-72), query.From);
        Assert.Null(query.To);
        Assert.Equal((LyraJournalField.Timestamp, true, false), (query.SortBy, query.Descending, query.Excluded));
        Assert.Equal("System logs", page.Find("h1").TextContent.Trim());
        Assert.Contains("Journal (3)", page.Markup, StringComparison.Ordinal);
        Assert.Contains("Filtered out (3)", page.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("style=", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ASourceThatOnlyReads_ShowsNoActionItDoesNotOffer()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Capabilities = new LyraJournalCapabilities();
        _source.With(1);

        var page = RenderPage(parameters => parameters.Add(component => component.Title, "Server log"));

        page.WaitForAssertion(() => Assert.Single(Rows(page)));
        Assert.Equal("Server log", page.Find("h1").TextContent.Trim());
        Assert.Empty(page.FindAll("[role=tab]"));
        Assert.Empty(page.FindAll(".lyra-page-header__menu"));
        Assert.All(page.FindComponents<LyraDataGridColumn<LyraJournalEntry>>(), column => Assert.False(column.Instance.Sortable));
        Assert.False(Grid(page).Instance.Filterable);
        await OpenRowMenuAsync(page);
        page.WaitForAssertion(() => Assert.Equal(["Copy the message", "Copy the correlation ID"], page.FindAll("[role=menuitem]").Select(item => item.TextContent.Trim())));
    }

    [Fact]
    public void TheSubtitle_IsTheOneOfTheHeader()
    {
        var page = RenderPage(parameters => parameters.Add(component => component.Subtitle, "Logs of the shop"));
        Assert.Equal("Logs of the shop", page.Find(".lyra-page-header__trail-text").TextContent);

        Assert.Empty(RenderPage().FindAll(".lyra-page-header__trail-text"));
    }

    // The header shows the breadcrumb of the application by itself: the subtitle then goes under it.
    [Fact]
    public void TheSubtitle_LeavesTheSecondLineToTheBreadcrumbOfTheApplication()
    {
        Services.GetRequiredService<LyraBreadcrumbService>().Set(new LyraBreadcrumbEntry("Administration", "/admin"), new LyraBreadcrumbEntry("Logs"));

        var page = RenderPage(parameters => parameters.Add(component => component.Subtitle, "Logs of the shop"));

        Assert.Contains("Administration", page.Find(".lyra-page-header .lyra-breadcrumb").TextContent, StringComparison.Ordinal);
        Assert.Equal("Logs of the shop", page.Find(".lyra-page-header__subtitle").TextContent);
    }

    [Fact]
    public async Task TheFilters_ReachTheSource()
    {
        _source.With(2);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Equal(2, Rows(page).Length));

        await page.InvokeAsync(() => page.FindComponent<LyraDropDown<string>>().Instance.ValueChanged.InvokeAsync("app-2.json"));
        await page.InvokeAsync(() => page.FindComponent<LyraDropDown<LyraLogLevel?>>().Instance.ValueChanged.InvokeAsync(LyraLogLevel.Critical));
        await page.InvokeAsync(() => page.FindComponent<LyraTextBox>().Instance.ValueChanged.InvokeAsync(" boom "));
        var pickers = page.FindComponents<LyraDateTimePicker>();
        await page.InvokeAsync(() => pickers[0].Instance.ValueChanged.InvokeAsync(null));
        await page.InvokeAsync(() => pickers[1].Instance.ValueChanged.InvokeAsync(new DateTime(2026, 1, 30, 8, 0, 0)));

        var query = _source.Queries[^1];
        Assert.Equal(("app-2.json", LyraLogLevel.Critical, "boom"), (query.File, query.Level, query.Text));
        Assert.Null(query.From);
        Assert.Equal(new DateTimeOffset(2026, 1, 30, 8, 0, 0, TimeSpan.Zero), query.To);

        // An end typed after the last reading is not the one that holds the lines still: the reading is.
        await page.InvokeAsync(() => pickers[1].Instance.ValueChanged.InvokeAsync(new DateTime(2027, 1, 1)));
        await page.InvokeAsync(() => Grid(page).Instance.RefreshAsync());
        Assert.Equal(_source.Lines[^1].Timestamp, _source.Queries[^1].To);
    }

    [Fact]
    public async Task TheTab_IsTheHostsWhenItBindsIt()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(1);
        var chosen = new List<bool>();
        var page = Render<LyraSystemJournalPage>(parameters => parameters
            .Add(component => component.Source, _source)
            .Add(component => component.Excluded, true)
            .Add(component => component.ExcludedChanged, chosen.Add));
        await Eventually.UntilAsync(() => _source.Queries[^1].Excluded);
        await OpenRowMenuAsync(page);
        Assert.DoesNotContain("Exclude lines like this one", page.Markup, StringComparison.Ordinal);

        await page.FindAll("[role=tab]")[0].ClickAsync(new());
        Assert.Equal([false], chosen);
        Assert.False(_source.Queries[^1].Excluded);

        page.Render(parameters => parameters.Add(component => component.Excluded, true));
        await Eventually.UntilAsync(() => _source.Queries[^1].Excluded);
    }

    [Fact]
    public async Task ANewLine_ComesInAtTheTop_WithoutLoadingState()
    {
        _source.With(2);
        var page = RenderPage();
        // Not WaitForAssertion, for the reason given above: the line comes through the follower, on a pool thread.
        await Eventually.UntilAsync(() => Rows(page).Length == 2);
        var loading = Services.GetRequiredService<LyraLoadingState>();
        var lit = false;
        loading.Changed += () => lit |= loading.Loading;

        await page.InvokeAsync(() => Arrive("fresh"));

        await Eventually.UntilAsync(() => Rows(page) is [var first, ..] && first.Contains("fresh", StringComparison.Ordinal));
        Assert.Contains("fresh", Rows(page)[0], StringComparison.Ordinal);
        Assert.Contains("lyra-data-grid__row--new", page.FindAll("tbody tr[data-lyra-row-index]")[0].ClassName, StringComparison.Ordinal);
        Assert.False(lit);
        Assert.DoesNotContain("lyra-loading-bar--active", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ASignalWithoutAChange_ReadsNoLine()
    {
        _source.With(2);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Equal(2, Rows(page).Length));
        var asked = _source.Queries.Count;

        _source.Changed!();

        await Eventually.UntilAsync(() => _source.VersionReads > 0);
        Assert.Equal(asked, _source.Queries.Count);
    }

    [Fact]
    public async Task FurtherDown_NewLinesAreCounted_AndComeInOnRequestOrBackAtTheTop()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(2);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Equal(2, Rows(page).Length));
        await TellAsync(page, visible: true, atTop: false);

        Arrive("first");
        page.WaitForAssertion(() => Assert.Contains("New lines: 1", page.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain(Rows(page), row => row.Contains("first", StringComparison.Ordinal));

        await ClickAsync(page, "New lines: 1");
        page.WaitForAssertion(() => Assert.Contains("first", Rows(page)[0], StringComparison.Ordinal));
        Assert.DoesNotContain("New lines", page.Markup, StringComparison.Ordinal);

        Arrive("second");
        page.WaitForAssertion(() => Assert.Contains("New lines: 1", page.Markup, StringComparison.Ordinal));
        await TellAsync(page, visible: true, atTop: true);
        page.WaitForAssertion(() => Assert.Contains("second", Rows(page)[0], StringComparison.Ordinal));
    }

    [Fact]
    public async Task PausedOrHidden_ThePageAsksNothing_ThenCatchesUp()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(1);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));

        await ClickAsync(page, "Pause live updates");
        Assert.Contains("Paused", page.Markup, StringComparison.Ordinal);
        Arrive("while paused");
        await TellAsync(page, visible: false, atTop: true);
        await ClickAsync(page, "Resume live updates");
        Assert.Equal(0, _source.VersionReads);
        Assert.Single(Rows(page));

        await TellAsync(page, visible: true, atTop: true);
        page.WaitForAssertion(() => Assert.Contains("while paused", Rows(page)[0], StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(nameof(ILyraJournalSource.GetVersionAsync))]
    [InlineData(nameof(ILyraJournalSource.ReadAsync))]
    public async Task ALiveUpdateThatFails_KeepsTheRows_SaysSo_AndRecovers(string member)
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(2);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Equal(2, Rows(page).Length));

        _source.Failures[member] = new HttpRequestException("gone");
        Arrive("late");
        page.WaitForAssertion(() => Assert.Contains("Live updates interrupted", page.Markup, StringComparison.Ordinal));
        Assert.Equal(2, Rows(page).Length);

        _source.Failures.Clear();
        _source.Changed!();
        page.WaitForAssertion(() => Assert.Contains("late", Rows(page)[0], StringComparison.Ordinal));
        page.WaitForAssertion(() => Assert.DoesNotContain("Live updates interrupted", page.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task HiddenBeforeTheSourceAnswered_ThePageStartsSuspended()
    {
        _source.With(1);
        _source.CapabilitiesGate = new TaskCompletionSource();
        var page = RenderPage();
        await Eventually.UntilAsync(() => _script.Invocations["attach"].Count == 1);
        await TellAsync(page, visible: false, atTop: true);

        await page.InvokeAsync(_source.CapabilitiesGate.SetResult);
        page.WaitForAssertion(() => Assert.Single(Rows(page)));
        await Eventually.UntilAsync(() => _source.Changed is not null);
        _source.Changed!();
        Assert.Equal(0, _source.VersionReads);

        await TellAsync(page, visible: true, atTop: true);
        await Eventually.UntilAsync(() => _source.VersionReads > 0);
    }

    [Fact]
    public async Task ASourceWithoutAVersion_IsReadAtEveryTurn()
    {
        _source.Version = null;
        _source.With(1);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));

        for (var turn = 1; turn <= 2; turn++)
        {
            var read = _source.Queries.Count;
            _source.Changed!();
            await Eventually.UntilAsync(() => _source.Queries.Count > read);
        }
    }

    [Fact]
    public async Task AnInterruption_IsLoggedOnce_WhateverItsLength()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(1);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));

        _source.Failures[nameof(ILyraJournalSource.GetVersionAsync)] = new HttpRequestException("gone");
        for (var turn = 1; turn <= 3; turn++)
        {
            var asked = _source.VersionReads;
            _source.Changed!();
            await Eventually.UntilAsync(() => _source.VersionReads > asked);
        }

        page.WaitForAssertion(() => Assert.Contains("Live updates interrupted", page.Markup, StringComparison.Ordinal));
        Assert.Equal(1, _warnings);
    }

    [Fact]
    public void AFirstReadingThatFails_IsSaid_AndTheNextTurnHealsIt()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(1);
        _source.Failures[nameof(ILyraJournalSource.ReadAsync)] = new LyraJournalException(LyraJournalError.Refused);

        var page = RenderPage();

        page.WaitForAssertion(() => Assert.Contains("The log service refused this request.", page.Markup, StringComparison.Ordinal));
        _source.Changed!();
        page.WaitForAssertion(() => Assert.Contains("Live updates interrupted", page.Markup, StringComparison.Ordinal));
        _source.Failures.Clear();
        _source.Changed!();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));
    }

    [Fact]
    public async Task ASourceThatDoesNotAnswer_IsSaid_AndRetried()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(1);
        _source.Failures[nameof(ILyraJournalSource.GetCapabilitiesAsync)] = new LyraJournalException(LyraJournalError.Forbidden);

        var page = RenderPage();

        Assert.Contains("You do not have the right to do this.", page.Markup, StringComparison.Ordinal);
        Assert.Empty(page.FindAll("table"));
        _source.Failures.Clear();
        await ClickAsync(page, "Retry");
        page.WaitForAssertion(() => Assert.Single(Rows(page)));
    }

    [Fact]
    public void WhatIsMissing_IsSaid()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(1);
        _source.Shape = answer => answer with
        {
            Truncated = true,
            RulesFailed = true,
            JournalCount = null,
            Issues = [new("app-1.json", false, 4), new("app-2.json", true, 0)]
        };

        var page = RenderPage();

        page.WaitForAssertion(() => Assert.Contains("Only part of the log was read", page.Markup, StringComparison.Ordinal));
        Assert.Contains("no line is filtered out", page.Markup, StringComparison.Ordinal);
        Assert.Contains("app-1.json: unreadable lines: 4.", page.Markup, StringComparison.Ordinal);
        Assert.Contains("app-2.json: could not be read.", page.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Journal (", page.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyJournal_IsSaid()
    {
        using var culture = CultureScope.Use("en-IE");

        var page = RenderPage();

        page.WaitForAssertion(() => Assert.Contains("No log lines.", page.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ANewFile_JoinsTheList()
    {
        _source.With(1);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));

        _source.Files.Add(new LyraJournalFile("app-3.json", 1, JournalTestSource.Now));
        await page.InvokeAsync(() => Arrive("rolled"));

        page.WaitForAssertion(() => Assert.Equal(3, page.FindComponent<LyraDropDown<string>>().Instance.Options.Count));
    }

    [Fact]
    public async Task ARow_OpensInFull_FromItsButtonAndFromAClick()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Lines.Add(JournalTestSource.Line(1, LyraLogLevel.Critical, new string('x', 400)) with { CorrelationId = null });
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains(new string('x', 300) + "…", Rows(page)[0], StringComparison.Ordinal));

        // A click that opens a dialog completes once it is closed.
        var viewed = ClickAsync(page, "View the line");
        page.WaitForAssertion(() => Assert.Equal(400, page.FindComponent<LyraJournalEntryView>().Instance.Entry.Message.Length));
        await ClickAsync(page, "Close");
        await viewed;
        page.WaitForAssertion(() => Assert.Empty(page.FindComponents<LyraJournalEntryView>()));

        var clicked = page.Find("tbody tr[data-lyra-row-index]").ClickAsync(new());
        page.WaitForAssertion(() => Assert.Single(page.FindComponents<LyraJournalEntryView>()));
        await ClickAsync(page, "Close");
        await clicked;
    }

    [Fact]
    public async Task ExcludingALine_ProposesItsRule_AndReadsTheLinesAgainOnceItApplies()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Lines.Add(JournalTestSource.Line(1, message: "Order failed: 12"));
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));

        await OpenRowMenuAsync(page);
        var excluding = ClickAsync(page, "Exclude lines like this one");
        page.WaitForAssertion(() => Assert.Equal("Order failed", page.FindComponent<LyraJournalRules>().Instance.InitialPattern));
        var asked = _source.Queries.Count;
        await ClickAsync(page, "Add the rule");
        await Eventually.UntilAsync(() => _source.Queries.Count > asked);
        await ClickAsync(page, "Close");
        await excluding;
    }

    /// <summary>Chooses an entry of the menu of the page; the task it gives completes once the dialog that opens is closed.</summary>
    private static async Task<Task> OpenMenuAsync(IRenderedComponent<LyraComponentsHost> page, string entry)
    {
        await page.Find(".lyra-page-header__menu button").ClickAsync(new());
        page.WaitForAssertion(() => Assert.Contains(page.FindAll("[role=menuitem]"), item => item.TextContent.Trim() == entry));
        return page.FindAll("[role=menuitem]").First(item => item.TextContent.Trim() == entry).ClickAsync(new());
    }

    [Fact]
    public async Task TheRules_OpenFromTheMenu_WithAnEmptyForm()
    {
        using var culture = CultureScope.Use("en-IE");
        var page = RenderPage();

        var rules = await OpenMenuAsync(page, "Exclusion rules");

        page.WaitForAssertion(() => Assert.Null(page.FindComponent<LyraJournalRules>().Instance.InitialPattern));
        Assert.Same(_source.Capabilities, page.FindComponent<LyraJournalRules>().Instance.Capabilities);
        await ClickAsync(page, "Close");
        await rules;
    }

    [Fact]
    public async Task TheRules_ClosedAfterThePageWasLeft_ReadNothing()
    {
        using var culture = CultureScope.Use("en-IE");
        var page = RenderPage();
        var rules = await OpenMenuAsync(page, "Exclusion rules");
        await page.InvokeAsync(() => page.FindComponent<LyraSystemJournalPage>().Instance.DisposeAsync().AsTask());
        var read = _source.Queries.Count;

        await ClickAsync(page, "Close");
        await rules;

        Assert.Equal(read, _source.Queries.Count);
    }

    [Fact]
    public async Task APurge_SaysTheDaysAndWhatGoes_BeforeItDeletes()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(1);
        var page = RenderPage();
        await page.InvokeAsync(() => page.FindComponent<LyraDropDown<string>>().Instance.ValueChanged.InvokeAsync("app-1.json"));

        var purge = await OpenMenuAsync(page, "Purge old files");
        page.WaitForAssertion(() => Assert.Contains("Files older than 14 days that will be deleted for good: 2 (4", page.Markup, StringComparison.Ordinal));
        Assert.Empty(_source.Writes);
        await ClickAsync(page, "Delete");
        await purge;

        page.WaitForAssertion(() => Assert.Contains("Log files deleted: 2.", page.Markup, StringComparison.Ordinal));
        Assert.Equal(["PurgeAsync 14"], _source.Writes);
        // The file being read is gone: every file again.
        await Eventually.UntilAsync(() => _source.Queries[^1].File is null);
    }

    [Fact]
    public async Task APurge_CanBeLeft_AndSaysWhatItCouldNotDelete()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.Capabilities = JournalTestSource.Everything with { RetentionDays = null };
        _source.Purged = new LyraJournalPurgeResult(1, 1);
        var page = RenderPage();

        var purge = await OpenMenuAsync(page, "Purge old files");
        page.WaitForAssertion(() => Assert.Contains("older than 30 days", page.Markup, StringComparison.Ordinal));
        await ClickAsync(page, "Cancel");
        await purge;
        Assert.Empty(_source.Writes);

        purge = await OpenMenuAsync(page, "Purge old files");
        page.WaitForAssertion(() => Assert.Contains("older than 30 days", page.Markup, StringComparison.Ordinal));
        await ClickAsync(page, "Delete");
        await purge;
        page.WaitForAssertion(() => Assert.Contains("Files that could not be deleted: 1.", page.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ADownload_NeedsAFile_AndARefusalIsSaid()
    {
        using var culture = CultureScope.Use("en-IE");
        var page = RenderPage();
        Assert.DoesNotContain(page.FindAll("button"), button => button.TextContent.Trim() == "Download");

        await page.InvokeAsync(() => page.FindComponent<LyraDropDown<string>>().Instance.ValueChanged.InvokeAsync("app-2.json"));
        await ClickAsync(page, "Download");
        Assert.Equal(["open app-2.json"], _source.Writes);

        _source.Failures[nameof(ILyraJournalSource.OpenFileAsync)] = new LyraJournalException(LyraJournalError.NotFound);
        await ClickAsync(page, "Download");
        page.WaitForAssertion(() => Assert.Contains("This item no longer exists.", page.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ASourceWithoutASignal_IsAskedAtItsInterval()
    {
        _source.Signals = false;
        _source.Version = null;
        _source.Capabilities = JournalTestSource.Everything with { FollowInterval = TimeSpan.FromMilliseconds(20) };
        _source.With(1);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));

        await page.InvokeAsync(() => _source.Lines.Add(JournalTestSource.Line(2, message: "polled")));

        page.WaitForAssertion(() => Assert.Contains("polled", Rows(page)[0], StringComparison.Ordinal), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task ASignalThatFails_LeavesTheIntervalAtWork()
    {
        _source.Failures[nameof(ILyraJournalSource.WatchAsync)] = new InvalidOperationException("no hub");
        _source.Capabilities = JournalTestSource.Everything with { FollowInterval = TimeSpan.FromMilliseconds(20) };
        _source.With(1);

        RenderPage();

        await Eventually.UntilAsync(() => _source.VersionReads > 1);
    }

    [Fact]
    public async Task LeavingThePage_StopsEverything()
    {
        _source.With(1);
        var page = Render<LyraSystemJournalPage>(parameters => parameters.Add(component => component.Source, _source));
        await Eventually.UntilAsync(() => _source.Queries.Count > 0);

        await page.Instance.DisposeAsync();
        var asked = _source.VersionReads;
        _source.Changed!();

        Assert.True(_source.Unwatched);
        Assert.Equal(asked, _source.VersionReads);
        _script.VerifyInvoke("detach");
    }

    [Fact]
    public async Task AnotherSource_StartsThePageOver()
    {
        _source.With(1);
        var page = Render<LyraSystemJournalPage>(parameters => parameters.Add(component => component.Source, _source));
        await Eventually.UntilAsync(() => _source.Queries.Count > 0);
        var other = new JournalTestSource().With(2);

        page.Render(parameters => parameters.Add(component => component.Source, other));

        page.WaitForAssertion(() => Assert.Equal(2, page.FindAll("tbody tr[data-lyra-row-index]").Count));
        Assert.True(_source.Unwatched);
        await Eventually.UntilAsync(() => other.Changed is not null);
    }

    [Fact]
    public async Task AnotherSource_WhoseFirstReadingFails_IsCountedFromNothing_WhileTheReaderIsFurtherDown()
    {
        _source.With(1);
        var page = Render<LyraSystemJournalPage>(parameters => parameters.Add(component => component.Source, _source));
        await Eventually.UntilAsync(() => _source.Queries.Count > 0);
        var browser = (DotNetObjectReference<JournalBrowser>)_script.Invocations["attach"][0].Arguments[1]!;
        await page.InvokeAsync(() => browser.Value.OnBrowserChangedAsync(true, false));
        var other = new JournalTestSource().With(2);
        other.Failures[nameof(ILyraJournalSource.ReadAsync)] = new HttpRequestException("gone");
        page.Render(parameters => parameters.Add(component => component.Source, other));
        await Eventually.UntilAsync(() => other.Changed is not null);
        // Another source is shown from its top: the reader goes down again.
        await page.InvokeAsync(() => browser.Value.OnBrowserChangedAsync(true, false));

        other.Failures.Clear();
        other.Changed!();

        page.WaitForAssertion(() => Assert.Contains("2", page.Find(".lyra-journal__waiting").TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ALateAnswerOfTheSourceJustLeft_ChangesNothing()
    {
        _source.CapabilitiesGate = new TaskCompletionSource();
        var page = Render<LyraSystemJournalPage>(parameters => parameters.Add(component => component.Source, _source));
        var other = new JournalTestSource { Files = [new("other.json", 1, JournalTestSource.Now)] }.With(1);
        page.Render(parameters => parameters.Add(component => component.Source, other));
        page.WaitForAssertion(() => Assert.Single(page.FindAll("tbody tr[data-lyra-row-index]")));

        await page.InvokeAsync(_source.CapabilitiesGate.SetResult);

        Assert.Equal(["other.json"], page.FindComponent<LyraDropDown<string>>().Instance.Options.Select(option => option.Value));
        Assert.Empty(_source.Queries);
    }

    [Fact]
    public async Task ASignalSetUpAfterThePageWasLeft_IsReleased()
    {
        _source.WatchGate = new TaskCompletionSource();
        var page = Render<LyraSystemJournalPage>(parameters => parameters.Add(component => component.Source, _source));
        await Eventually.UntilAsync(() => _source.Changed is not null);

        await page.Instance.DisposeAsync();
        Assert.False(_source.Unwatched);
        await page.InvokeAsync(_source.WatchGate.SetResult);

        await Eventually.UntilAsync(() => _source.Unwatched);
    }

    [Fact]
    public async Task ALongScroll_KeepsOnlyTheNearestBlocksAside()
    {
        _source.With(2_000);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.NotEmpty(Rows(page)));

        for (var block = 1; block < 30; block++)
        {
            var offset = block * 50 * 40d;
            await page.InvokeAsync(() => Grid(page).Instance.OnViewportChangedAsync(offset, 400d));
        }

        // Every block was read as of the first reading, so none shifts under another.
        Assert.All(_source.Queries.Skip(1), query => Assert.Equal(_source.Lines[^1].Timestamp, query.To));
        _source.Failures[nameof(ILyraJournalSource.ReadAsync)] = new HttpRequestException("gone");
        Arrive("late");
        page.WaitForAssertion(() => Assert.Contains("lyra-badge--warning", page.Markup, StringComparison.Ordinal));
        Assert.NotEmpty(Rows(page));
    }

    [Fact]
    public async Task ANewSource_HasTheBrowserSayWhereItsLinesStand()
    {
        _source.With(1);
        var page = Render<LyraSystemJournalPage>(parameters => parameters.Add(component => component.Source, _source));
        await Eventually.UntilAsync(() => _source.Changed is not null);
        var asked = _script.Invocations["look"].Count;
        var other = new JournalTestSource().With(2);

        page.Render(parameters => parameters.Add(component => component.Source, other));

        await Eventually.UntilAsync(() => _script.Invocations["look"].Count == asked + 1);
    }

    [Fact]
    public async Task ThePage_CanStartWithoutPeriod_AndWithATextToSearchFor()
    {
        _source.Capabilities = JournalTestSource.Everything with { MaxTextLength = 5 };

        var page = RenderPage(parameters => parameters.Add(component => component.Period, null).Add(component => component.InitialText, "corr-42"));

        await Eventually.UntilAsync(() => _source.Queries.Count > 0);
        // Never longer than what the source accepts, which the field only imposes on what is typed.
        Assert.Equal((null, "corr-"), (_source.Queries[0].From, _source.Queries[0].Text));
        Assert.Equal("corr-42", page.FindComponent<LyraTextBox>().Instance.Value);
    }

    [Fact]
    public async Task AnotherInitialText_ReplacesTheOneTyped_AndTheSameOneLeavesIt()
    {
        var page = Render<LyraSystemJournalPage>(parameters => parameters.Add(component => component.Source, _source).Add(component => component.InitialText, "first"));
        await Eventually.UntilAsync(() => _source.Queries.Count > 0);
        await page.InvokeAsync(() => page.FindComponent<LyraTextBox>().Instance.ValueChanged.InvokeAsync("typed"));

        page.Render(parameters => parameters.Add(component => component.InitialText, "first"));
        Assert.Equal("typed", _source.Queries[^1].Text);

        page.Render(parameters => parameters.Add(component => component.InitialText, "second"));
        await Eventually.UntilAsync(() => _source.Queries[^1].Text == "second");
    }

    [Fact]
    public async Task AnExport_AsksForEveryLineTheFiltersKeep_AndARefusalIsSaid()
    {
        using var culture = CultureScope.Use("en-IE");
        _source.With(120);
        var page = RenderPage();
        await page.InvokeAsync(() => page.FindComponent<LyraDropDown<LyraLogLevel?>>().Instance.ValueChanged.InvokeAsync(LyraLogLevel.Information));

        await (await OpenMenuAsync(page, "Export the lines"));

        var asked = Assert.Single(_source.Exports);
        // Of the whole journal as it is now: the instant that holds the lines on screen still is not a filter.
        Assert.Equal((LyraLogLevel.Information, JournalTestSource.Now.AddHours(-72), null), (asked.Level, asked.From, asked.To));
        Assert.False(_source.Exported.CanRead);
        _source.Failures[nameof(ILyraJournalSource.ExportAsync)] = new LyraJournalException(LyraJournalError.Forbidden);
        await (await OpenMenuAsync(page, "Export the lines"));
        page.WaitForAssertion(() => Assert.Contains("You do not have the right to do this.", page.Markup, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Copy the message", "Order failed: 12", true, "Copied to the clipboard")]
    [InlineData("Copy the correlation ID", "corr-1", false, "Copy failed")]
    public async Task ALine_IsCopiedFromItsMenu_AndTheOutcomeIsSaid(string entry, string text, bool accepted, string told)
    {
        using var culture = CultureScope.Use("en-IE");
        var clipboard = JSInterop.SetupModule(LyraModules.Interop).Setup<bool>("copyText", text).SetResult(accepted);
        _source.Lines.Add(JournalTestSource.Line(1, message: "Order failed: 12"));
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Single(Rows(page)));

        await OpenRowMenuAsync(page);
        await ClickAsync(page, entry);

        page.WaitForAssertion(() => Assert.Contains(told, page.Markup, StringComparison.Ordinal));
        Assert.Single(clipboard.Invocations);
    }

    [Fact]
    public async Task TheHost_AddsItsOwnContent_ToTheHeaderAndToTheRules()
    {
        using var culture = CultureScope.Use("en-IE");
        var page = RenderPage(parameters => parameters
            .Add(component => component.ActionsContent, "<select id=\"zz-header\"></select>")
            .Add(component => component.RulesContent, "<select id=\"zz-rules\"></select>"));
        Assert.NotNull(page.Find(".lyra-page-header #zz-header"));
        Assert.Empty(page.FindAll("#zz-rules"));

        var rules = await OpenMenuAsync(page, "Exclusion rules");

        page.WaitForAssertion(() => Assert.NotNull(page.Find("[role=dialog] #zz-rules")));
        await ClickAsync(page, "Close");
        await rules;
    }

    private sealed class CallbackLoggerFactory(Action warned) : ILoggerFactory
    {
        public ILogger CreateLogger(string categoryName) => new CallbackLogger((level, _, _) =>
        {
            if (level == LogLevel.Warning && categoryName.EndsWith(nameof(LyraSystemJournalPage), StringComparison.Ordinal))
            {
                warned();
            }
        });

        public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

        public void Dispose()
        {
        }
    }
}
