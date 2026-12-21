namespace LyraEuropa.Blazor.Components;

/// <summary>The new text of a run whose text the reader changed.</summary>
/// <param name="RunId">The <see cref="LyraDocumentInline.Id"/> of the run.</param>
/// <param name="Text">The text now in the run, on one line.</param>
public sealed record LyraRunTextChange(string RunId, string Text);
