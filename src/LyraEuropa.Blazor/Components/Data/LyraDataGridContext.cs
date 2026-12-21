namespace LyraEuropa.Blazor.Components;

internal sealed class LyraDataGridContext<TItem>
{
    public required Action<LyraDataGridColumnDefinition<TItem>> Register { get; init; }
    public required Action<string> Unregister { get; init; }

    /// <summary>
    /// Called by a column that kept its registration but took delegates with another target: the grid
    /// rendered its cells with the previous ones before its columns received the new ones.
    /// </summary>
    public required Action DelegatesAdopted { get; init; }
}
