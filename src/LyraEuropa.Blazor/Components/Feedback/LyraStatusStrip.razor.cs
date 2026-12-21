namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A row of statuses: the last runs of a job as coloured points, the slices of an availability window
/// as a bar of segments, a pulsing point for what is still going. Each item carries its own name and
/// tooltip and may lead somewhere.
/// </summary>
/// <remarks>
/// The statuses are the host's own words (<c>success</c>, <c>failed</c>, <c>up</c>...): the strip
/// knows none of them and paints each with the tone its <see cref="Map"/> gives it (the same
/// <see cref="LyraStatusMap{TValue}"/> an <see cref="LyraStatusBadge{TValue}"/> reads), so the same strip
/// serves any vocabulary. Items are drawn in the order given; a host showing its latest runs last
/// reverses them itself.
/// </remarks>
public partial class LyraStatusStrip
{
    /// <summary>The items, in the order they are drawn.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<LyraStatusStripItem> Items { get; set; } = [];

    /// <summary>
    /// The tone of each status, by status key, compared with the comparer the map was built with; only
    /// <see cref="LyraStatus.Tone"/> is read, each item keeping its own label. A status missing from it,
    /// or every status when null (the default), is drawn <see cref="LyraTone.Neutral"/>.
    /// </summary>
    [Parameter]
    public LyraStatusMap<string>? Map { get; set; }

    /// <summary>
    /// The statuses drawn pulsing, the ones still in progress. The pulse stops for a reader who asks
    /// the system for reduced motion.
    /// </summary>
    [Parameter]
    public IReadOnlyList<string> Pulsing { get; set; } = [];

    /// <summary>Points side by side, or segments sharing the width.</summary>
    [Parameter]
    public LyraStatusStripShape Shape { get; set; } = LyraStatusStripShape.Dot;

    /// <summary>Accessible name of the strip; the localized "status history" when empty.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>What is written when there is no item; a localized default when empty.</summary>
    [Parameter]
    public string? EmptyText { get; set; }

    /// <summary>
    /// Raised when an item without <see cref="LyraStatusStripItem.Href"/> is activated. With a handler,
    /// such items are buttons; without one, they are plain marks.
    /// </summary>
    [Parameter]
    public EventCallback<LyraStatusStripItem> OnItemClick { get; set; }

    private string EffectiveLabel => LocalizeOr(Label, "StatusStripLabel");

    private string EffectiveEmptyText => LocalizeOr(EmptyText, "StatusStripEmpty");

    private string ItemCss(LyraStatusStripItem item) => CssClassBuilder.Combine(
    [
        "lyra-status-strip__item",
        $"lyra-status-strip__item--{ToneOf(item).ToString().ToLowerInvariant()}",
        Pulsing.Contains(item.Status) ? "lyra-status-strip__item--pulse" : null
    ]);

    private LyraTone ToneOf(LyraStatusStripItem item) =>
        Map is not null && Map.TryGet(item.Status, out var status) ? status.Tone : LyraTone.Neutral;

    private static string? SafeHref(LyraStatusStripItem item) =>
        string.IsNullOrWhiteSpace(item.Href) ? null : LyraUriPolicy.EnsureSafe(item.Href, nameof(LyraStatusStripItem.Href));
}
