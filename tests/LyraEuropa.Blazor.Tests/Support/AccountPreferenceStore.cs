using System.Collections.Concurrent;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A store per account: the scope is the signed-in <see cref="User"/>, or <see cref="LyraPreferences.NoUserScope"/>
/// when nobody is signed in, and any call made then fails the test. The preference tests derive their own
/// store from it to count, hold or watch the calls.
/// </summary>
internal abstract class AccountPreferenceStore(string? user) : ILyraPreferenceStore
{
    private readonly ConcurrentDictionary<string, MemoryPreferenceStore> _accounts = new(StringComparer.Ordinal);

    private volatile string? _user = user;

    public string? User
    {
        get => _user;
        set => _user = value;
    }

    public MemoryPreferenceStore Of(string user) => _accounts.GetOrAdd(user, name => new MemoryPreferenceStore { Scope = name });

    /// <summary>The store of the signed-in account.</summary>
    protected virtual MemoryPreferenceStore Current() =>
        Of(User ?? throw new InvalidOperationException("No user is signed in: the store must not be called."));

    public virtual Task<LyraPreference?> GetAsync(string key, CancellationToken cancellationToken = default) => Current().GetAsync(key, cancellationToken);

    public Task<IReadOnlyList<LyraPreference>> GetChangedSinceAsync(DateTimeOffset? since, CancellationToken cancellationToken = default) =>
        Current().GetChangedSinceAsync(since, cancellationToken);

    public virtual Task<LyraPreference> SaveAsync(LyraPreference preference, CancellationToken cancellationToken = default) => Current().SaveAsync(preference, cancellationToken);

    public virtual ValueTask<string> GetScopeAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(User ?? LyraPreferences.NoUserScope);
}
