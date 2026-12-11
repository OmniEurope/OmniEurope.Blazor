namespace OmniEurope.Blazor.Components;

/// <summary>
/// A layer of tiles an <see cref="OmniMap"/> draws over its base tiles (<see cref="OmniMap.TileUrl"/>) and under its lines
/// and markers: live traffic, a rain radar, a hillshade... Read from <see cref="TileUrl"/> like the base tiles (256-pixel
/// Web Mercator tiles), drawn at <see cref="Opacity"/>, its <see cref="Attribution"/> shown after the base one while it is
/// <see cref="Visible"/>.
/// </summary>
public sealed record OmniMapTileLayer
{
    /// <summary>
    /// The address template of the layer's tiles, checked like <see cref="OmniMap.TileUrl"/>: an absolute <c>https://</c> or
    /// <c>http://</c> address, or a path rooted in <c>/</c>, with exactly the placeholders <c>{z}</c>, <c>{x}</c> and
    /// <c>{y}</c>. Required; anything else raises <see cref="ArgumentException"/>. A host under a strict Content Security
    /// Policy allows that server in <c>img-src</c>.
    /// </summary>
    public required string TileUrl { get; init; }

    /// <summary>How opaque the layer is drawn, from 0 (not seen) to 1 (as served): 1 by default.</summary>
    public double Opacity { get; init; } = 1;

    /// <summary>
    /// The attribution of the layer's tiles, shown as text after the attribution of the base tiles while the layer is
    /// visible. Null, the default, adds none.
    /// </summary>
    public string? Attribution { get; init; }

    /// <summary>
    /// Whether the layer is drawn: true by default. A hidden layer loads no tile and shows no attribution; turning it on
    /// or off is a new list given to <see cref="OmniMap.TileLayers"/>, without reloading the map.
    /// </summary>
    public bool Visible { get; init; } = true;

    /// <summary>A stable identity for the layer's element across renders (its <c>@key</c>). Null, the default, uses its position in the list.</summary>
    public object? Key { get; init; }
}
