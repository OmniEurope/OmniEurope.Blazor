using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>The parts of the journal page on their own: the line in full, its text, the queries, the rhythm, the purge and the defaults of a source.</summary>
public sealed class JournalPartsTests : LyraBunitContext
{
    private static readonly TimeZoneInfo Brussels = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");

    [Fact]
    public void ALineInFull_ShowsWhatItHas()
    {
        using var culture = CultureScope.Use("en-IE");
        var entry = JournalTestSource.Line(7, LyraLogLevel.Error, "Order 12 failed") with
        {
            Template = "Order {Id} failed",
            Exception = "System.InvalidOperationException: no stock",
            Request = "POST /orders",
            Line = 42,
            Properties = [new LyraJournalProperty("Id", "12")],
            ExcludedBy = "Order"
        };

        var view = Render<LyraJournalEntryView>(parameters => parameters
            .Add(component => component.Entry, entry)
            .Add(component => component.TimeZone, Brussels));

        foreach (var expected in new[] { "System.InvalidOperationException: no stock", "POST /orders", "app-1.json:42", "Order {Id} failed", "Filtered out by the rule", "corr-7", "Shop.Orders" })
        {
            Assert.Contains(expected, view.Markup, StringComparison.Ordinal);
        }

        Assert.Equal(["Id"], view.FindAll("dt").Select(term => term.TextContent.Trim()).Where(term => term == "Id"));
        var copies = view.FindComponents<LyraCopyButton>().Select(copy => copy.Instance.Text).ToArray();
        Assert.Contains("Order 12 failed\n\nSystem.InvalidOperationException: no stock", copies);
        Assert.Contains(copies, text => text!.StartsWith("**Error** ", StringComparison.Ordinal));
    }

    [Fact]
    public void ALineInFull_LeavesOutWhatItHasNot()
    {
        using var culture = CultureScope.Use("en-IE");
        var entry = new LyraJournalEntry { File = "a.json", Sequence = 1, Timestamp = JournalTestSource.Now, Level = LyraLogLevel.Trace, Message = "plain", Template = "plain" };

        var view = Render<LyraJournalEntryView>(parameters => parameters.Add(component => component.Entry, entry));

        Assert.Equal(3, view.FindAll("dt").Count);
        Assert.Contains("a.json", view.Markup, StringComparison.Ordinal);
        Assert.Single(view.FindComponents<LyraCodeBlock>());
    }

    [Theory]
    [InlineData(LyraLogLevel.Trace, LyraTone.Neutral, LyraIconName.Circle)]
    [InlineData(LyraLogLevel.Debug, LyraTone.Neutral, LyraIconName.Circle)]
    [InlineData(LyraLogLevel.Information, LyraTone.Accent, LyraIconName.Info)]
    [InlineData(LyraLogLevel.Warning, LyraTone.Warning, LyraIconName.Warning)]
    [InlineData(LyraLogLevel.Error, LyraTone.Danger, LyraIconName.Error)]
    [InlineData(LyraLogLevel.Critical, LyraTone.Danger, LyraIconName.Error)]
    public void ALevel_HasItsToneAndItsIcon(LyraLogLevel level, LyraTone tone, LyraIconName icon)
    {
        Assert.Equal(tone, JournalWords.Tone(level));
        Assert.Equal(icon, JournalWords.Icon(level));
    }

    [Fact]
    public void Markdown_NeverLetsTheTextCloseItsBlock()
    {
        var entry = JournalTestSource.Line(1, message: "a ``` b") with { Category = null };

        Assert.Equal("**Error** now\n\n````text\na ``` b\n````\n", JournalLineText.Markdown(entry, "Error", "now"));
        Assert.Contains(" `Shop`\n\n", JournalLineText.Markdown(entry with { Category = "Shop", Exception = "boom" }, "Error", "now"), StringComparison.Ordinal);
        Assert.EndsWith("```text\nboom\n```\n", JournalLineText.Markdown(entry with { Exception = "boom" }, "Error", "now"), StringComparison.Ordinal);
        Assert.Equal("a ``` b", JournalLineText.Plain(entry));
    }

    [Theory]
    [InlineData("Order failed: 12", 100, "Order failed")]
    [InlineData(": odd", 100, ": odd")]
    [InlineData("no colon here", 8, "no colon")]
    [InlineData("a source that takes no text", 0, "")]
    public void AProposedRule_KeepsWhatTheLinesShare(string message, int maximum, string expected) =>
        Assert.Equal(expected, JournalLineText.SuggestPattern(message, maximum));

    [Fact]
    public void AQuery_IsToldInUtc_WhateverTheReadersClock()
    {
        var request = new LyraDataGridLoadRequest(
            3,
            50,
            [new LyraDataGridSort(nameof(LyraJournalField.Level), false)],
            [
                new LyraDataGridFilter(nameof(LyraJournalField.Timestamp), LyraDataGridFilterOperator.GreaterThanOrEquals, "2026-07-01T10:00:00"),
                new LyraDataGridFilter(nameof(LyraJournalField.Message), LyraDataGridFilterOperator.IsNull, "")
            ],
            CancellationToken.None);

        var query = JournalQueries.With(new LyraJournalQuery(), request, Brussels);

        Assert.Equal((3, 50, LyraJournalField.Level, false), (query.Page, query.PageSize, query.SortBy, query.Descending));
        Assert.Equal("2026-07-01T08:00:00Z", query.Filters[0].Value);
        Assert.Null(query.Filters[0].SecondValue);
        Assert.Equal("", query.Filters[1].Value);
        // The reader took the sort off: the newest line first.
        var unsorted = JournalQueries.With(new LyraJournalQuery(), new LyraDataGridLoadRequest(1, 50, [], [], CancellationToken.None), Brussels);
        Assert.Equal((LyraJournalField.Timestamp, true), (unsorted.SortBy, unsorted.Descending));
        // Skipped by the change to summer time: moved past it rather than refused.
        Assert.Equal(new DateTimeOffset(2026, 3, 29, 1, 30, 0, TimeSpan.Zero), JournalQueries.Instant(new DateTime(2026, 3, 29, 2, 30, 0), Brussels));
    }

    [Fact]
    public async Task TheRhythm_StopsWhileSuspended_AndCatchesUpOnce()
    {
        var turns = 0;
        var clock = new ManualTimeProvider();
        var follower = new JournalFollower(_ => { Interlocked.Increment(ref turns); return Task.CompletedTask; }, TimeSpan.FromSeconds(5), clock);

        clock.Advance(TimeSpan.FromSeconds(5));
        await Eventually.UntilAsync(() => Volatile.Read(ref turns) == 1);

        follower.Suspend(false);
        follower.Suspend(true);
        follower.Signal();
        follower.Suspend(false);
        await Eventually.UntilAsync(() => Volatile.Read(ref turns) >= 2);
        follower.Dispose();
        var last = turns;
        follower.Signal();
        Assert.Equal(last, turns);
    }

    [Fact]
    public async Task ASignalReceivedWhileSuspended_GivesNoTurn()
    {
        var turns = 0;
        var first = new TaskCompletionSource();
        var follower = new JournalFollower(_ => { Interlocked.Increment(ref turns); return first.Task; }, TimeSpan.FromSeconds(5), new ManualTimeProvider());
        follower.UseSignal();
        follower.Signal();
        await Eventually.UntilAsync(() => Volatile.Read(ref turns) == 1);
        follower.Suspend(true);
        follower.Signal();

        // The end of the turn in progress runs what follows it at once: the waiting signal is weighed before this returns.
        first.SetResult();

        Assert.Equal(1, Volatile.Read(ref turns));
        follower.Dispose();
    }

    [Fact]
    public async Task ATurnThatNeverEnds_IsLeftBehind()
    {
        CancellationToken told = default;
        var follower = new JournalFollower(token => { told = token; return Task.Delay(Timeout.Infinite, CancellationToken.None); }, TimeSpan.FromSeconds(5), new ManualTimeProvider());
        follower.Signal();
        await Eventually.UntilAsync(() => told.CanBeCanceled);

        follower.Dispose();

        Assert.True(told.IsCancellationRequested);
    }

    [Fact]
    public void APeriod_GoesBackAsFarAsADateCan_AndNoFurther()
    {
        var now = JournalTestSource.Now;
        Assert.Equal(now.AddDays(-1).DateTime, JournalQueries.Start(TimeSpan.FromDays(1), now, TimeZoneInfo.Utc));
        Assert.Null(JournalQueries.Start(null, now, TimeZoneInfo.Utc));
        Assert.Null(JournalQueries.Start(TimeSpan.MaxValue, now, TimeZoneInfo.Utc));
        Assert.Equal(now.DateTime, JournalQueries.Start(TimeSpan.MinValue, now, TimeZoneInfo.Utc));

        var east = TimeZoneInfo.CreateCustomTimeZone("zz-east", TimeSpan.FromHours(14), "zz-east", "zz-east");
        var west = TimeZoneInfo.CreateCustomTimeZone("zz-west", TimeSpan.FromHours(-12), "zz-west", "zz-west");
        Assert.Equal(DateTimeOffset.MinValue, JournalQueries.Instant(DateTime.MinValue, east));
        Assert.Equal(DateTimeOffset.MaxValue, JournalQueries.Instant(DateTime.MaxValue, west));
        Assert.Equal(DateTime.MinValue, JournalQueries.Start(TimeSpan.FromTicks(now.UtcTicks - 1), now, west));
    }

    [Fact]
    public async Task ThePurge_OnlyConfirmsWhatIsOnScreen()
    {
        var source = new JournalTestSource();
        var slow = new TaskCompletionSource();
        source.PurgeGates.Enqueue(slow);
        var purge = new JournalPurge(source, 30, (key, _) => key, bytes => $"{bytes} B", CancellationToken.None);
        Assert.False(purge.Request.CanConfirm!());
        Assert.Contains("Loading", Render(purge.Request.Details!).Markup, StringComparison.Ordinal);

        var first = purge.PreviewAsync(30);
        await purge.PreviewAsync(200);
        slow.SetResult();
        await first;
        Assert.Equal(200, purge.Days);
        Assert.False(purge.Request.CanConfirm!());
        Assert.Contains("JournalPurgeNothing", Render(purge.Request.Details!).Markup, StringComparison.Ordinal);

        source.Failures[nameof(ILyraJournalSource.PreviewPurgeAsync)] = new LyraJournalException(LyraJournalError.Forbidden);
        await purge.PreviewAsync(10);
        Assert.False(purge.Request.CanConfirm!());
        Assert.Contains("JournalErrorForbidden", Render(purge.Request.Details!).Markup, StringComparison.Ordinal);

        source.Failures.Clear();
        await purge.PreviewAsync(10);
        Assert.True(purge.Request.CanConfirm!());
        var details = Render(purge.Request.Details!);
        Assert.Contains("JournalPurgePlan", details.Markup, StringComparison.Ordinal);
        await details.InvokeAsync(() => details.FindComponent<LyraNumeric<int>>().Instance.ValueChanged.InvokeAsync(12));
        Assert.Equal(12, purge.Days);
    }

    [Fact]
    public async Task TheBrowser_ThatIsGone_IsNotAnError()
    {
        var browser = new JournalBrowser(new GoneRuntime(), () => Task.CompletedTask);

        await browser.AttachAsync(default);
        await browser.DisposeAsync();
        await new JournalBrowser(new GoneRuntime(), () => Task.CompletedTask).DisposeAsync();

        Assert.True(browser.Visible);
        Assert.True(browser.AtTop);
    }

    [Fact]
    public async Task ASource_ThatOnlyReads_RefusesTheRest()
    {
        ILyraJournalSource source = new ReadOnlySource();
        var token = Xunit.TestContext.Current.CancellationToken;
        var rule = new LyraJournalRuleDraft("a");

        Assert.Null(await source.GetVersionAsync(token));
        Assert.Null(await source.WatchAsync(() => { }, token));
        Func<Task>[] optional =
        [
            () => source.GetRulesAsync(null, token), () => source.AddRuleAsync(rule, token), () => source.UpdateRuleAsync("1", rule, token),
            () => source.SetRuleEnabledAsync("1", true, token), () => source.DeleteRuleAsync("1", token), () => source.PreviewPurgeAsync(1, token),
            () => source.PurgeAsync(1, token), () => source.OpenFileAsync("a", token),
            () => source.ExportAsync(new LyraJournalQuery(), token)
        ];
        foreach (var call in optional)
        {
            Assert.Equal(LyraJournalError.Unsupported, (await Assert.ThrowsAsync<LyraJournalException>(call)).Error);
        }
    }

    private sealed class ReadOnlySource : ILyraJournalSource
    {
        public Task<LyraJournalCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken) => Task.FromResult(new LyraJournalCapabilities());

        public Task<IReadOnlyList<LyraJournalFile>> GetFilesAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<LyraJournalFile>>([]);

        public Task<LyraJournalAnswer> ReadAsync(LyraJournalQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(new LyraJournalAnswer { Entries = [], TotalCount = 0, ReadAt = JournalTestSource.Now });
    }

    private sealed class GoneRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => throw new JSDisconnectedException("gone");

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => throw new JSDisconnectedException("gone");
    }
}
