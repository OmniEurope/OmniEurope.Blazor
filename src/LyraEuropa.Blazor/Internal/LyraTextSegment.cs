namespace LyraEuropa.Blazor.Components;

/// <summary>A run of text, and whether it matches the searched text.</summary>
internal readonly record struct LyraTextSegment(string Text, bool Matched);
