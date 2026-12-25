using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The width .NET gives a chart text: never less than the text takes on screen, in em, as measured in Chromium with
/// Segoe UI and Arial (the wider of the two).
/// </summary>
public sealed class ChartTextWidthTests
{
    [Theory]
    [InlineData("Reception and visitor lobby", 12.03)]
    [InlineData("MAINTENANCE WORKSHOP", 13.5)]
    [InlineData("LONG TERM EQUIPMENT RENTAL", 16.32)]
    [InlineData("WWW MMM WWW", 8.85)]
    [InlineData("100%", 2.56)]
    [InlineData("ШИРОКИЙ ЩИТ", 7.62)]
    [InlineData("東京中央倉庫", 6)]
    [InlineData("한국 창고", 4.28)]
    [InlineData("😀😀😀", 4.12)]
    public void TheEstimate_IsNeverUnderTheWidthShown_NorFarAboveIt(string text, double shown)
    {
        var estimate = ChartTextWidth.Of(text, 1);

        Assert.True(estimate >= shown, $"{estimate:0.00} em for {shown} em shown");
        Assert.True(estimate <= shown * 1.3, $"{estimate:0.00} em for {shown} em shown");
    }

    [Fact]
    public void AnOrdinaryText_KeepsTheAverageAdvancePerCharacter() =>
        Assert.Equal(12 * LyraChartContext.CharacterWidthAt(4), ChartTextWidth.Of("a short list", 4), 6);

    [Fact]
    public void NoText_HasNoWidth()
    {
        Assert.Equal(0, ChartTextWidth.Of(null, 3));
        Assert.Equal(0, ChartTextWidth.Of(string.Empty, 3));
    }

    [Fact]
    public void AMarkOverALetter_TakesNoRoomOfItsOwn() =>
        Assert.Equal(ChartTextWidth.Of("MWM", 3), ChartTextWidth.Of("M\u0301WM", 3), 6);

    [Fact]
    public void ACut_NeverSplitsACharacterWrittenInTwoHalves()
    {
        for (var room = 0.5; room < 9; room += 0.1)
        {
            var cut = ChartLabelRow.Cut("😀😀😀😀😀", room, 1);
            Assert.All(cut.EnumerateRunes(), rune => Assert.NotEqual(System.Text.Rune.ReplacementChar, rune));
        }
    }

    [Theory]
    [InlineData("\u1100")]
    [InlineData("\u2E80")]
    [InlineData("\uAC00")]
    [InlineData("\uF900")]
    [InlineData("\uFE30")]
    [InlineData("\uFF01")]
    [InlineData("\uFFE0")]
    public void ACharacterOfAFullWidthBlock_IsAsWideAsItIsHigh(string text) =>
        Assert.Equal(10, ChartTextWidth.Of(text, 10), 6);

    [Theory]
    [InlineData("\u10FF")]
    [InlineData("\u1160")]
    [InlineData("\u2190")]
    [InlineData("\u27C0")]
    public void ACharacterBesideTheFullWidthBlocks_HasTheAdvanceOfAnOrdinaryLetter(string text) =>
        Assert.Equal(5.7, ChartTextWidth.Of(text, 10), 6);

    [Theory]
    [InlineData("\u2600", 14)]
    [InlineData("\u27BF", 14)]
    [InlineData("\U0001D400", 14)]
    [InlineData("\u01C5", 7.8)]
    public void ASymbol_ACapitalOfThreeForms_AndACapitalBeyondTheBasicPlane_HaveTheirOwnWidth(string text, double width) =>
        Assert.Equal(width, ChartTextWidth.Of(text, 10), 6);

    [Fact]
    public void AnIdeographBeyondTheBasicPlane_IsNoWiderThanItsTwoHalvesCounted() =>
        Assert.Equal(2 * LyraChartContext.CharacterWidthAt(10), ChartTextWidth.Of("\U00020000", 10), 6);

    [Theory]
    [InlineData("\u20DD")]
    [InlineData("\u200B")]
    public void AnEnclosingMarkOrAFormatCharacter_TakesNoRoomOfItsOwn(string unseen) =>
        Assert.Equal(ChartTextWidth.Of("MW", 10), ChartTextWidth.Of($"MW{unseen}", 10), 6);

    [Fact]
    public void ARowWithoutNames_IsEmpty_AndATextOfSpacesTooWideForItsRoomIsOneEmptyLine()
    {
        Assert.Empty(ChartLabelRow.Fit([], 0, 100, 3, 1.5));
        Assert.Equal([string.Empty], ChartLabelRow.Wrap("      ", 1, 3, 2));
    }

    [Fact]
    public void APieLabel_IsCutOnlyWhenItsSingleLineIsNotItsWholeText()
    {
        static PieLabelLayout.Label Label(params string[] lines) =>
            new("0,0", 0, null, [.. lines.Select((line, index) => new PieLabelLayout.Line(index, line))], "Meeting room");

        Assert.True(Label("Meeti…").IsCut);
        Assert.False(Label("Meeting room").IsCut);
        Assert.False(Label("Meeting", "room").IsCut);
    }
}
