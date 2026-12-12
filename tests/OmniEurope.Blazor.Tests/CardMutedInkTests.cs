using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// <see cref="CardMutedInk"/> on hand-written token sets: a muted ink too light for the card is moved until it reads
/// at the body ratio on the card and its settings tiles, and a set whose colours cannot be read is left as it is.
/// </summary>
public sealed class CardMutedInkTests
{
    private const string Muted = "--omni-color-text-muted";

    [Fact]
    public void ALightMutedInk_IsDarkenedUntilItReadsOnTheCardAndItsTiles()
    {
        var tokens = Set(muted: "#a0a0a0", card: "color-mix(in srgb, var(--omni-color-accent) 30%, transparent)");

        CardMutedInk.Hold(tokens);

        var moved = tokens[Muted];
        Assert.NotEqual("#a0a0a0", moved);
        var card = ThemeColor.Mix("#4340d2", "#ffffff", 0.30);
        Assert.True(ThemeColor.Contrast(moved, card) >= 4.5, $"{moved} on {card}");
        Assert.True(ThemeColor.Contrast(moved, ThemeColor.Mix("#111111", card, 0.10)) >= 4.5, $"{moved} on the hovered tile");
        Assert.True(ThemeColor.Contrast(moved, "#ffffff") > ThemeColor.Contrast("#a0a0a0", "#ffffff"));
    }

    [Fact]
    public void AMutedInkThatAlreadyReads_IsKeptAsWritten()
    {
        var tokens = Set(muted: "var(--omni-color-text)", card: "#ffffff");

        CardMutedInk.Hold(tokens);

        Assert.Equal("var(--omni-color-text)", tokens[Muted]);
    }

    [Fact]
    public void ASetWithoutAMutedInk_OrWithAnUnreadableOne_IsLeftAsItIs()
    {
        var none = Set(muted: null, card: "#ffffff");
        CardMutedInk.Hold(none);
        Assert.False(none.ContainsKey(Muted));

        var rgb = Set(muted: "rgb(160 160 160)", card: "#ffffff");
        CardMutedInk.Hold(rgb);
        Assert.Equal("rgb(160 160 160)", rgb[Muted]);

        Assert.Throws<ArgumentNullException>(() => CardMutedInk.Hold(null!));
    }

    [Fact]
    public void AnUnreadableCard_OrAReferenceLoop_LeavesTheMutedInkAlone()
    {
        var card = Set(muted: "#a0a0a0", card: "hsl(240 60% 50%)");
        CardMutedInk.Hold(card);
        Assert.Equal("#a0a0a0", card[Muted]);

        // A reference that points back to itself is given up after a few hops instead of recursing forever.
        var loop = Set(muted: "var(--omni-loop)", card: "#ffffff");
        loop["--omni-loop"] = "var(--omni-loop)";
        CardMutedInk.Hold(loop);
        Assert.Equal("var(--omni-loop)", loop[Muted]);
    }

    [Theory]
    [InlineData("--omni-color-text", "rgb(17 17 17)")]
    [InlineData("--omni-color-surface", "white")]
    [InlineData("--omni-card-background", "var(--omni-missing)")]
    [InlineData("--omni-card-background", "color-mix(in srgb, var(--omni-missing) 30%, #ffffff)")]
    [InlineData("--omni-card-background", "color-mix(in srgb, #4340d2 30%, var(--omni-missing))")]
    public void AnyColourTheCheckNeeds_ThatCannotBeRead_LeavesTheMutedInkAlone(string token, string value)
    {
        var tokens = Set(muted: "#a0a0a0", card: "#ffffff");
        tokens[token] = value;

        CardMutedInk.Hold(tokens);

        Assert.Equal("#a0a0a0", tokens[Muted]);
    }

    private static Dictionary<string, string> Set(string? muted, string card)
    {
        var tokens = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["--omni-color-surface"] = "#ffffff",
            ["--omni-color-text"] = "#111111",
            ["--omni-color-accent"] = "#4340d2",
            ["--omni-card-background"] = card,
        };
        if (muted is not null)
        {
            tokens[Muted] = muted;
        }

        return tokens;
    }
}
