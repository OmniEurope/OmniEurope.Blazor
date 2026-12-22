namespace LyraEuropa.Blazor.Components;

/// <summary>One group header line to emit above a row, with the state its toggle reflects.</summary>
internal sealed class GridGroupHeader(string path, string text, int level, int count, bool expanded)
{
    public string Path { get; } = path;
    public string Text { get; } = text;
    public int Level { get; } = level;
    public int Count { get; } = count;
    public bool Expanded { get; } = expanded;
}
