using System.Globalization;
using System.Text.RegularExpressions;

namespace LyraEuropa.Blazor.Showcase.Theming;

/// <summary>
/// The contrast ratios of the combination the visitor is previewing, pair by pair, as the reference
/// mockup lists them next to its preview (<c>docs/plans/archive/PLAN-004-maquette-themes.html</c>, <c>PAIRS</c>).
/// </summary>
/// <remarks>
/// The ratios are computed from the token values the page receives, with the WCAG 2 relative
/// luminance. A value this reader cannot resolve to an opaque colour (a colour with transparency, a
/// form it does not know) gives no ratio rather than a guessed one.
/// </remarks>
public static partial class ContrastAudit
{
    /// <summary>
    /// The pairs of the mockup, in its order: text on the surfaces, the accents, every ink on its
    /// fill (hover and press included), then the fills and the border against the surface. The last
    /// threshold is the 1.7 floor of the package, argued in
    /// <c>ShowcaseThemeTests.EveryPalette_KeepsItsBordersVisible</c>. Each pair is one the package's
    /// contrast matrix holds at the same threshold (checked by <c>ThemeContrastMatrixTests</c>).
    /// </summary>
    public static IReadOnlyList<ContrastPair> Pairs { get; } =
    [
        new("ContrastPair01", "--lyra-color-text", "--lyra-color-surface", 4.5),
        new("ContrastPair02", "--lyra-color-text", "--lyra-color-surface-muted", 4.5),
        new("ContrastPair03", "--lyra-color-text", "--lyra-color-surface-hover", 4.5),
        new("ContrastPair04", "--lyra-color-text-muted", "--lyra-color-surface", 4.5),
        new("ContrastPair05", "--lyra-color-text-muted", "--lyra-color-surface-muted", 4.5),
        new("ContrastPair06", "--lyra-color-text-muted", "--lyra-color-surface-hover", 4.5),
        new("ContrastPair07", "--lyra-color-accent-strong", "--lyra-color-surface", 4.5),
        new("ContrastPair08", "--lyra-color-accent-strong", "--lyra-color-accent-subtle", 4.5),
        new("ContrastPair09", "--lyra-color-accent-strong", "--lyra-color-surface-hover", 4.5),
        new("ContrastPair10", "--lyra-color-on-accent", "--lyra-color-accent", 4.5),
        new("ContrastPair11", "--lyra-color-on-success", "--lyra-color-success", 4.5),
        new("ContrastPair12", "--lyra-color-on-warning", "--lyra-color-warning", 4.5),
        new("ContrastPair13", "--lyra-color-on-danger", "--lyra-color-danger", 4.5),
        new("ContrastPair14", "--lyra-color-on-inverse", "--lyra-color-inverse-surface", 4.5),
        new("ContrastPair15", "--lyra-color-success", "--lyra-color-surface", 4.5),
        new("ContrastPair16", "--lyra-color-success", "--lyra-color-success-subtle", 4.5),
        new("ContrastPair17", "--lyra-color-warning", "--lyra-color-surface", 4.5),
        new("ContrastPair18", "--lyra-color-danger", "--lyra-color-surface", 4.5),
        new("ContrastPair19", "--lyra-color-danger", "--lyra-color-danger-subtle", 4.5),
        new("ContrastPair20", "--lyra-color-on-accent-fill", "--lyra-color-accent-fill", 4.5),
        new("ContrastPair21", "--lyra-color-on-success-fill", "--lyra-color-success-fill", 4.5),
        new("ContrastPair22", "--lyra-color-on-info-fill", "--lyra-color-info-fill", 4.5),
        new("ContrastPair23", "--lyra-color-on-bright", "--lyra-color-info-bright", 4.5),
        new("ContrastPair24", "--lyra-color-on-bright", "--lyra-color-success-bright", 4.5),
        new("ContrastPair25", "--lyra-color-on-bright", "--lyra-color-info-bright-hover", 4.5),
        new("ContrastPair26", "--lyra-color-on-bright", "--lyra-color-info-bright-active", 4.5),
        new("ContrastPair27", "--lyra-color-on-bright", "--lyra-color-success-bright-hover", 4.5),
        new("ContrastPair28", "--lyra-color-on-bright", "--lyra-color-success-bright-active", 4.5),
        new("ContrastPair29", "--lyra-color-on-deep", "--lyra-color-warning-deep", 4.5),
        new("ContrastPair30", "--lyra-color-on-deep", "--lyra-color-warning-deep-hover", 4.5),
        new("ContrastPair31", "--lyra-color-on-deep", "--lyra-color-warning-deep-active", 4.5),
        new("ContrastPair32", "--lyra-color-on-deep", "--lyra-color-danger-deep", 4.5),
        new("ContrastPair33", "--lyra-color-on-deep", "--lyra-color-danger-deep-hover", 4.5),
        new("ContrastPair34", "--lyra-color-on-deep", "--lyra-color-danger-deep-active", 4.5),
        new("ContrastPair35", "--lyra-color-on-accent-fill", "--lyra-color-accent-fill-hover", 4.5),
        new("ContrastPair36", "--lyra-color-on-accent-fill", "--lyra-color-accent-fill-active", 4.5),
        new("ContrastPair37", "--lyra-color-text", "--lyra-color-neutral-fill", 4.5),
        new("ContrastPair38", "--lyra-color-text", "--lyra-color-neutral-fill-hover", 4.5),
        new("ContrastPair39", "--lyra-color-text", "--lyra-color-neutral-fill-active", 4.5),
        new("ContrastPair40", "--lyra-color-accent-strong", "--lyra-color-surface-highlight", 4.5),
        new("ContrastPair41", "--lyra-color-accent-fill", "--lyra-color-surface", 3.0),
        new("ContrastPair42", "--lyra-color-success-fill", "--lyra-color-surface", 3.0),
        new("ContrastPair43", "--lyra-color-info-fill", "--lyra-color-surface", 3.0),
        new("ContrastPair44", "--lyra-color-warning-fill", "--lyra-color-surface", 3.0),
        new("ContrastPair45", "--lyra-color-danger-fill", "--lyra-color-surface", 3.0),
        new("ContrastPair46", "--lyra-color-accent", "--lyra-color-surface", 3.0),
        new("ContrastPair47", "--lyra-color-border", "--lyra-color-surface", 1.7)
    ];

    /// <summary>The colour tokens the mockup shows as swatches beside the ratios.</summary>
    public static IReadOnlyList<string> Swatches { get; } =
    [
        "--lyra-color-accent-fill", "--lyra-color-success-fill",
        "--lyra-color-info-fill", "--lyra-color-warning-fill",
        "--lyra-color-danger-fill", "--lyra-color-accent",
        "--lyra-color-accent-strong", "--lyra-color-success",
        "--lyra-color-info", "--lyra-color-warning",
        "--lyra-color-danger", "--lyra-color-text",
        "--lyra-color-text-muted", "--lyra-color-border",
        "--lyra-color-surface", "--lyra-color-surface-muted",
        "--lyra-color-surface-hover", "--lyra-color-surface-highlight"
    ];

    /// <summary>
    /// Every pair measured against one half of the combination. A token the half does not set takes
    /// its shipped value from the catalogue, as the page does.
    /// </summary>
    public static IReadOnlyList<ContrastResult> Measure(IReadOnlyDictionary<string, string> half, IReadOnlyList<ThemeToken> catalogue)
    {
        ArgumentNullException.ThrowIfNull(half);
        ArgumentNullException.ThrowIfNull(catalogue);
        var tokens = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var token in catalogue)
        {
            tokens[token.Name] = token.DefaultValue;
        }

        foreach (var (name, value) in half)
        {
            tokens[name] = value;
        }

        return
        [
            .. Pairs.Select(pair =>
            {
                var foreground = Resolve(tokens, pair.Foreground, 0);
                var background = Resolve(tokens, pair.Background, 0);
                return new ContrastResult(pair, foreground is null || background is null ? null : Ratio(foreground.Value, background.Value));
            })
        ];
    }

    /// <summary>The WCAG 2 contrast ratio of two opaque colours.</summary>
    public static double Ratio((double R, double G, double B) first, (double R, double G, double B) second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>The value of a token as an opaque colour, or null when it cannot be resolved.</summary>
    public static (double R, double G, double B)? ResolveToken(IReadOnlyDictionary<string, string> tokens, string name)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return Resolve(tokens, name, 0);
    }

    private static (double R, double G, double B)? Resolve(IReadOnlyDictionary<string, string> tokens, string name, int depth) =>
        depth < 16 && tokens.TryGetValue(name, out var value) ? Parse(tokens, value.Trim(), depth + 1) : null;

    private static (double R, double G, double B)? Parse(IReadOnlyDictionary<string, string> tokens, string value, int depth)
    {
        if (Hex().Match(value) is { Success: true } hex)
        {
            var digits = hex.Groups["digits"].Value;
            if (digits.Length == 3)
            {
                digits = string.Concat(digits.Select(digit => new string(digit, 2)));
            }

            return (
                int.Parse(digits[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                int.Parse(digits[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
                int.Parse(digits[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        }

        if (Reference().Match(value) is { Success: true } reference)
        {
            return Resolve(tokens, reference.Groups["name"].Value, depth);
        }

        if (Mix().Match(value) is { Success: true } mix)
        {
            var first = Parse(tokens, mix.Groups["first"].Value, depth + 1);
            var second = Parse(tokens, mix.Groups["second"].Value, depth + 1);
            if (first is null || second is null)
            {
                return null;
            }

            var share = double.Parse(mix.Groups["share"].Value, CultureInfo.InvariantCulture) / 100d;
            return (
                (first.Value.R * share) + (second.Value.R * (1 - share)),
                (first.Value.G * share) + (second.Value.G * (1 - share)),
                (first.Value.B * share) + (second.Value.B * (1 - share)));
        }

        return null;
    }

    private static double Luminance((double R, double G, double B) colour) =>
        (0.2126 * Channel(colour.R)) + (0.7152 * Channel(colour.G)) + (0.0722 * Channel(colour.B));

    private static double Channel(double value)
    {
        var channel = value / 255d;
        return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }

    [GeneratedRegex("^#(?<digits>[0-9a-fA-F]{6}|[0-9a-fA-F]{3})$")]
    private static partial Regex Hex();

    [GeneratedRegex(@"^var\((?<name>--lyra-[a-z0-9-]+)\)$")]
    private static partial Regex Reference();

    [GeneratedRegex(@"^color-mix\(in srgb, (?<first>[^,]+?) (?<share>\d+(?:\.\d+)?)%, (?<second>[^,]+)\)$")]
    private static partial Regex Mix();
}

/// <summary>One pair of the audit: a foreground token read on a background token, and the ratio it must reach.</summary>
/// <param name="LabelKey">Resource key of the pair's name.</param>
/// <param name="Foreground">The token drawn on top.</param>
/// <param name="Background">The token under it.</param>
/// <param name="Minimum">The ratio the pair must reach.</param>
public sealed record ContrastPair(string LabelKey, string Foreground, string Background, double Minimum);

/// <summary>A pair measured, with no ratio when a value could not be resolved to an opaque colour.</summary>
/// <param name="Pair">The pair measured.</param>
/// <param name="Ratio">The contrast ratio, or null.</param>
public sealed record ContrastResult(ContrastPair Pair, double? Ratio)
{
    /// <summary>Whether the pair reaches its minimum; false when it could not be measured.</summary>
    public bool Passes => Ratio >= Pair.Minimum;
}
