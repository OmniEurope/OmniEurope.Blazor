namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A measured label size and what was measured: when the text, size or weight changes the
/// signature no longer matches and the estimate is used until the browser measures again.
/// </summary>
internal sealed class MindMapMeasuredLabel(string signature, double width, double height)
{
    public string Signature { get; } = signature;
    public double Width { get; } = width;
    public double Height { get; } = height;
}
