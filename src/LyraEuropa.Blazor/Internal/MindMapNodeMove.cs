namespace LyraEuropa.Blazor.Components;

/// <summary>Where a dragged node was dropped, as reported by <c>lyra-mindmap.js</c>.</summary>
internal sealed record MindMapNodeMove(string Id, double X, double Y);
