using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

internal sealed class LyraPortalEntry(object owner, LyraPortalKind kind, RenderFragment content, Func<Task> closeAsync)
{
    public object Owner { get; } = owner;
    public LyraPortalKind Kind { get; } = kind;
    public RenderFragment Content { get; } = content;
    public Func<Task> CloseAsync { get; } = closeAsync;
}
