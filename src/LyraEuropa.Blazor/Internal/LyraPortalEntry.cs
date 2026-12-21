using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

internal sealed record LyraPortalEntry(object Owner, LyraPortalKind Kind, RenderFragment Content, Func<Task> CloseAsync);
