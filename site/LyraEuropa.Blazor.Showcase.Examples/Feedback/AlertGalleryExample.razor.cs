using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Feedback;

/// <summary>Every alert severity in every fill, then the same severities with the message alone.</summary>
public partial class AlertGalleryExample
{
    private static readonly LyraFill[] Fills = [LyraFill.Outline, LyraFill.Solid, LyraFill.Tonal];

    private readonly HashSet<(LyraFill Fill, LyraSeverity Severity)> _closed = [];

    /// <summary>Whether each alert carries a cross that closes it.</summary>
    [Parameter]
    public bool Dismissible { get; set; } = true;

    private bool IsClosed(LyraFill fill, LyraSeverity severity) => _closed.Contains((fill, severity));

    private void Close(LyraFill fill, LyraSeverity severity) => _closed.Add((fill, severity));

    private void Restore() => _closed.Clear();
}
