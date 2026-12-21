namespace LyraEuropa.Blazor.Components;

/// <summary>One line of an <see cref="LyraLogViewer"/>.</summary>
/// <param name="Text">The text of the line, shown as written: a message template is rendered by the host.</param>
/// <param name="Level">Its severity; warnings and errors are tinted.</param>
/// <param name="Timestamp">When it was written, shown before the text when present.</param>
public sealed record LyraLogLine(string Text, LyraLogLevel Level = LyraLogLevel.Information, DateTimeOffset? Timestamp = null);
