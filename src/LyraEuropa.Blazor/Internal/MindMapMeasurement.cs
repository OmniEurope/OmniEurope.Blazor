namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The rendered size of one label, read by <c>lyra-mindmap.js</c> with <c>getBBox</c>. The key is
/// the <c>data-lyra-measure</c> value of the text element.
/// </summary>
internal sealed class MindMapMeasurement(string key, double width, double height)
{
    public string Key { get; } = key;
    public double Width { get; } = width;
    public double Height { get; } = height;
}
