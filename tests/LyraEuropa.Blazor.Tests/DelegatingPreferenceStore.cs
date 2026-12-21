using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A store that hands every call to <paramref name="inner"/>: a test store derives from it and overrides
/// only the call whose behaviour it changes.
/// </summary>
internal abstract class DelegatingPreferenceStore(ILyraPreferenceStore inner) : ILyraPreferenceStore
{
    protected ILyraPreferenceStore Inner { get; } = inner;

    public virtual Task<LyraPreference?> GetAsync(string key, CancellationToken cancellationToken = default) =>
        Inner.GetAsync(key, cancellationToken);

    public virtual Task<IReadOnlyList<LyraPreference>> GetChangedSinceAsync(DateTimeOffset? since, CancellationToken cancellationToken = default) =>
        Inner.GetChangedSinceAsync(since, cancellationToken);

    public virtual Task<LyraPreference> SaveAsync(LyraPreference preference, CancellationToken cancellationToken = default) =>
        Inner.SaveAsync(preference, cancellationToken);

    public virtual ValueTask<string> GetScopeAsync(CancellationToken cancellationToken = default) =>
        Inner.GetScopeAsync(cancellationToken);
}
