using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// What the journal page asks of a source, played on the adapter of the JSON API of LyraEuropa.Diagnostics. The same
/// calls and the same checks ran against the real API when its answers were recorded.
/// </summary>
internal static class DiagnosticsJournalScenario
{
    private const string LogFile = "shop-20260131.clef";
    private const string OldFile = "shop-20250101.clef";

    /// <summary>An administrator of a host that offers everything.</summary>
    public static async Task EverythingAsync(ILyraJournalSource source, CancellationToken token)
    {
        var can = await source.GetCapabilitiesAsync(token);
        Assert.True(can is { Rules: true, RuleEditing: true, Purge: true, Download: true, NewRuleMatch: LyraJournalRuleMatch.Contains, RetentionDays: 21 });
        Assert.Equal((200, 1000, 1000, TimeSpan.FromSeconds(5)), (can.MaxTextLength, can.MaxRulePatternLength, can.MaxRuleCategoryLength, can.FollowInterval));
        // The API has no route for it: the page must not offer what nothing would answer.
        Assert.False(can.Export);
        Assert.Contains(LyraJournalField.CorrelationId, can.FilterFields);
        Assert.Contains(LyraJournalField.Timestamp, can.SortFields);
        Assert.Equal([OldFile, LogFile], (await source.GetFilesAsync(token)).Select(file => file.Name).Order(StringComparer.Ordinal));

        await ReadAsync(source, token);
        await ChangeRulesAsync(source, token);

        var plan = await source.PreviewPurgeAsync(30, token);
        Assert.Equal(1, plan.FileCount);
        Assert.True(plan.Bytes > 0);
        Assert.Equal(new LyraJournalPurgeResult(1, 0), await source.PurgeAsync(30, token));
        Assert.Equal([LogFile], (await source.GetFilesAsync(token)).Select(file => file.Name));

        await using var content = await source.OpenFileAsync(LogFile, token);
        using var reader = new StreamReader(content);
        Assert.Contains("Order {Id} failed", await reader.ReadToEndAsync(token), StringComparison.Ordinal);

        await RefusesAsync(LyraJournalError.NotFound, () => source.OpenFileAsync("zz-none.clef", token));
        await RefusesAsync(LyraJournalError.NotFound, () => source.DeleteRuleAsync("99", token));
        await RefusesAsync(LyraJournalError.Refused, () => source.PreviewPurgeAsync(0, token));
    }

    /// <summary>An administrator of a host that keeps the rules in a store of its own, and offers neither the files nor the purge.</summary>
    public static async Task OwnRulesAsync(ILyraJournalSource source, CancellationToken token)
    {
        Assert.True(await source.GetCapabilitiesAsync(token) is
            { Rules: true, RuleEditing: false, NewRuleMatch: LyraJournalRuleMatch.Exact, Purge: false, Download: false, RetentionDays: null });
        await source.AddRuleAsync(new LyraJournalRuleDraft("disk", "Shop.Host", LyraJournalRuleMatch.Exact), token);
        await RefusesAsync(LyraJournalError.Unsupported, () => source.AddRuleAsync(new LyraJournalRuleDraft("disk", "Host"), token));
        Assert.Equal(LyraJournalRuleMatch.Exact, Assert.Single((await source.GetRulesAsync(null, token)).Rules).Rule.CategoryMatch);
        await RefusesAsync(LyraJournalError.NotFound, () => source.PurgeAsync(30, token));
        await RefusesAsync(LyraJournalError.NotFound, () => source.OpenFileAsync(LogFile, token));
    }

    /// <summary>A visitor who is not signed in.</summary>
    public static async Task AnonymousAsync(ILyraJournalSource source, CancellationToken token)
    {
        await RefusesAsync(LyraJournalError.Forbidden, () => source.GetCapabilitiesAsync(token));
        await RefusesAsync(LyraJournalError.Forbidden, () => source.DeleteRuleAsync("1", token));
    }

    private static async Task ReadAsync(ILyraJournalSource source, CancellationToken token)
    {
        var from = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var all = await source.ReadAsync(new LyraJournalQuery { From = from }, token);
        Assert.Equal((6, 6, 0, 2), (all.TotalCount, all.JournalCount, all.ExcludedCount, all.FileCount));
        Assert.Equal(new LyraJournalIssue(LogFile, false, 1), Assert.Single(all.Issues));
        Assert.False(all.Truncated || all.RulesFailed);
        Assert.Equal(all.Version, await source.GetVersionAsync(token));
        Assert.Equal(
            [LyraLogLevel.Critical, LyraLogLevel.Error, LyraLogLevel.Warning, LyraLogLevel.Information, LyraLogLevel.Trace, LyraLogLevel.Debug],
            all.Entries.Select(entry => entry.Level));

        var failed = all.Entries[1];
        Assert.Equal("Order 12+3 failed", failed.Message);
        Assert.Equal("Order {Id} failed", failed.Template);
        Assert.Equal(("Shop.Orders", "corr-1", LogFile), (failed.Category, failed.CorrelationId, failed.File));
        Assert.Contains("InvalidOperationException", failed.Exception, StringComparison.Ordinal);
        Assert.Contains(failed.Properties, property => property is { Name: "Id", Value: "12+3" });
        Assert.Equal(new DateTimeOffset(2026, 1, 31, 10, 4, 0, TimeSpan.Zero), failed.Timestamp);
        Assert.Null(failed.ExcludedBy);
        Assert.Equal(6, all.Entries.Select(entry => (entry.File, entry.Sequence)).Distinct().Count());

        var one = await source.ReadAsync(
            new LyraJournalQuery { From = from, To = from.AddYears(2), File = LogFile, Level = LyraLogLevel.Error, Text = "12+3", SortBy = LyraJournalField.CorrelationId, Page = 1, PageSize = 10 },
            token);
        Assert.Equal("Order 12+3 failed", Assert.Single(one.Entries).Message);
        Assert.Equal(2, one.FileCount);

        var filtered = await source.ReadAsync(
            new LyraJournalQuery
            {
                From = from,
                Filters =
                [
                    new LyraJournalFilter(LyraJournalField.Level, LyraDataGridFilterOperator.In, LyraDataGridFilterValues.Join(["Trace", "Critical", "Error"])),
                    new LyraJournalFilter(LyraJournalField.Message, LyraDataGridFilterOperator.StartsWith, "Order", LyraDataGridLogicalOperator.Or, LyraDataGridFilterOperator.Contains, "disk"),
                    new LyraJournalFilter(LyraJournalField.Timestamp, LyraDataGridFilterOperator.GreaterThanOrEquals, "2026-01-31T00:00:00Z", LyraDataGridLogicalOperator.And, LyraDataGridFilterOperator.LessThan, "2026-02-01T00:00:00Z"),
                    new LyraJournalFilter(LyraJournalField.Category, LyraDataGridFilterOperator.IsNotEmpty, null)
                ]
            },
            token);
        Assert.Equal(["The disk is full", "Order 12+3 failed"], filtered.Entries.Select(entry => entry.Message));
    }

    private static async Task ChangeRulesAsync(ILyraJournalSource source, CancellationToken token)
    {
        // Part of the category is enough: "Orders" covers "Shop.Orders".
        var rule = new LyraJournalRuleDraft("order", "Orders");
        Assert.Equal(new LyraJournalRuleList([], PreviewCount: 2), (await source.GetRulesAsync(rule, token)) with { Rules = [] });
        await source.AddRuleAsync(rule, token);
        var saved = Assert.Single((await source.GetRulesAsync(null, token)).Rules);
        Assert.Equal((rule, 2), (saved.Rule, saved.MatchCount));

        var from = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var excluded = await source.ReadAsync(new LyraJournalQuery { From = from, Excluded = true }, token);
        Assert.Equal((2, 4), (excluded.TotalCount, excluded.JournalCount));
        Assert.All(excluded.Entries, entry => Assert.Equal("order", entry.ExcludedBy));

        await source.SetRuleEnabledAsync(saved.Id, false, token);
        Assert.False(Assert.Single((await source.GetRulesAsync(null, token)).Rules).Rule.Enabled);
        await source.AddRuleAsync(new LyraJournalRuleDraft("other"), token);
        await source.UpdateRuleAsync(saved.Id, new LyraJournalRuleDraft("disk", "Shop.Host", LyraJournalRuleMatch.Exact), token);
        Assert.Contains(
            (await source.GetRulesAsync(new LyraJournalRuleDraft("disk"), token)).Rules,
            known => known.Id == saved.Id && known.Rule == new LyraJournalRuleDraft("disk", "Shop.Host", LyraJournalRuleMatch.Exact));
        await source.DeleteRuleAsync(saved.Id, token);
        Assert.Single((await source.GetRulesAsync(null, token)).Rules);
    }

    private static async Task RefusesAsync(LyraJournalError error, Func<Task> call) =>
        Assert.Equal(error, (await Assert.ThrowsAsync<LyraJournalException>(call)).Error);
}
