using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>A journal held in memory, whose lines, answers and failures the test decides, and which records what it was asked.</summary>
internal sealed class JournalTestSource : ILyraJournalSource
{
    public static readonly DateTimeOffset Now = new(2026, 1, 31, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Every column sorted and filtered, every action offered.</summary>
    public static readonly LyraJournalCapabilities Everything = new()
    {
        Rules = true,
        RuleEditing = true,
        Download = true,
        Export = true,
        Purge = true,
        RetentionDays = 14,
        SortFields = Enum.GetValues<LyraJournalField>(),
        FilterFields = Enum.GetValues<LyraJournalField>()
    };

    public LyraJournalCapabilities Capabilities { get; set; } = Everything;

    /// <summary>The lines, the newest last.</summary>
    public List<LyraJournalEntry> Lines { get; } = [];

    public List<LyraJournalFile> Files { get; set; } = [new("app-1.json", 2048, Now), new("app-2.json", 10, Now)];

    public List<LyraJournalRule> Rules { get; } = [];

    public List<LyraJournalQuery> Queries { get; } = [];

    /// <summary>What each export was asked for.</summary>
    public List<LyraJournalQuery> Exports { get; } = [];

    /// <summary>The file an export gives.</summary>
    public MemoryStream Exported { get; } = new("every line"u8.ToArray());

    /// <summary>Every write received, as text.</summary>
    public List<string> Writes { get; } = [];

    /// <summary>Thrown by the member of that name.</summary>
    public Dictionary<string, Exception> Failures { get; } = [];

    /// <summary>What the answers say besides their lines.</summary>
    public Func<LyraJournalAnswer, LyraJournalAnswer> Shape { get; set; } = answer => answer;

    public string? Version { get; set; } = "1";

    /// <summary>Whether the source tells its changes itself.</summary>
    public bool Signals { get; set; } = true;

    public Action? Changed { get; private set; }

    public bool Unwatched { get; private set; }

    public int VersionReads { get; private set; }

    public LyraJournalPurgePlan Plan { get; set; } = new(2, 4096);

    public LyraJournalPurgeResult Purged { get; set; } = new(2, 0);

    public LyraJournalRuleList? RuleList { get; set; }

    /// <summary>Holds the capabilities back.</summary>
    public TaskCompletionSource? CapabilitiesGate { get; set; }

    /// <summary>Holds the subscription to the changes back.</summary>
    public TaskCompletionSource? WatchGate { get; set; }

    /// <summary>Holds the next answers of <see cref="GetRulesAsync"/> back, one by one.</summary>
    public Queue<TaskCompletionSource> RuleGates { get; } = [];

    /// <summary>Holds the next previews of a purge back, one by one.</summary>
    public Queue<TaskCompletionSource> PurgeGates { get; } = [];

    public static LyraJournalEntry Line(long sequence, LyraLogLevel level = LyraLogLevel.Information, string? message = null) => new()
    {
        File = "app-1.json",
        Sequence = sequence,
        Timestamp = Now.AddMinutes(-1000 + sequence),
        Level = level,
        Message = message ?? $"line {sequence}",
        Category = "Shop.Orders",
        CorrelationId = $"corr-{sequence}"
    };

    public JournalTestSource With(int lines)
    {
        Lines.AddRange(Enumerable.Range(1, lines).Select(sequence => Line(sequence)));
        return this;
    }

    public async Task<LyraJournalCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken)
    {
        await (CapabilitiesGate?.Task ?? Task.CompletedTask);
        Fail(nameof(GetCapabilitiesAsync));
        return Capabilities;
    }

    public Task<IReadOnlyList<LyraJournalFile>> GetFilesAsync(CancellationToken cancellationToken)
    {
        Fail(nameof(GetFilesAsync));
        return Task.FromResult<IReadOnlyList<LyraJournalFile>>([.. Files]);
    }

    public Task<LyraJournalAnswer> ReadAsync(LyraJournalQuery query, CancellationToken cancellationToken)
    {
        Queries.Add(query);
        Fail(nameof(ReadAsync));
        var found = Lines.Where(line => query.To is not { } end || line.Timestamp <= end).Reverse().ToArray();
        return Task.FromResult(Shape(new LyraJournalAnswer
        {
            Entries = [.. found.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)],
            TotalCount = found.Length,
            JournalCount = found.Length,
            ExcludedCount = 3,
            FileCount = Files.Count,
            Version = Version,
            ReadAt = Lines.Count == 0 ? Now : Lines[^1].Timestamp
        }));
    }

    public Task<string?> GetVersionAsync(CancellationToken cancellationToken)
    {
        VersionReads++;
        Fail(nameof(GetVersionAsync));
        return Task.FromResult(Version);
    }

    public async Task<IAsyncDisposable?> WatchAsync(Action changed, CancellationToken cancellationToken)
    {
        Fail(nameof(WatchAsync));
        Changed = changed;
        await (WatchGate?.Task ?? Task.CompletedTask);
        return Signals ? new Subscription(this) : null;
    }

    public async Task<LyraJournalRuleList> GetRulesAsync(LyraJournalRuleDraft? preview, CancellationToken cancellationToken)
    {
        if (RuleGates.TryDequeue(out var gate))
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        Fail(nameof(GetRulesAsync));
        return RuleList ?? new LyraJournalRuleList([.. Rules], PreviewCount: preview?.Pattern.Length);
    }

    public Task AddRuleAsync(LyraJournalRuleDraft rule, CancellationToken cancellationToken) => Write(nameof(AddRuleAsync), rule, () =>
        Rules.Add(new LyraJournalRule($"r{Rules.Count + 1}", rule, 7)));

    public Task UpdateRuleAsync(string id, LyraJournalRuleDraft rule, CancellationToken cancellationToken) => Write(nameof(UpdateRuleAsync), $"{id} {rule}", () =>
        Rules[Rules.FindIndex(known => known.Id == id)] = new LyraJournalRule(id, rule, 7));

    public Task SetRuleEnabledAsync(string id, bool enabled, CancellationToken cancellationToken) => Write(nameof(SetRuleEnabledAsync), $"{id} {enabled}", () =>
    {
        var index = Rules.FindIndex(known => known.Id == id);
        Rules[index] = Rules[index] with { Rule = Rules[index].Rule with { Enabled = enabled } };
    });

    public Task DeleteRuleAsync(string id, CancellationToken cancellationToken) => Write(nameof(DeleteRuleAsync), id, () => Rules.RemoveAll(known => known.Id == id));

    public async Task<LyraJournalPurgePlan> PreviewPurgeAsync(int days, CancellationToken cancellationToken)
    {
        if (PurgeGates.TryDequeue(out var gate))
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        Fail(nameof(PreviewPurgeAsync));
        return days > 100 ? new LyraJournalPurgePlan(0, 0) : Plan;
    }

    public async Task<LyraJournalPurgeResult> PurgeAsync(int days, CancellationToken cancellationToken)
    {
        await Write(nameof(PurgeAsync), days, () => Files.RemoveAt(0));
        return Purged;
    }

    public Task<Stream> OpenFileAsync(string file, CancellationToken cancellationToken)
    {
        Fail(nameof(OpenFileAsync));
        Writes.Add($"open {file}");
        return Task.FromResult<Stream>(new MemoryStream("line"u8.ToArray()));
    }

    public Task<LyraJournalExport> ExportAsync(LyraJournalQuery query, CancellationToken cancellationToken)
    {
        Fail(nameof(ExportAsync));
        Exports.Add(query);
        return Task.FromResult(new LyraJournalExport("lines.csv", "text/csv", Exported));
    }

    private void Fail(string member)
    {
        if (Failures.TryGetValue(member, out var failure))
        {
            throw failure;
        }
    }

    private Task Write(string member, object what, Action apply)
    {
        Fail(member);
        Writes.Add($"{member} {what}");
        apply();
        return Task.CompletedTask;
    }

    private sealed class Subscription(JournalTestSource source) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            source.Unwatched = true;
            return ValueTask.CompletedTask;
        }
    }
}
