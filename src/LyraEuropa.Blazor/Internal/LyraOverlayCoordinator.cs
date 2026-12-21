using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

internal sealed class LyraOverlayCoordinator
{
    private readonly List<LyraPortalEntry> _entries = [];

    internal event Action? Changed;

    /// <summary>An entry already shown got new content: only its slot has to follow.</summary>
    internal event Action<object>? EntryUpdated;

    internal IReadOnlyList<LyraPortalEntry> Entries => _entries;

    internal LyraPortalEntry? Find(object owner) =>
        _entries.Find(entry => ReferenceEquals(entry.Owner, owner));

    internal void Register(object owner, LyraPortalKind kind, RenderFragment content, Func<Task> closeAsync)
    {
        var index = _entries.FindIndex(entry => ReferenceEquals(entry.Owner, owner));
        var entry = new LyraPortalEntry(owner, kind, content, closeAsync);
        if (index >= 0)
        {
            _entries[index] = entry;
            EntryUpdated?.Invoke(owner);
            return;
        }

        _entries.Add(entry);
        Changed?.Invoke();
    }

    internal void Unregister(object owner)
    {
        if (_entries.RemoveAll(entry => ReferenceEquals(entry.Owner, owner)) > 0)
        {
            Changed?.Invoke();
        }
    }
}
