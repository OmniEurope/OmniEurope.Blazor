using System.Text;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The estimated width of a chart text, which .NET lays out without the page's fonts. Never less than the average
/// advance of <see cref="CharacterWidth"/> per character, and more when the letters are wide: a name
/// in capitals is about a third wider than the same name in small letters, an ideograph is as wide as it is high.
/// </summary>
internal static class ChartTextWidth
{
    /// <summary>
    /// Estimated advance of one character at <see cref="ChartSizes.FontSize"/>: 0.57 em, a little above the
    /// average glyph of a sans-serif face, so an estimate errs towards more room. A text of wide letters takes more
    /// (<see cref="Of"/>).
    /// </summary>
    internal const double CharacterWidth = 1.7;

    // Advances in em, taken from the wider of Segoe UI and Arial, the sans-serif faces charts are mostly drawn with.
    private const double Ordinary = 0.57;
    private const double Thin = 0.3;
    private const double Narrow = 0.36;
    private const double Capital = 0.78;
    private const double SlimCapital = 0.67;
    private const double WideSmall = 0.84;
    private const double WideCapital = 0.98;
    private const double Ideograph = 1;
    private const double Emoji = 1.4;

    private const string ThinCharacters = " \u00A0\u202F.,:;'\u2019|!()[]iljI/";
    private const string NarrowCharacters = "tfr-\"";
    private const string SlimCapitals = "ABEFJKLPSTVXYZ";
    // M, W, the two ligatures, the per cent and at signs, the ellipsis, the long dash and the wide Cyrillic letters.
    private const string WideCharacters = "MW\u00C6\u0152@%\u2026\u2014\u041C\u0428\u0429\u0416\u042E\u0424\u042B";
    private const string WideSmallCharacters = "mw\u00E6\u0153\u043C\u0448\u0449\u0436\u044E\u0444\u044B";

    /// <summary>The estimated width of <paramref name="text"/>, in the units its <paramref name="size"/> is given in.</summary>
    internal static double Of(string? text, double size)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var letters = 0d;
        foreach (var rune in text.EnumerateRunes())
        {
            letters += Advance(rune);
        }

        return Math.Max(text.Length * CharacterWidthAt(size), letters * size);
    }

    /// <summary>Whether <paramref name="text"/> fits in <paramref name="room"/> at <paramref name="size"/>.</summary>
    internal static bool Fits(string text, double room, double size) =>
        Of(text, size) <= room + (0.001 * CharacterWidthAt(size));

    /// <summary>Estimated advance of one character of a text of <paramref name="size"/> view box units.</summary>
    internal static double CharacterWidthAt(double size) => CharacterWidth * size / ChartSizes.FontSize;

    private static double Advance(Rune rune)
    {
        if (rune.IsBmp && Listed((char)rune.Value) is { } listed)
        {
            return listed;
        }

        return Rune.GetUnicodeCategory(rune) switch
        {
            UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format => 0,
            UnicodeCategory.UppercaseLetter or UnicodeCategory.TitlecaseLetter when rune.IsBmp => Capital,
            _ when IsIdeograph(rune.Value) => Ideograph,
            _ when !rune.IsBmp || rune.Value is >= 0x2600 and <= 0x27BF => Emoji,
            _ => Ordinary
        };
    }

    private static double? Listed(char character) =>
        ThinCharacters.Contains(character, StringComparison.Ordinal) ? Thin
        : NarrowCharacters.Contains(character, StringComparison.Ordinal) ? Narrow
        : SlimCapitals.Contains(character, StringComparison.Ordinal) ? SlimCapital
        : WideCharacters.Contains(character, StringComparison.Ordinal) ? WideCapital
        : WideSmallCharacters.Contains(character, StringComparison.Ordinal) ? WideSmall
        : null;

    // The blocks of full width characters: Hangul, Chinese and Japanese, their punctuation and the full width forms.
    private static readonly (int First, int Last)[] FullWidthBlocks =
    [
        (0x1100, 0x115F), (0x2E80, 0xA4CF), (0xAC00, 0xD7A3), (0xF900, 0xFAFF),
        (0xFE30, 0xFE6F), (0xFF01, 0xFF60), (0xFFE0, 0xFFE6), (0x20000, 0x3FFFD)
    ];

    private static bool IsIdeograph(int value)
    {
        foreach (var (first, last) in FullWidthBlocks)
        {
            if (value >= first && value <= last)
            {
                return true;
            }
        }

        return false;
    }
}
