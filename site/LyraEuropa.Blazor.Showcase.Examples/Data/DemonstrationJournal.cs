using System.Globalization;
using System.Text;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>
/// A DEMONSTRATION source: it invents the lines of a shop in memory and reads no log. It really filters, sorts, applies
/// its rules and deletes its files, so that the page can be tried; an application reads its own logs instead.
/// </summary>
/// <param name="clock">The clock the lines are dated by.</param>
/// <param name="complete">Whether the rules, the download, the export and the purge are offered.</param>
public sealed class DemonstrationJournal(TimeProvider clock, bool complete) : ILyraJournalSource
{
    private const int LinesAtStart = 600;
    private static readonly TimeSpan Rhythm = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan Slowness = TimeSpan.FromSeconds(2);

    private static readonly (LyraLogLevel Level, string Category, string Template, string? Exception)[] Kinds =
    [
        (LyraLogLevel.Information, "Shop.Orders", "Order {Number} received", null),
        (LyraLogLevel.Debug, "Shop.Stock", "Stock read for order {Number}", null),
        (LyraLogLevel.Information, "Shop.Payments", "Payment accepted: order {Number}", null),
        (LyraLogLevel.Trace, "Shop.Host", "Heartbeat {Number}", null),
        (LyraLogLevel.Warning, "Shop.Payments", "Slow answer of the bank: order {Number}", null),
        (LyraLogLevel.Information, "Shop.Mail", "Confirmation sent: order {Number}", null),
        (LyraLogLevel.Error, "Shop.Orders", "Order failed: {Number}", "System.InvalidOperationException: The article is out of stock.\n   at Shop.Orders.Checkout.Reserve(Order order)\n   at Shop.Orders.Checkout.PlaceAsync(Order order)"),
        (LyraLogLevel.Critical, "Shop.Host", "The disk is almost full: {Number} MB left", null)
    ];

    private readonly List<LyraJournalEntry> _lines = [.. Enumerable.Range(0, LinesAtStart).Select(number => Line(number, clock.GetUtcNow().AddMinutes(-10 * (LinesAtStart - number))))];
    private readonly List<LyraJournalRule> _rules = [];
    private int _written = LinesAtStart;
    private int _version;

    /// <summary>Whether the rules, the download, the export and the purge are offered.</summary>
    public bool Complete => complete;

    /// <summary>Whether a new line is written every three seconds while a page watches.</summary>
    public bool Arrivals { get; set; }

    /// <summary>Whether every answer takes two seconds, as a server far away or busy.</summary>
    public bool Slow { get; set; }

    /// <summary>Whether every call fails, as a server that does not answer.</summary>
    public bool Failing { get; set; }

    /// <inheritdoc />
    public Task<LyraJournalCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken) => Answer(() => new LyraJournalCapabilities
    {
        Rules = Complete,
        RuleEditing = Complete,
        Download = Complete,
        Export = Complete,
        Purge = Complete,
        RetentionDays = 2,
        SortFields = [LyraJournalField.Timestamp, LyraJournalField.Level, LyraJournalField.Category],
        FilterFields = [LyraJournalField.Level, LyraJournalField.Category, LyraJournalField.Message]
    });

    /// <inheritdoc />
    public Task<IReadOnlyList<LyraJournalFile>> GetFilesAsync(CancellationToken cancellationToken) => Answer<IReadOnlyList<LyraJournalFile>>(() =>
        [.. _lines.GroupBy(line => line.File).Select(file => new LyraJournalFile(file.Key, Size(file), file.Max(line => line.Timestamp))).OrderByDescending(file => file.Name, StringComparer.Ordinal)]);

    /// <inheritdoc />
    public Task<string?> GetVersionAsync(CancellationToken cancellationToken) => Answer<string?>(() => _version.ToString(CultureInfo.InvariantCulture));

    /// <inheritdoc />
    public Task<LyraJournalAnswer> ReadAsync(LyraJournalQuery query, CancellationToken cancellationToken) => Answer(() =>
    {
        var found = Find(query);
        var shown = DemonstrationJournalFilter.Sort(query, found[query.Excluded]).ToArray();
        return new LyraJournalAnswer
        {
            Entries = [.. shown.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)],
            TotalCount = shown.Length,
            JournalCount = found[false].Count(),
            ExcludedCount = found[true].Count(),
            FileCount = _lines.Select(line => line.File).Distinct().Count(),
            Version = _version.ToString(CultureInfo.InvariantCulture),
            ReadAt = clock.GetUtcNow()
        };
    });

    /// <inheritdoc />
    public Task<IAsyncDisposable?> WatchAsync(Action changed, CancellationToken cancellationToken) => Task.FromResult<IAsyncDisposable?>(clock.CreateTimer(
        _ =>
        {
            if (Arrivals)
            {
                _lines.Add(Line(_written++, clock.GetUtcNow()));
                _version++;
            }

            changed();
        },
        null,
        Rhythm,
        Rhythm));

    /// <inheritdoc />
    public Task<LyraJournalRuleList> GetRulesAsync(LyraJournalRuleDraft? preview, CancellationToken cancellationToken) => Answer(() => new LyraJournalRuleList(
        [.. _rules.Select(rule => rule with { MatchCount = _lines.Count(line => Matches(rule.Rule, line)) })],
        PreviewCount: preview is null ? null : _lines.Count(line => Matches(preview, line))));

    /// <inheritdoc />
    public Task AddRuleAsync(LyraJournalRuleDraft rule, CancellationToken cancellationToken) => Change(() => _rules.Add(new LyraJournalRule(Guid.NewGuid().ToString(), rule)));

    /// <inheritdoc />
    public Task UpdateRuleAsync(string id, LyraJournalRuleDraft rule, CancellationToken cancellationToken) => Change(() => _rules[IndexOf(id)] = new LyraJournalRule(id, rule));

    /// <inheritdoc />
    public Task SetRuleEnabledAsync(string id, bool enabled, CancellationToken cancellationToken) => Change(() =>
    {
        var index = IndexOf(id);
        _rules[index] = _rules[index] with { Rule = _rules[index].Rule with { Enabled = enabled } };
    });

    /// <inheritdoc />
    public Task DeleteRuleAsync(string id, CancellationToken cancellationToken) => Change(() => _rules.RemoveAt(IndexOf(id)));

    /// <inheritdoc />
    public Task<LyraJournalPurgePlan> PreviewPurgeAsync(int days, CancellationToken cancellationToken) => Answer(() =>
    {
        var old = OldFiles(days);
        return new LyraJournalPurgePlan(old.Length, old.Sum(Size));
    });

    /// <inheritdoc />
    public async Task<LyraJournalPurgeResult> PurgeAsync(int days, CancellationToken cancellationToken)
    {
        var old = OldFiles(days).Select(file => file.Key).ToHashSet();
        await Change(() => _lines.RemoveAll(line => old.Contains(line.File)));
        return new LyraJournalPurgeResult(old.Count, 0);
    }

    /// <inheritdoc />
    public Task<Stream> OpenFileAsync(string file, CancellationToken cancellationToken) => Answer<Stream>(() => new MemoryStream(Encoding.UTF8.GetBytes(
        string.Join('\n', _lines.Where(line => line.File == file).Select(line => $"{line.Timestamp:O} {line.Level} {line.Category} {line.Message}")))));

    /// <inheritdoc />
    public Task<LyraJournalExport> ExportAsync(LyraJournalQuery query, CancellationToken cancellationToken) => Answer(() =>
    {
        // Every line the filters keep, in the order on screen: the block of the query is not looked at.
        var lines = DemonstrationJournalFilter.Sort(query, Find(query)[query.Excluded])
            .Select(line => string.Join(';', new[] { line.Timestamp.ToString("O", CultureInfo.InvariantCulture), line.Level.ToString(), line.Category, line.Message }.Select(Quoted)));
        return new LyraJournalExport("demo-journal.csv", "text/csv", new MemoryStream(Encoding.UTF8.GetBytes(string.Join("\r\n", lines.Prepend("Timestamp;Level;Category;Message")))));
    });

    private static string Quoted(string? value) => $"\"{value?.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";

    private static LyraJournalEntry Line(int number, DateTimeOffset time)
    {
        var kind = Kinds[number % Kinds.Length];
        var shown = number.ToString(CultureInfo.InvariantCulture);
        return new LyraJournalEntry
        {
            File = $"demo-{time.UtcDateTime:yyyyMMdd}.log",
            Sequence = number,
            Timestamp = time,
            Level = kind.Level,
            Message = kind.Template.Replace("{Number}", shown, StringComparison.Ordinal),
            Template = kind.Template,
            Category = kind.Category,
            Exception = kind.Exception,
            CorrelationId = kind.Category == "Shop.Host" ? null : $"demo-{number / Kinds.Length:x4}",
            Properties = [new LyraJournalProperty("Number", shown)]
        };
    }

    private static long Size(IEnumerable<LyraJournalEntry> lines) => lines.Sum(line => (long)line.Message.Length + 60);

    private static bool Matches(LyraJournalRuleDraft rule, LyraJournalEntry line) =>
        line.Message.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase)
        && (rule.Category is null
            || (rule.CategoryMatch == LyraJournalRuleMatch.Exact
                ? string.Equals(line.Category, rule.Category, StringComparison.OrdinalIgnoreCase)
                : line.Category!.Contains(rule.Category, StringComparison.OrdinalIgnoreCase)));

    private ILookup<bool, LyraJournalEntry> Find(LyraJournalQuery query) => _lines
        .Where(line => DemonstrationJournalFilter.Keeps(query, line))
        .Select(line => line with { ExcludedBy = RuleOf(line) })
        .ToLookup(line => line.ExcludedBy is not null);

    private string? RuleOf(LyraJournalEntry line) => _rules.Find(rule => rule.Rule.Enabled && Matches(rule.Rule, line))?.Rule.Pattern;

    private IGrouping<string, LyraJournalEntry>[] OldFiles(int days)
    {
        var limit = clock.GetUtcNow().AddDays(-days);
        return [.. _lines.GroupBy(line => line.File).Where(file => file.Max(line => line.Timestamp) < limit)];
    }

    private int IndexOf(string id) => _rules.FindIndex(rule => rule.Id == id) is var index and >= 0
        ? index
        : throw new LyraJournalException(LyraJournalError.NotFound);

    private Task Change(Action change) => Answer(() =>
    {
        change();
        _version++;
        return true;
    });

    private async Task<T> Answer<T>(Func<T> answer)
    {
        if (Slow)
        {
            await Task.Delay(Slowness, clock);
        }

        return Failing ? throw new LyraJournalException(LyraJournalError.Unavailable, "The demonstration source was asked to fail.") : answer();
    }
}
