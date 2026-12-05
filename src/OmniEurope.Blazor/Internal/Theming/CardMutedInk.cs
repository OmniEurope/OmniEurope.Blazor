using System.Globalization;
using System.Text.RegularExpressions;

namespace OmniEurope.Blazor.Components;

/// <summary>
/// Holds the muted text (<c>--omni-color-text-muted</c>) at the body ratio on the card fill and on the settings
/// tiles laid on it, not only on the page. A theme may tint the card away from the page (Aplat lays a third of
/// the accent in it, <c>--omni-card-background</c>), and the label of a stat tile or the hint of a setting is
/// written there: the muted ink computed against the page alone fell to 3.6:1 on such a card. The card fill is
/// read from the token set (a reference or a <c>color-mix</c> in sRGB, the forms the themes write), else the
/// shipped one, the layer fill; the settings tile is 6 % of the text over it, 10 % when hovered
/// (<c>Styles/10-editors-settings.css</c>). The muted ink is moved towards the pole of the body text in small
/// steps until it reads on the three, so it is bent no further than needed and only gains contrast on the page.
/// </summary>
/// <remarks>
/// A muted ink the theme writes itself as an expression (Givre) is kept as written while it reads on the three;
/// only when it falls short is it replaced by the moved colour. A set whose colours cannot be read (a palette
/// built by hand with other forms) is left as it is.
/// </remarks>
internal static partial class CardMutedInk
{
    private const string MutedToken = "--omni-color-text-muted";
    private const double Ratio = 4.5;

    /// <summary>The settings tile at rest and hovered: the share of the text colour over the card fill.</summary>
    private static readonly double[] TileTextShares = [0.06, 0.10];

    /// <summary>Moves the muted ink of <paramref name="tokens"/> until it reads on the card fill and its tiles.</summary>
    public static void Hold(IDictionary<string, string> tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        if (!tokens.TryGetValue(MutedToken, out var written)
            || Read(tokens, written, 0) is not { } muted
            || Read(tokens, "var(--omni-color-surface)", 0) is not { } surface
            || Read(tokens, "var(--omni-color-text)", 0) is not { } text)
        {
            return;
        }

        var cardValue = tokens.TryGetValue("--omni-card-background", out var own) ? own : "var(--omni-layer-fill)";
        if (Read(tokens, cardValue, 0) is not { } card)
        {
            return;
        }

        string[] grounds = [card, .. TileTextShares.Select(share => ThemeColor.Mix(text, card, share))];
        if (grounds.All(ground => ThemeColor.Contrast(muted, ground) >= Ratio))
        {
            return;
        }

        var pole = ThemeColor.Luminance(text) < ThemeColor.Luminance(surface) ? "#000000" : "#ffffff";
        var candidate = muted;
        // Steps of 2 % of the way towards the pole of the text, which gain contrast on grounds that sit on the
        // page's side; the fiftieth is the pole itself.
        for (var step = 1; step <= 50 && grounds.Any(ground => ThemeColor.Contrast(candidate, ground) < Ratio); step++)
        {
            candidate = ThemeColor.Mix(pole, muted, step * 0.02);
        }

        tokens[MutedToken] = candidate;
    }

    /// <summary>
    /// A colour value of the set as sRGB hex: a hex colour, a token reference, or a <c>color-mix</c> in sRGB of
    /// two of them (a colour mixed with transparent is laid over the page surface). Null for any other form.
    /// </summary>
    private static string? Read(IDictionary<string, string> tokens, string value, int depth)
    {
        if (depth > 8)
        {
            return null;
        }

        var trimmed = value.Trim();
        if (Hex().IsMatch(trimmed))
        {
            return trimmed;
        }

        var reference = Reference().Match(trimmed);
        if (reference.Success)
        {
            return tokens.TryGetValue(reference.Groups["name"].Value, out var target) ? Read(tokens, target, depth + 1) : null;
        }

        var mix = ColorMix().Match(trimmed);
        if (!mix.Success)
        {
            return null;
        }

        var first = Read(tokens, mix.Groups["first"].Value, depth + 1);
        var secondValue = mix.Groups["second"].Value == "transparent" ? "var(--omni-color-surface)" : mix.Groups["second"].Value;
        var second = Read(tokens, secondValue, depth + 1);
        var share = double.Parse(mix.Groups["share"].Value, CultureInfo.InvariantCulture) / 100d;
        return first is null || second is null ? null : ThemeColor.Mix(first, second, share);
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex Hex();

    [GeneratedRegex(@"^var\((?<name>--omni-[a-z0-9-]+)\)$")]
    private static partial Regex Reference();

    [GeneratedRegex(@"^color-mix\(in srgb, (?<first>var\(--omni-[a-z0-9-]+\)|#[0-9a-fA-F]{6}) (?<share>\d+(?:\.\d+)?)%, (?<second>var\(--omni-[a-z0-9-]+\)|#[0-9a-fA-F]{6}|transparent)\)$")]
    private static partial Regex ColorMix();
}
