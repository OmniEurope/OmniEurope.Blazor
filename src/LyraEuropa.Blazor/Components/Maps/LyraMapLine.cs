namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A line drawn on an <see cref="LyraMap"/> through its <see cref="Points"/>, in order: a route, or one stretch of it. Its
/// colour comes from <see cref="Tone"/>, or from <see cref="Color"/> when that is a valid CSS colour; a light casing under it
/// keeps it readable on any tile. Several lines with different tones draw a route in stretches (one per weather, per
/// mode of transport...).
/// </summary>
public sealed record LyraMapLine
{
    /// <summary>The points of the line, in order; two at least.</summary>
    public required IReadOnlyList<LyraGeoPoint> Points { get; init; }

    /// <summary>The colour of the line from the theme: <see cref="LyraTone.Accent"/> by default; <see cref="LyraTone.Neutral"/> is the text colour.</summary>
    public LyraTone Tone { get; init; } = LyraTone.Accent;

    /// <summary>
    /// A colour that replaces the one of <see cref="Tone"/>: a CSS hex colour (<c>#rgb</c>, <c>#rgba</c>, <c>#rrggbb</c>,
    /// <c>#rrggbbaa</c>) or an <c>rgb()</c>, <c>rgba()</c>, <c>hsl()</c> or <c>hsla()</c> of numbers. It is written as the
    /// <c>stroke</c> presentation attribute of the line, never as a style. Anything else is ignored and the tone applies.
    /// Null by default.
    /// </summary>
    public string? Color { get; init; }

    /// <summary>The width of the line in CSS pixels, whatever the zoom: 5 by default, a number above zero and at most 40.</summary>
    public double Width { get; init; } = 5;

    /// <summary>
    /// A text shown by the package tooltip while the pointer is on the line, and part of the accessible description of the
    /// map (the lines are not focusable, so their texts are read with the map). Null by default: no tooltip.
    /// </summary>
    public string? Tooltip { get; init; }

    /// <summary>
    /// A visible text always shown on the map at the middle of the line, measured along it (a duration, a distance, a name;
    /// <c>Text</c>, not <c>Label</c>, which names things for assistive technology in this library): a small
    /// plate of the theme's surface and text colours, readable in the light and the dark theme, that takes no pointer so the
    /// line stays clickable and draggable under it. It is real text of the page, so a screen reader reads it with the map
    /// (unlike <see cref="Tooltip"/>, which only shows on hover). Null or blank by default: no text.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    /// Whether the reader can pull the line, when the map has an <see cref="LyraMap.OnLineDrag"/> handler: a drag that
    /// starts on the line stretches it from the grabbed stretch to the pointer, the map staying still, and its release
    /// raises <see cref="LyraMap.OnLineDrag"/>. A pointer gesture only: the host also offers another way to add a waypoint
    /// (a draggable marker, a click on the map, a form). False by default.
    /// </summary>
    public bool Draggable { get; init; }

    /// <summary>Extra CSS classes on the line's SVG group. Null by default.</summary>
    public string? Class { get; init; }

    /// <summary>A stable identity for the line's element across renders (its <c>@key</c>). Null, the default, uses its position in the list.</summary>
    public object? Key { get; init; }
}
