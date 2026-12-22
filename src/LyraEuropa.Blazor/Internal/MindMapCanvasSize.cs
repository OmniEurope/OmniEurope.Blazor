namespace LyraEuropa.Blazor.Components;

/// <summary>The size of the canvas element in CSS pixels, as reported by the browser.</summary>
internal sealed class MindMapCanvasSize(double width, double height)
{
    public double Width { get; } = width;
    public double Height { get; } = height;
}
