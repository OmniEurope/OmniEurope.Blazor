namespace LyraEuropa.Blazor.Components;

/// <summary>A link of <see cref="LyraCodeEditor"/> followed with Ctrl+click.</summary>
/// <param name="Name">The <see cref="LyraCodeEditorLink.Name"/> of the pattern that produced the link.</param>
/// <param name="Target">The linked text.</param>
/// <param name="LineNumber">The line of the link, counted from 1.</param>
public sealed record LyraCodeEditorLinkEventArgs(string Name, string Target, int LineNumber);
