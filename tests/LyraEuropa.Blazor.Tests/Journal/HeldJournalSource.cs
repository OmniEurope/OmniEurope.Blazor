using LyraEuropa.Blazor.Components.Journal;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// A journal whose answers the test holds back, member by member: what a slow service, one that ignores a cancellation
/// or one that turns it into an error of its own does. A write waits before it applies, a reading once it was asked.
/// </summary>
internal sealed class HeldJournalSource(JournalTestSource inner) : ILyraJournalSource
{
    /// <summary>The name <see cref="Holds"/> gives to the end of the subscription to the changes.</summary>
    public const string Unwatch = nameof(Unwatch);

    /// <summary>What the member of that name waits for.</summary>
    public Dictionary<string, Func<CancellationToken, Task>> Holds { get; } = [];

    /// <summary>The members asked, in order.</summary>
    public List<string> Asked { get; } = [];

    /// <summary>
    /// Holds <paramref name="member"/> with <paramref name="hold"/>. The task given completes once a call is held: a call
    /// is asked before it takes its hold, so only then may a test change the holds.
    /// </summary>
    public Task Hold(string member, Func<CancellationToken, Task> hold)
    {
        var taken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Holds[member] = cancellationToken =>
        {
            var held = hold(cancellationToken);
            taken.TrySetResult();
            return held;
        };
        return taken.Task;
    }

    /// <summary>Waits for the cancellation, then says it as a failure of its own, as many HTTP layers do.</summary>
    public static async Task WrapCancellationAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException exception)
        {
            throw new LyraJournalException(LyraJournalError.Unavailable, "wrapped", exception);
        }
    }

    public Task<LyraJournalCapabilities> GetCapabilitiesAsync(CancellationToken cancellationToken) =>
        ReadAsync(nameof(GetCapabilitiesAsync), () => inner.GetCapabilitiesAsync(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<LyraJournalFile>> GetFilesAsync(CancellationToken cancellationToken) =>
        ReadAsync(nameof(GetFilesAsync), () => inner.GetFilesAsync(cancellationToken), cancellationToken);

    public Task<LyraJournalAnswer> ReadAsync(LyraJournalQuery query, CancellationToken cancellationToken) =>
        ReadAsync(nameof(ReadAsync), () => inner.ReadAsync(query, cancellationToken), cancellationToken);

    public Task<string?> GetVersionAsync(CancellationToken cancellationToken) =>
        ReadAsync(nameof(GetVersionAsync), () => inner.GetVersionAsync(cancellationToken), cancellationToken);

    public async Task<IAsyncDisposable?> WatchAsync(Action changed, CancellationToken cancellationToken)
    {
        var subscription = await ReadAsync(nameof(WatchAsync), () => inner.WatchAsync(changed, cancellationToken), cancellationToken);
        return new HeldSubscription(subscription!, () => HoldAsync(Unwatch, CancellationToken.None));
    }

    public Task<LyraJournalRuleList> GetRulesAsync(LyraJournalRuleDraft? preview, CancellationToken cancellationToken) =>
        ReadAsync(nameof(GetRulesAsync), () => inner.GetRulesAsync(preview, cancellationToken), cancellationToken);

    public async Task AddRuleAsync(LyraJournalRuleDraft rule, CancellationToken cancellationToken)
    {
        await HoldAsync(nameof(AddRuleAsync), cancellationToken);
        await inner.AddRuleAsync(rule, cancellationToken);
    }

    public async Task UpdateRuleAsync(string id, LyraJournalRuleDraft rule, CancellationToken cancellationToken)
    {
        await HoldAsync(nameof(UpdateRuleAsync), cancellationToken);
        await inner.UpdateRuleAsync(id, rule, cancellationToken);
    }

    public async Task SetRuleEnabledAsync(string id, bool enabled, CancellationToken cancellationToken)
    {
        await HoldAsync(nameof(SetRuleEnabledAsync), cancellationToken);
        await inner.SetRuleEnabledAsync(id, enabled, cancellationToken);
    }

    public async Task DeleteRuleAsync(string id, CancellationToken cancellationToken)
    {
        await HoldAsync(nameof(DeleteRuleAsync), cancellationToken);
        await inner.DeleteRuleAsync(id, cancellationToken);
    }

    public Task<LyraJournalPurgePlan> PreviewPurgeAsync(int days, CancellationToken cancellationToken) =>
        ReadAsync(nameof(PreviewPurgeAsync), () => inner.PreviewPurgeAsync(days, cancellationToken), cancellationToken);

    public async Task<LyraJournalPurgeResult> PurgeAsync(int days, CancellationToken cancellationToken)
    {
        await HoldAsync(nameof(PurgeAsync), cancellationToken);
        return await inner.PurgeAsync(days, cancellationToken);
    }

    public Task<Stream> OpenFileAsync(string file, CancellationToken cancellationToken) =>
        ReadAsync(nameof(OpenFileAsync), () => inner.OpenFileAsync(file, cancellationToken), cancellationToken);

    public Task<LyraJournalExport> ExportAsync(LyraJournalQuery query, CancellationToken cancellationToken) =>
        ReadAsync(nameof(ExportAsync), () => inner.ExportAsync(query, cancellationToken), cancellationToken);

    private async Task<T> ReadAsync<T>(string member, Func<Task<T>> read, CancellationToken cancellationToken)
    {
        var answer = await read();
        await HoldAsync(member, cancellationToken);
        return answer;
    }

    private Task HoldAsync(string member, CancellationToken cancellationToken)
    {
        Asked.Add(member);
        return Holds.TryGetValue(member, out var hold) ? hold(cancellationToken) : Task.CompletedTask;
    }

    private sealed class HeldSubscription(IAsyncDisposable subscription, Func<Task> hold) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await subscription.DisposeAsync();
            await hold();
        }
    }
}
