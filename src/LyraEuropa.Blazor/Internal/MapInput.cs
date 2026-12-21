using System.Text.RegularExpressions;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The checks <see cref="Components.LyraMap"/> makes on what a host gives it: the colour of a line, written as an SVG
/// <c>stroke</c> attribute only when it is a literal colour, and the address template of the tiles.
/// </summary>
internal static class MapInput
{
    private const string Number = @"[+-]?(?:\d+(?:\.\d+)?|\.\d+)";

    /// <summary>A hexadecimal colour (3, 4, 6 or 8 digits) or an <c>rgb()</c>, <c>rgba()</c>, <c>hsl()</c> or <c>hsla()</c> of numbers, commas or spaces with an optional <c>/ alpha</c>.</summary>
    internal static bool IsColor(string? value) => value is { Length: > 0 and <= 80 } && ColorPattern.IsMatch(value.Trim());

    /// <summary>
    /// Refuses a tile address template that is not an absolute <c>https://</c> or <c>http://</c> address, or a path rooted
    /// in <c>/</c>, or that lacks one of the <c>{z}</c>, <c>{x}</c> and <c>{y}</c> placeholders, or holds any other.
    /// </summary>
    /// <exception cref="ArgumentException">The template is not valid.</exception>
    internal static string TileUrl(string? template)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            throw new ArgumentException("LyraMap.TileUrl must be an address template with {z}, {x} and {y}.", nameof(template));
        }

        var trimmed = template.Trim();
        var rooted = trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || (trimmed.StartsWith('/') && !trimmed.StartsWith("//", StringComparison.Ordinal));
        if (!rooted || trimmed.Any(char.IsWhiteSpace) || trimmed.IndexOfAny(['"', '\'', '<', '>', '\\']) >= 0)
        {
            throw new ArgumentException($"LyraMap.TileUrl must start with https://, http:// or a single /, without spaces or quotes: '{template}'.", nameof(template));
        }

        var placeholders = PlaceholderPattern.Matches(trimmed).Select(match => match.Value).ToArray();
        var unknown = placeholders.Where(name => name is not ("{z}" or "{x}" or "{y}")).ToArray();
        var missing = new[] { "{z}", "{x}", "{y}" }.Where(name => !placeholders.Contains(name)).ToArray();
        if (unknown.Length > 0 || missing.Length > 0 || trimmed.Count(c => c == '{') != placeholders.Length || trimmed.Count(c => c == '}') != placeholders.Length)
        {
            throw new ArgumentException($"LyraMap.TileUrl must hold exactly the placeholders {{z}}, {{x}} and {{y}}: '{template}'.", nameof(template));
        }

        return trimmed;
    }

    /// <summary>
    /// Refuses a layer list holding a null layer, a layer whose <see cref="LyraMapTileLayer.TileUrl"/> is not a valid template
    /// (see <see cref="TileUrl"/>), or whose <see cref="LyraMapTileLayer.Opacity"/> is not a number from 0 to 1.
    /// </summary>
    /// <exception cref="ArgumentException">A layer is not valid.</exception>
    internal static void ValidateLayers(IReadOnlyList<LyraMapTileLayer> layers)
    {
        for (var index = 0; index < layers.Count; index++)
        {
            var layer = layers[index] ?? throw new ArgumentException($"LyraMap: tile layer {index} is null.", nameof(layers));
            try
            {
                TileUrl(layer.TileUrl);
            }
            catch (ArgumentException error)
            {
                throw new ArgumentException($"LyraMap: tile layer {index}: {error.Message}", nameof(layers), error);
            }

            if (!double.IsFinite(layer.Opacity) || layer.Opacity is < 0 or > 1)
            {
                throw new ArgumentException($"LyraMap: the opacity of tile layer {index} must be from 0 to 1, not {layer.Opacity}.", nameof(layers));
            }
        }
    }

    private static readonly Regex ColorPattern = new("^(?:#[0-9a-fA-F]{3,4}|#[0-9a-fA-F]{6}|#[0-9a-fA-F]{8}"
        + @"|(?:rgba?|hsla?)\(\s*" + Number + @"(?:%|deg)?\s*,\s*" + Number + @"%?\s*,\s*" + Number + @"%?\s*(?:,\s*" + Number + @"%?\s*)?\)"
        + @"|(?:rgba?|hsla?)\(\s*" + Number + @"(?:%|deg)?\s+" + Number + @"%?\s+" + Number + @"%?\s*(?:/\s*" + Number + @"%?\s*)?\))$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex PlaceholderPattern = new(@"\{[^{}]*\}", RegexOptions.CultureInvariant);
}
