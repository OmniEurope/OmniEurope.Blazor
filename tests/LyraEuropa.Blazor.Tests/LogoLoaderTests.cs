using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The loading indicator drawn with the site's logo: a status said in words, a decorative mark that
/// floats and never turns, and a still mark for less motion.
/// </summary>
public sealed class LogoLoaderTests : LyraBunitContext
{
    [Fact]
    public void TheLoader_IsAStatusSaidInWords_AroundADecorativeLogo()
    {
        var loader = Render<LyraLogoLoader>(parameters => parameters
            .Add(component => component.Size, LyraControlSize.Large)
            .AddChildContent("<img src=\"logo.svg\" alt=\"\" />"));

        var root = loader.Find(".lyra-logo-loader");
        Assert.Equal("status", root.GetAttribute("role"));
        Assert.Contains("lyra-logo-loader--large", root.ClassList);
        Assert.Equal("true", loader.Find(".lyra-logo-loader__mark").GetAttribute("aria-hidden"));
        Assert.NotNull(loader.Find(".lyra-logo-loader__mark > img"));
        Assert.Equal("Chargement en cours", loader.Find(".lyra-visually-hidden").TextContent);

        var named = Render<LyraLogoLoader>(parameters => parameters
            .Add(component => component.Label, "Chargement du tableau de bord")
            .AddChildContent("<svg></svg>"));
        Assert.Equal("Chargement du tableau de bord", named.Find(".lyra-visually-hidden").TextContent);
    }

    [Fact]
    public void TheLogo_Floats_NeverTurns_AndStandsStillForLessMotion()
    {
        var mark = ShippedLookTests.Body(".lyra-logo-loader__mark");
        Assert.StartsWith("lyra-float ", ShippedLookTests.Value(mark, "animation"), StringComparison.Ordinal);

        var css = StylesheetSource.Read();
        var keyframes = System.Text.RegularExpressions.Regex.Match(css, @"@keyframes lyra-float \{[^@]*?\}\s*\}");
        Assert.True(keyframes.Success, "No @keyframes lyra-float in the stylesheet.");
        Assert.Contains("translateY", keyframes.Value, StringComparison.Ordinal);
        Assert.DoesNotContain("rotate", keyframes.Value, StringComparison.Ordinal);
        Assert.Contains("    .lyra-logo-loader__mark { animation: none; }", ReducedMotionBlock(css), StringComparison.Ordinal);
    }

    // The reduced-motion block of the loader: from its media query to its closing brace.
    private static string ReducedMotionBlock(string css)
    {
        var start = css.IndexOf("@media (prefers-reduced-motion: reduce) {\n    .lyra-logo-loader__mark", StringComparison.Ordinal);
        Assert.True(start >= 0, "No reduced-motion block for the logo loader.");
        return css[start..css.IndexOf("\n}", start, StringComparison.Ordinal)];
    }

    [Fact]
    public void ALogoThatAnimatesItself_PlaysItsOwnAnimation_AndHoldsStillForLessMotion()
    {
        // Request of 2026-10-03: an animated plane must play its own keyframes rather than float.
        var animated = Render<LyraLogoLoader>(parameters => parameters
            .Add(component => component.AnimatedMark, true)
            .AddChildContent("<svg class=\"plane\"></svg>"));
        var plain = Render<LyraLogoLoader>(parameters => parameters.AddChildContent("<svg></svg>"));

        Assert.Contains("lyra-logo-loader--animated", animated.Find(".lyra-logo-loader").ClassList);
        Assert.DoesNotContain("lyra-logo-loader--animated", plain.Find(".lyra-logo-loader").ClassList);
        Assert.Equal("status", animated.Find(".lyra-logo-loader").GetAttribute("role"));
        Assert.Equal("none", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-logo-loader--animated .lyra-logo-loader__mark"), "animation"));
        Assert.Contains(".lyra-logo-loader--animated .lyra-logo-loader__mark * { animation: none !important; }", ReducedMotionBlock(StylesheetSource.Read()), StringComparison.Ordinal);
    }
}
