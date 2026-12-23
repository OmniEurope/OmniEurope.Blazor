using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components.Web;
using static LyraEuropa.Blazor.Tests.ShippedLookTests;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraButtonVariant.GhostDanger"/>: the quiet button in the danger text colour. The markup is
/// rendered; the look is read from the stylesheet and held to the rules of Ghost (flat, no fill) and of the
/// danger text (the colour the theme contrast matrix measures on the page and on both ghost tints).
/// </summary>
public sealed class GhostDangerButtonTests : LyraBunitContext
{
    [Fact]
    public void GhostDanger_IsAppendedAfterEveryPublishedVariant()
    {
        Assert.Equal(7, (int)LyraButtonVariant.GhostDanger);
        Assert.Equal(LyraButtonVariant.Primary, new LyraButton().Variant);
    }

    [Fact]
    public void Button_RendersTheGhostDangerModifierAndNotTheDangerFill()
    {
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.Variant, LyraButtonVariant.GhostDanger)
            .AddChildContent("Abandon"));

        var classes = button.Find("button").ClassList;
        Assert.Contains("lyra-button--ghostdanger", classes);
        Assert.DoesNotContain("lyra-button--danger", classes);
        Assert.DoesNotContain("lyra-button--ghost", classes);
    }

    [Fact]
    public void Button_StillRaisesOnClickAndHonoursDisabled()
    {
        var clicks = 0;
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.Variant, LyraButtonVariant.GhostDanger)
            .Add(component => component.OnClick, (MouseEventArgs _) => clicks++)
            .AddChildContent("Abandon"));

        button.Find("button").Click();
        Assert.Equal(1, clicks);

        button.Render(parameters => parameters.Add(component => component.Disabled, true));
        Assert.True(button.Find("button").HasAttribute("disabled"));
    }

    [Fact]
    public void SplitButton_RendersTheGhostDangerModifier()
    {
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Abandon")
            .Add(component => component.Variant, LyraButtonVariant.GhostDanger));

        Assert.Contains("lyra-split-button--ghostdanger", split.Find(".lyra-split-button").ClassList);
    }

    [Fact]
    public void GhostDanger_IsFlatAndBodyLessInTheDangerTextColour()
    {
        var quiet = Body(".lyra-button--ghostdanger");

        Assert.Equal("transparent", Value(quiet, "--lyra-button-fill"));
        Assert.Equal("var(--lyra-color-danger)", Value(quiet, "--lyra-button-ink"));
        Assert.Equal("0 0 #0000", Value(quiet, "--lyra-button-shadow"));
        Assert.Equal("transparent", Value(quiet, "border-color"));
        Assert.NotEqual(Value(Body(".lyra-button--ghost"), "--lyra-button-ink"), Value(quiet, "--lyra-button-ink"));

        var press = Body(".lyra-button--ghostdanger:active:not(:disabled)");
        Assert.Contains("box-shadow: 0 0 #0000", press, StringComparison.Ordinal);
        Assert.StartsWith("color-mix(in srgb, var(--lyra-color-danger)", Value(press, "border-color"), StringComparison.Ordinal);
    }

    [Fact]
    public void GhostDanger_TintsOnHoverAndPressOnlyWithAFillTheDangerTextHoldsItsRatioOn()
    {
        var quiet = Body(".lyra-button--ghostdanger");

        // The danger text colour on the danger tint is a pair of the theme contrast matrix (every theme, palette
        // and mode); the page tints of Ghost are not, since the danger text falls below the text ratio on them.
        Assert.Equal("var(--lyra-color-danger-subtle)", Value(quiet, "--lyra-button-fill-hover"));
        Assert.Equal("var(--lyra-color-danger-subtle)", Value(quiet, "--lyra-button-fill-active"));
        Assert.Contains(ThemeContrastMatrixTests.Pairs, pair => pair is ("--lyra-color-danger", "--lyra-color-danger-subtle", >= 4.5));
        Assert.Contains(ThemeContrastMatrixTests.Pairs, pair => pair is ("--lyra-color-danger", "--lyra-color-surface", >= 4.5));
    }

    [Fact]
    public void GhostDanger_OnTheAccentBand_TakesTheTextOfTheBandInEveryState()
    {
        var band = Body(".lyra-header--accent :is(.lyra-button--ghostdanger, .lyra-split-button--ghostdanger)");

        // The danger colours are held against the surface and its danger tint, not against the accent.
        Assert.Equal("var(--lyra-color-on-accent)", Value(band, "--lyra-button-ink"));
        Assert.StartsWith("color-mix(in srgb, var(--lyra-color-on-accent)", Value(band, "--lyra-button-fill-hover"), StringComparison.Ordinal);
        Assert.StartsWith("color-mix(in srgb, var(--lyra-color-on-accent)", Value(band, "--lyra-button-fill-active"), StringComparison.Ordinal);

        var press = Rules().Single(rule => rule.Selector.Contains(".lyra-header--accent .lyra-button--ghostdanger:active:not(:disabled)", StringComparison.Ordinal));
        Assert.StartsWith("color-mix(in srgb, var(--lyra-color-on-accent)", Value(press.Body, "border-color"), StringComparison.Ordinal);
    }

    [Fact]
    public void SplitGhostDanger_HasTheColoursOfTheButtonAndStaysFlat()
    {
        var button = Body(".lyra-button--ghostdanger");
        var split = Body(".lyra-split-button--ghostdanger");
        foreach (var token in new[] { "--lyra-button-fill", "--lyra-button-fill-hover", "--lyra-button-fill-active", "--lyra-button-ink" })
        {
            Assert.Equal(Value(button, token), Value(split, token));
        }

        const string Parts = ".lyra-split-button--ghostdanger > :is(.lyra-split-button__main, .lyra-split-button__toggle)";
        Assert.Contains(Rules(), rule => rule.Selector.EndsWith(Parts, StringComparison.Ordinal) && rule.Body.Contains("border-color: transparent", StringComparison.Ordinal));
        Assert.Contains(Rules(), rule => rule.Selector.EndsWith(Parts + ":active:not(:disabled)", StringComparison.Ordinal) && rule.Body.Contains("box-shadow: 0 0 #0000", StringComparison.Ordinal));
        Assert.Contains(".lyra-split-button:not(.lyra-split-button--ghost):not(.lyra-split-button--ghostdanger) > .lyra-split-button__main", Rules().Select(rule => rule.Selector));
    }
}
