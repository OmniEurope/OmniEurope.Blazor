namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What an <see cref="LyraAccordion"/> hands down to its items: its settings, and the registry that
/// lets an item closing its peers (single mode) reach them.
/// </summary>
internal sealed class LyraAccordionContext
{
    private readonly List<ILyraAccordionRow> _items = [];

    public bool Multiple { get; set; }
    public bool KeepContent { get; set; }
    public LyraHeadingLevel Level { get; set; } = LyraHeadingLevel.H3;

    public void Register(ILyraAccordionRow item) => _items.Add(item);

    public void Unregister(ILyraAccordionRow item) => _items.Remove(item);

    /// <summary>
    /// In single mode, closes every other open row of the accordion, each reporting its own
    /// <see cref="LyraAccordionItem.ExpandedChanged"/> so a bound value stays true to the screen.
    /// </summary>
    public async Task ClosePeersAsync(ILyraAccordionRow opened)
    {
        if (Multiple)
        {
            return;
        }

        foreach (var peer in _items.Where(item => !ReferenceEquals(item, opened) && item.IsOpen).ToArray())
        {
            await peer.CloseFromPeerAsync();
        }
    }
}
