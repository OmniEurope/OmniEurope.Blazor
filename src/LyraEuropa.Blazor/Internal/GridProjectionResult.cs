namespace LyraEuropa.Blazor.Components;

internal sealed class GridProjectionResult<TItem>(IReadOnlyList<TItem> items, int totalCount)
{
    public IReadOnlyList<TItem> Items { get; } = items;
    public int TotalCount { get; } = totalCount;
}
