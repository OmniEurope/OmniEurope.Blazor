namespace LyraEuropa.Blazor.Components;

/// <summary>Where a dragged node was dropped, as reported by <c>lyra-mindmap.js</c>.</summary>
internal sealed class MindMapNodeMove(string id, double x, double y)
{
    public string Id { get; } = id;
    public double X { get; } = x;
    public double Y { get; } = y;
}
