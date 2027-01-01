namespace LyraEuropa.Blazor.Components;

/// <summary>One series of a chart as it registered itself: what it draws and the colour it was given.</summary>
internal sealed class ChartSeriesRegistration(object owner, LyraChartSeriesKind kind, IReadOnlyList<LyraChartPoint> data, string? title, int colorIndex, bool colorByPoint = false)
{
    public object Owner { get; } = owner;
    public LyraChartSeriesKind Kind { get; } = kind;
    public IReadOnlyList<LyraChartPoint> Data { get; } = data;
    public string? Title { get; } = title;
    public int ColorIndex { get; } = colorIndex;
    public bool ColorByPoint { get; } = colorByPoint;
    public bool IsTotal { get; init; }
}
