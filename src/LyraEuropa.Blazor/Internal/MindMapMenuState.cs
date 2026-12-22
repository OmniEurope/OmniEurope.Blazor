namespace LyraEuropa.Blazor.Components;

/// <summary>
/// An open context menu: the node it was opened on (null for the canvas background), where it sits
/// on the canvas in pixels, and the map point under the pointer, where a new node would go.
/// </summary>
internal sealed class MindMapMenuState(string? nodeId, double left, double top, double mapX, double mapY)
{
    public string? NodeId { get; } = nodeId;
    public double Left { get; } = left;
    public double Top { get; } = top;
    public double MapX { get; } = mapX;
    public double MapY { get; } = mapY;
}
