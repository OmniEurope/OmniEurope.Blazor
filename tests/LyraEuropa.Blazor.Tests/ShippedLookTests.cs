using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Non-regression of the shipped look ported from the PLAN-004 mockup (lot 7): button states, the
/// fills shared by buttons, badges and alerts, letter spacing, progress, busy veil, the layer tokens
/// and the small radius. Each test reads the source stylesheet, or renders the component when the
/// markup is what matters.
/// </summary>
public sealed partial class ShippedLookTests : LyraBunitContext
{
    internal static readonly string Css = Uncommented(StylesheetSource.Read());

    [GeneratedRegex(@"(?<selector>[^{}]+)\{(?<body>[^{}]*)\}")]
    private static partial Regex Rule();

    // ---- T3, T9: every variant hovers and presses through its own shades ----

    [Fact]
    public void EveryButtonVariant_NamesItsFillItsHoverItsPressAndItsInk()
    {
        foreach (var variant in Enum.GetNames<LyraButtonVariant>().Select(name => name.ToLowerInvariant()))
        {
            var body = Body($".lyra-button--{variant}");
            foreach (var part in new[] { "--lyra-button-fill:", "--lyra-button-fill-hover:", "--lyra-button-fill-active:", "--lyra-button-ink:" })
            {
                Assert.Contains(part, body, StringComparison.Ordinal);
            }
        }

        Assert.Contains("background: var(--lyra-button-fill-hover)", Body(".lyra-button:hover:not(:disabled)"), StringComparison.Ordinal);
        var press = Body(".lyra-button:active:not(:disabled)");
        Assert.Contains("background: var(--lyra-button-fill-active)", press, StringComparison.Ordinal);
        Assert.Contains("transform: var(--lyra-button-press-transform, translateY(1px))", press, StringComparison.Ordinal);
        Assert.Contains("box-shadow: var(--lyra-button-press-shadow, var(--lyra-button-shadow))", press, StringComparison.Ordinal);
    }

    [Fact]
    public void EverySplitButtonVariant_HasTheFillsOfTheButtonOfTheSameVariant()
    {
        foreach (var variant in Enum.GetValues<LyraButtonVariant>())
        {
            var name = variant.ToString().ToLowerInvariant();
            // Secondary renders without a class: its colours sit on the component root.
            var split = variant == LyraButtonVariant.Secondary ? BodyWith(".lyra-split-button", "--lyra-button-fill:") : Body($".lyra-split-button--{name}");
            var button = Body($".lyra-button--{name}");
            foreach (var token in new[] { "--lyra-button-fill", "--lyra-button-fill-hover", "--lyra-button-fill-active", "--lyra-button-ink" })
            {
                Assert.Equal(Value(button, token), Value(split, token));
            }
        }

        const string Parts = ".lyra-split-button > :is(.lyra-split-button__main, .lyra-split-button__toggle)";
        Assert.Contains("background: var(--lyra-button-fill-hover)", Body(Parts + ":hover:not(:disabled)"), StringComparison.Ordinal);
        Assert.Contains("background: var(--lyra-button-fill-active)", Body(Parts + ":active:not(:disabled)"), StringComparison.Ordinal);
        Assert.Contains("transform: var(--lyra-button-press-transform, translateY(1px))", Body(Parts + ":active:not(:disabled)"), StringComparison.Ordinal);
    }

    [Fact]
    public void NoHoverRule_PaintsALiteralColourOrMixesInWhite()
    {
        var offenders = Rules()
            .Where(rule => rule.Selector.Contains(":hover", StringComparison.Ordinal))
            .Where(rule => Regex.IsMatch(rule.Body, @"#(?!0000\b)[0-9a-fA-F]{3,8}\b|\brgba?\(|\bhsla?\(|\bwhite\b|\bblack\b"))
            .Select(rule => rule.Selector)
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void ButtonPress_AnimatesTransformAndShadowExceptUnderReducedMotion()
    {
        var transition = Value(Body(".lyra-button"), "transition");
        Assert.Contains("transform var(--lyra-duration-press)", transition, StringComparison.Ordinal);
        Assert.Contains("box-shadow var(--lyra-duration-fast)", transition, StringComparison.Ordinal);
        Assert.Equal("80ms", Value(Body(":root"), "--lyra-duration-press"));
        Assert.Equal("120ms", Value(Body(":root"), "--lyra-duration-fast"));
        Assert.Matches(@"@media \(prefers-reduced-motion: reduce\) \{\s*\.lyra-button \{ animation: none; transition: none; \}", Css);
    }

    // ---- T6, T10: Secondary is a grey fill without border and keeps the theme's relief ----

    [Fact]
    public void OnlyTheGhostButton_DropsTheThemeRelief()
    {
        var offenders = Rules()
            .Where(rule => Regex.IsMatch(rule.Selector, @"\.lyra-(split-)?button--(?!ghost)[a-z]+"))
            .Where(rule => rule.Body.Contains("--lyra-button-shadow:", StringComparison.Ordinal) || rule.Body.Contains("box-shadow: 0 0 #0000", StringComparison.Ordinal))
            .Select(rule => rule.Selector)
            .ToList();

        Assert.Empty(offenders);
        Assert.Contains("box-shadow: 0 0 #0000", Body(".lyra-button--ghost:active:not(:disabled)"), StringComparison.Ordinal);
    }

    [Fact]
    public void SecondaryButton_IsTheNeutralFillWithThePageTextAndNoBorder()
    {
        var secondary = Body(".lyra-button--secondary");
        Assert.Equal("var(--lyra-color-neutral-fill)", Value(secondary, "--lyra-button-fill"));
        Assert.Equal("var(--lyra-color-neutral-fill-hover)", Value(secondary, "--lyra-button-fill-hover"));
        Assert.Equal("var(--lyra-color-neutral-fill-active)", Value(secondary, "--lyra-button-fill-active"));
        Assert.Equal("var(--lyra-color-text)", Value(secondary, "--lyra-button-ink"));
        Assert.DoesNotContain("border", secondary, StringComparison.Ordinal);
    }

    // ---- T4: the end padding gives the letter spacing back ----

    [Fact]
    public void LetterSpacing_DefaultsToZeroEmAndIsSubtractedFromTheEndPadding()
    {
        Assert.Equal("0em", Value(ShapeDefaults(), "--lyra-button-letter-spacing"));
        Assert.Equal(
            "var(--lyra-button-padding-inline, var(--lyra-button-pad-x)) calc(var(--lyra-button-padding-inline, var(--lyra-button-pad-x)) - var(--lyra-button-letter-spacing, 0em))",
            Value(Rules().Single(rule => rule.Selector == ".lyra-button" && rule.Body.Contains("padding-inline", StringComparison.Ordinal)).Body, "padding-inline"));
        Assert.Equal(
            "var(--lyra-space-md) calc(var(--lyra-space-md) - var(--lyra-button-letter-spacing, 0em))",
            Value(Rules().Single(rule => rule.Selector == ".lyra-tabs__tab" && rule.Body.Contains("padding-inline", StringComparison.Ordinal)).Body, "padding-inline"));
        Assert.Contains("- var(--lyra-button-letter-spacing, 0em))", Body(".lyra-toggle-button,\n.lyra-split-button__main"), StringComparison.Ordinal);
    }

    // ---- T7, T12: progress label and circle ----

    [Fact]
    public void ProgressLabelAndCircle_DoNotShrinkUnderTheirContent()
    {
        Assert.Equal("none", Value(Body(".lyra-progress__label,\n.lyra-progress__circle"), "flex"));
    }

    [Fact]
    public void ProgressCircle_TurnsFromItsRestThroughExactlyOneTurn()
    {
        var rest = Regex.Match(Body(".lyra-progress__circle"), @"transform: rotate\((?<deg>-?\d+)deg\)");
        var turn = Regex.Match(Css, @"@keyframes lyra-spin-circle \{ from \{ transform: rotate\((?<from>-?\d+)deg\); \} to \{ transform: rotate\((?<to>-?\d+)deg\); \} \}");

        Assert.True(rest.Success && turn.Success, "The circle's rest rotation or its keyframes are missing.");
        Assert.Equal(rest.Groups["deg"].Value, turn.Groups["from"].Value);
        Assert.Equal(360, int.Parse(turn.Groups["to"].Value, CultureInfo.InvariantCulture) - int.Parse(turn.Groups["from"].Value, CultureInfo.InvariantCulture));
        Assert.Contains("animation: lyra-spin-circle", Body(".lyra-progress--indeterminate .lyra-progress__circle"), StringComparison.Ordinal);
    }

    // ---- T11: the busy veil covers the border ----

    [Fact]
    public void BusyVeil_CoversTheBorderWithoutClippingTheControl()
    {
        var host = Body(".lyra-busy,\n.btn-busy");
        Assert.DoesNotContain("overflow", host, StringComparison.Ordinal);
        Assert.Contains("position: relative", host, StringComparison.Ordinal);

        // R1-19: the veil overhangs its box by --lyra-busy-veil-outset, which is the border of a button (so the
        // veil still covers it) and 0 on anything else (see BusyButtonTests.TheVeil_OverhangsOnlyTheBorderOfAButton_NeverAContainer).
        var veil = Body(".lyra-busy::after,\n.btn-busy::after");
        Assert.Equal("calc(-1 * var(--lyra-busy-veil-outset, 0px))", Value(veil, "inset"));
        Assert.Equal("inherit", Value(veil, "border-radius"));
        var buttons = Body(":is(.lyra-button, .lyra-toggle-button, .lyra-split-button__main, .lyra-split-button__toggle).lyra-busy,\n.btn-busy");
        Assert.Equal("var(--lyra-button-border-width, 1px)", Value(buttons, "--lyra-busy-veil-outset"));
    }

    // ---- T22, T24: one fill and one ink per intention for buttons, solid badges and alerts ----

    /// <summary>
    /// recette R-22 (owner decision of 2026-10-22, which supersedes the earlier rule that a solid badge
    /// takes the fill and the ink of its button): every solid badge reads its own badge tokens, and none of
    /// them is a button, alert or notification token, so changing the badge never moves a button. The values
    /// of those tokens, one ink per mode and 4.5:1 on every fill, are held by <see cref="ThemeContrastMatrixTests"/>.
    /// </summary>
    [Theory]
    [InlineData(LyraTone.Neutral)]
    [InlineData(LyraTone.Accent)]
    [InlineData(LyraTone.Info)]
    [InlineData(LyraTone.Success)]
    [InlineData(LyraTone.Warning)]
    [InlineData(LyraTone.Danger)]
    public void SolidBadge_ReadsItsOwnFillAndInkTokens(LyraTone badge)
    {
        var tone = badge.ToString().ToLowerInvariant();
        var solid = badge == LyraTone.Accent ? Body(".lyra-badge--solid") : Body($".lyra-badge--solid.lyra-badge--{tone}");

        Assert.Equal($"var(--lyra-badge-solid-fill-{tone})", Value(solid, "background"));
        Assert.Equal($"var(--lyra-badge-solid-ink-{tone})", Value(solid, "color"));
    }

    [Fact]
    public void EveryBadgeVariant_HasItsTonalInk()
    {
        foreach (var variant in Enum.GetNames<LyraTone>().Select(name => name.ToLowerInvariant()))
        {
            Assert.Contains("--lyra-badge-ink:", Body($".lyra-badge--{variant}"), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Badge_RendersTheSolidFillAndTheInfoIntention()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Tone, LyraTone.Info)
            .Add(component => component.Fill, LyraFill.Solid)
            .AddChildContent("En revue"));

        var classes = badge.Find(".lyra-badge").ClassList;
        Assert.Contains("lyra-badge--info", classes);
        Assert.Contains("lyra-badge--solid", classes);
    }

    [Theory]
    [InlineData(LyraSeverity.Info, LyraButtonVariant.Info)]
    [InlineData(LyraSeverity.Success, LyraButtonVariant.Success)]
    [InlineData(LyraSeverity.Warning, LyraButtonVariant.Warning)]
    [InlineData(LyraSeverity.Danger, LyraButtonVariant.Danger)]
    public void Alert_TakesExactlyTheFillAndInkOfTheButtonOfItsIntention(LyraSeverity severity, LyraButtonVariant button)
    {
        var alert = Body($".lyra-alert--{severity.ToString().ToLowerInvariant()}");
        var fills = Body($".lyra-button--{button.ToString().ToLowerInvariant()}");

        Assert.Equal(Value(fills, "--lyra-button-fill"), Value(alert, "--lyra-alert-fill"));
        Assert.Equal(Value(fills, "--lyra-button-ink"), Value(alert, "--lyra-alert-on"));
    }

    [Fact]
    public void SolidAlert_IsDrawnLikeAButtonWithoutAnySideBar()
    {
        var filled = Body(".lyra-alert--solid");
        // The fill is whole unless a theme lets its colour field through it (--lyra-alert-fill-opacity, Givre).
        Assert.Equal("color-mix(in srgb, var(--lyra-alert-fill) var(--lyra-alert-fill-opacity, 100%), transparent)", Value(filled, "background"));
        Assert.Equal("var(--lyra-alert-on)", Value(filled, "color"));
        // A theme may flatten it (--lyra-alert-shadow, Aplat); the package draws it otherwise.
        Assert.StartsWith("var(--lyra-alert-shadow, inset 0 1px 0 rgb(255 255 255 / 14%), 0 1px 2px var(--lyra-elevation-shadow", Value(filled, "box-shadow"), StringComparison.Ordinal);
        Assert.Contains("color-mix(in srgb, var(--lyra-alert-fill) 60%, transparent)", Value(filled, "box-shadow"), StringComparison.Ordinal);
        Assert.Equal("var(--lyra-alert-radius, var(--lyra-radius))", Value(Body(".lyra-alert"), "border-radius"));

        var sideBars = Rules()
            .Where(rule => rule.Selector.Contains(".lyra-alert", StringComparison.Ordinal))
            .Where(rule => Regex.IsMatch(rule.Body, @"border-(inline-start|inline-end|left|right)\s*:"))
            .Select(rule => rule.Selector)
            .ToList();
        Assert.Empty(sideBars);
    }

    [Fact]
    public void AlertDiscTitleAndClose_ShareTheDiscSizeInEveryDensity()
    {
        Assert.Equal("var(--lyra-alert-icon)", Value(Body(".lyra-alert__title"), "line-height"));
        foreach (var part in new[] { ".lyra-alert__icon", ".lyra-alert__dismiss" })
        {
            Assert.Equal("var(--lyra-alert-icon)", Value(Body(part), "block-size"));
            Assert.Equal("var(--lyra-alert-icon)", Value(Body(part), "inline-size"));
        }

        Assert.Equal("var(--lyra-alert-glyph)", Value(Body(".lyra-alert__icon svg"), "block-size"));

        // The 44 px target survives a smaller visible close button.
        Assert.Equal("min(0px, calc((var(--lyra-alert-icon) - 2.75rem) / 2))", Value(Body(".lyra-alert__dismiss::before"), "inset"));

        foreach (var (selector, icon, glyph) in new[]
                 {
                     (":root,\n[data-lyra-density=\"comfortable\"]", "1.5rem", "1rem"),
                     ("[data-lyra-density=\"compact\"]", "1.125rem", "0.75rem"),
                     ("[data-lyra-density=\"spacious\"]", "1.75rem", "1.125rem")
                 })
        {
            Assert.Equal(icon, Value(Body(selector), "--lyra-alert-icon"));
            Assert.Equal(glyph, Value(Body(selector), "--lyra-alert-glyph"));
        }
    }

    [Theory]
    [InlineData(LyraSeverity.Info, "M12 11v6M12 7h.01")]
    [InlineData(LyraSeverity.Success, "m6.5 12.5 3.5 3.5 7.5-8")]
    [InlineData(LyraSeverity.Warning, "M12 7v6M12 17h.01")]
    [InlineData(LyraSeverity.Danger, "M8 8l8 8M16 8l-8 8")]
    public void Alert_DrawsTheSeverityGlyphAloneInItsDisc(LyraSeverity severity, string path)
    {
        var alert = Render<LyraAlert>(parameters => parameters
            .Add(component => component.Severity, severity)
            .Add(component => component.Fill, LyraFill.Solid)
            .Add(component => component.Title, "Titre")
            .AddChildContent("Message."));

        var glyph = alert.Find(".lyra-alert__icon > svg.lyra-alert__glyph");
        Assert.Equal("0 0 24 24", glyph.GetAttribute("viewBox"));
        Assert.Equal(path, Assert.Single(glyph.QuerySelectorAll("path")).GetAttribute("d"));
        Assert.Equal("true", alert.Find(".lyra-alert__icon").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void Alert_PutsTheConsumerIconInTheDiscInsteadOfTheGlyph()
    {
        var alert = Render<LyraAlert>(parameters => parameters
            .Add(component => component.Icon, builder => builder.AddMarkupContent(0, "<svg class=\"probe-icon\"></svg>"))
            .AddChildContent("Message."));

        Assert.Single(alert.FindAll(".lyra-alert__icon > .probe-icon"));
        Assert.Empty(alert.FindAll(".lyra-alert__glyph"));
    }

    // ---- T14: the layer tokens, each with the previous value as its fallback ----

    [Theory]
    [InlineData(".lyra-card", "background", "var(--lyra-card-background, var(--lyra-color-surface))")]
    [InlineData(".lyra-card", "border", "var(--lyra-card-border-width, var(--lyra-border-width)) solid var(--lyra-card-border-color, var(--lyra-color-border))")]
    [InlineData(".lyra-dialog", "background", "var(--lyra-dialog-background, var(--lyra-card-background, var(--lyra-color-surface)))")]
    [InlineData(".lyra-dialog", "box-shadow", "inset 0 0 0 var(--lyra-border-width) var(--lyra-card-border-color, transparent), var(--lyra-overlay-shadow, var(--lyra-shadow-lg))")]
    [InlineData(".lyra-menu", "box-shadow", "var(--lyra-overlay-shadow, var(--lyra-shadow-md))")]
    [InlineData(".lyra-popover__panel", "box-shadow", "var(--lyra-overlay-shadow, var(--lyra-shadow-md))")]
    [InlineData(".lyra-data-grid__popover-panel", "box-shadow", "var(--lyra-overlay-shadow, var(--lyra-shadow-md))")]
    [InlineData(".lyra-combo__list", "box-shadow", "var(--lyra-overlay-shadow, var(--lyra-shadow-md))")]
    [InlineData(".lyra-autocomplete__results", "box-shadow", "var(--lyra-overlay-shadow, var(--lyra-shadow-md))")]
    [InlineData(".lyra-multi-select-compact__panel", "box-shadow", "var(--lyra-overlay-shadow, var(--lyra-shadow-md-strong))")]
    [InlineData(".lyra-mindmap__menu", "box-shadow", "var(--lyra-overlay-shadow, var(--lyra-shadow-md))")]
    public void LayerTokens_FallBackToThePreviousLook(string selector, string property, string expected)
    {
        Assert.Equal(expected, Value(Body(selector), property));
    }

    // ---- The hooks of Relief, Givre and Aplat, each neutral when a theme does not set it (Givre's frosted cards included) ----

    [Theory]
    [InlineData(".lyra-theme-scope", "background-image", "var(--lyra-backdrop, none)")]
    [InlineData(".lyra-theme-scope", "isolation", "var(--lyra-scope-isolation, auto)")]
    [InlineData(".lyra-input", "box-shadow", "var(--lyra-input-shadow, 0 0 #0000)")]
    [InlineData(".lyra-input:focus-visible", "box-shadow", "var(--lyra-focus-ring), var(--lyra-input-shadow, 0 0 #0000)")]
    [InlineData(".lyra-overlay", "backdrop-filter", "var(--lyra-scrim-filter, none)")]
    [InlineData(".lyra-input", "background", "var(--lyra-input-background, var(--lyra-color-surface))")]
    [InlineData(".lyra-input", "border", "var(--lyra-border-width) solid var(--lyra-input-border-color, var(--lyra-color-border))")]
    [InlineData(".lyra-password", "background", "var(--lyra-input-background, var(--lyra-color-surface))")]
    [InlineData(".lyra-password", "border", "var(--lyra-border-width) solid var(--lyra-input-border-color, var(--lyra-color-border))")]
    public void ThemeHooks_AreNeutralWithoutATheme(string selector, string property, string expected)
    {
        Assert.Equal(expected, Value(Body(selector), property));
    }

    [Fact]
    public void ThemeHooks_AreResetOnEveryScope()
    {
        var body = Body("[data-lyra-theme]");
        Assert.Equal("none", Value(body, "--lyra-backdrop"));
        Assert.Equal("auto", Value(body, "--lyra-scope-isolation"));
        Assert.Equal("none", Value(body, "--lyra-scope-motion"));
        Assert.Equal("initial", Value(body, "--lyra-shell-background"));
        Assert.Equal("none", Value(body, "--lyra-card-filter"));
        Assert.Equal("0 0 #0000", Value(body, "--lyra-input-shadow"));
        Assert.Equal("none", Value(body, "--lyra-scrim-filter"));
        Assert.Equal("initial", Value(body, "--lyra-dialog-background"));
        Assert.Equal("initial", Value(body, "--lyra-input-background"));
        Assert.Equal("initial", Value(body, "--lyra-input-border-color"));
        Assert.Equal("initial", Value(body, "--lyra-grid-background"));
        Assert.Equal("initial", Value(body, "--lyra-alert-shadow"));
        Assert.Equal("initial", Value(body, "--lyra-alert-fill-opacity"));
    }

    /// <summary>
    /// Givre's frost is one hook on the card surfaces (--lyra-card-filter): every surface drawn on the
    /// card fill is positioned and carries the pseudo-element, which paints nothing without the hook.
    /// The two hooks that used to have to be set with it are gone.
    /// </summary>
    [Fact]
    public void FrostedSurfaces_ShareOneHook()
    {
        string[] surfaces = [".lyra-card", ".lyra-stat-tile", ".lyra-fact-tile", ".lyra-settings-tile", ".lyra-appearance-settings__row", ".lyra-selectable-card", ".lyra-upload__file"];
        var positioned = Rules().Single(rule => rule.Selector.StartsWith(".lyra-card,", StringComparison.Ordinal) && rule.Body.Contains("position", StringComparison.Ordinal));
        var frost = Rules().Single(rule => rule.Selector.StartsWith(".lyra-card::before,", StringComparison.Ordinal));

        Assert.Equal("relative", Value(positioned.Body, "position"));
        Assert.Equal(surfaces, positioned.Selector.Split(",\n"));
        Assert.Equal(surfaces.Select(surface => surface + "::before"), frost.Selector.Split(",\n"));
        Assert.Equal("var(--lyra-card-filter, none)", Value(frost.Body, "backdrop-filter"));
        Assert.Equal("\"\"", Value(frost.Body, "content"));
        Assert.Equal("-1", Value(frost.Body, "z-index"));
        Assert.Equal("none", Value(frost.Body, "pointer-events"));

        Assert.DoesNotContain("--lyra-card-position", Css, StringComparison.Ordinal);
        Assert.DoesNotContain("--lyra-card-frost", Css, StringComparison.Ordinal);
        Assert.All(LyraThemePresets.All, preset =>
        {
            Assert.False(preset.Shape.ContainsKey("--lyra-card-frost"), preset.Name);
            Assert.False(preset.Shape.ContainsKey("--lyra-card-position"), preset.Name);
            // The theme isolates the scope for the frost of its cards (Givre) and may for the layer over a canvas
            // (Trou noir); a theme that only gets a canvas from its backdrop (Octet) is isolated by the scope
            // itself while the canvas draws (.lyra-theme-scope--canvas, checked below); nothing else isolates.
            Assert.True(!preset.Shape.ContainsKey("--lyra-card-filter") || preset.Shape.ContainsKey("--lyra-scope-isolation"), preset.Name);
            Assert.True(!preset.Shape.ContainsKey("--lyra-scope-isolation") || preset.Shape.ContainsKey("--lyra-card-filter") || preset.Shape.ContainsKey("--lyra-scope-canvas"), preset.Name);
        });
        Assert.Equal("isolate", Value(Body(".lyra-theme-scope--canvas"), "isolation"));
    }

    /// <summary>
    /// A theme scope nested in another inherits nothing of the outer theme's shape: every shape token a
    /// theme of the catalogue sets is declared again on every scope, by the generated block (the tokens
    /// of the shipped theme), the theme hooks or the shape defaults. Palette and mode tokens are the
    /// generated colour blocks' concern; Givre's field stops are read only inside --lyra-backdrop.
    /// </summary>
    [Fact]
    public void EveryShapeTokenOfTheCatalogue_IsDeclaredAgainOnEveryScope()
    {
        var shipped = LyraThemePresets.All[0].Shape.Keys;
        var hooks = Body("[data-lyra-theme]");
        var defaults = ShapeDefaults();
        var missing = LyraThemePresets.All
            .SelectMany(preset => preset.Shape.Keys.Concat(preset.DarkShape.Keys))
            .Distinct(StringComparer.Ordinal)
            .Where(name => !name.StartsWith("--lyra-color-", StringComparison.Ordinal)
                && !name.StartsWith("--lyra-elevation-", StringComparison.Ordinal)
                && !name.StartsWith("--lyra-backdrop-", StringComparison.Ordinal))
            .Where(name => !shipped.Contains(name))
            .Where(name => !Declares(hooks, name) && !Declares(defaults, name))
            .ToList();

        Assert.Empty(missing);
        Assert.Equal("1px", Value(defaults, "--lyra-border-width"));
        Assert.Equal("initial", Value(defaults, "--lyra-button-press-transform"));
        Assert.Equal("initial", Value(defaults, "--lyra-heading-font-family"));
        Assert.Equal("2rem", Value(defaults, "--lyra-font-size-h1"));
        Assert.Equal("rgb(0 0 0 / 55%)", Value(defaults, "--lyra-color-overlay"));
    }

    /// <summary>
    /// One ring per state, in tokens a theme can restyle: the focus ring, its danger form around an
    /// invalid field and its inset form where an outer ring would be clipped. No rule writes a ring of
    /// its own, and a theme that draws its own ring draws all three.
    /// </summary>
    [Fact]
    public void FocusRings_AreThreeTokensThatEveryThemeRingSetsTogether()
    {
        var defaults = ShapeDefaults();
        Assert.StartsWith("0 0 0 0.2rem color-mix(in srgb, var(--lyra-color-accent)", Value(defaults, "--lyra-focus-ring"), StringComparison.Ordinal);
        Assert.StartsWith("0 0 0 0.2rem color-mix(in srgb, var(--lyra-color-danger)", Value(defaults, "--lyra-focus-ring-danger"), StringComparison.Ordinal);
        Assert.StartsWith("inset 0 0 0 0.2rem", Value(defaults, "--lyra-focus-ring-inset"), StringComparison.Ordinal);

        var handWritten = Rules()
            .Where(rule => rule.Selector.Contains(":focus", StringComparison.Ordinal))
            .Where(rule => Regex.IsMatch(rule.Body, @"inset var\(--lyra-focus-ring\)|0 0 0 0\.2rem|outline:\s*2px solid var\(--lyra-color-accent\)"))
            .Select(rule => rule.Selector)
            .ToList();
        Assert.Empty(handWritten);
        Assert.Contains("var(--lyra-focus-ring-danger)", Body(".lyra-input[aria-invalid=\"true\"]:focus-visible"), StringComparison.Ordinal);
        Assert.Contains("var(--lyra-focus-ring-danger)", Body(".lyra-password--invalid:focus-within"), StringComparison.Ordinal);
        Assert.Contains("var(--lyra-focus-ring-inset)", Body(".lyra-password__toggle:focus-visible"), StringComparison.Ordinal);

        Assert.All(LyraThemePresets.All.Where(preset => preset.Shape.ContainsKey("--lyra-focus-ring")), preset =>
        {
            Assert.True(preset.Shape.ContainsKey("--lyra-focus-ring-danger"), preset.Name);
            Assert.True(preset.Shape.ContainsKey("--lyra-focus-ring-inset"), preset.Name);
        });
    }

    /// <summary>Every control named by the plan takes the shared ring, the button-like ones beside their relief.</summary>
    [Theory]
    [InlineData(".lyra-pager__button")]
    [InlineData(".lyra-steps__button")]
    [InlineData(".lyra-stack-scroll__button")]
    [InlineData(".lyra-tabs__tab")]
    [InlineData(".lyra-tabs__scroll")]
    [InlineData(".lyra-tree__toggle")]
    [InlineData(".lyra-tree__select")]
    [InlineData(".lyra-fieldset__summary")]
    [InlineData(".lyra-notification__dismiss")]
    [InlineData(".lyra-notification__more")]
    [InlineData(".lyra-multi-select-compact__clear")]
    [InlineData(".lyra-toggle-button")]
    [InlineData(".lyra-split-button__main")]
    [InlineData(".lyra-split-button__toggle")]
    public void Controls_TakeTheSharedFocusRing(string control)
    {
        var ring = Rules().Where(rule => rule.Selector.Contains(":focus-visible", StringComparison.Ordinal)
                && Regex.IsMatch(rule.Selector, Regex.Escape(control) + @"[,)\s:]"))
            .Select(rule => rule.Body)
            .FirstOrDefault(body => body.Contains("var(--lyra-focus-ring)", StringComparison.Ordinal));

        Assert.True(ring is not null, $"{control} has no focus ring.");
        Assert.Contains("outline: none", ring, StringComparison.Ordinal);
    }

    /// <summary>
    /// The layers are one scale of tokens: no surface writes a layer number of its own, and the
    /// connection overlay, which says nothing under it can be acted on, stands above windows and
    /// tooltips, themselves above dialogs.
    /// </summary>
    [Fact]
    public void Layers_AreOneScaleWithTheConnectionOverlayOnTop()
    {
        var root = Body(":root");
        int Layer(string name) => int.Parse(Value(root, name), CultureInfo.InvariantCulture);

        Assert.True(Layer("--lyra-z-blocking") > Layer("--lyra-z-tooltip"));
        Assert.True(Layer("--lyra-z-tooltip") > Layer("--lyra-z-window"));
        Assert.True(Layer("--lyra-z-window") > Layer("--lyra-z-toast"));
        Assert.True(Layer("--lyra-z-toast") > Layer("--lyra-z-overlay"));
        Assert.True(Layer("--lyra-z-overlay") > Layer("--lyra-z-popover"));
        Assert.Equal("var(--lyra-z-blocking)", Value(Body(".lyra-connection-overlay"), "z-index"));
        Assert.Equal("var(--lyra-z-window)", Value(BodyWith(".lyra-window-layer", "z-index"), "z-index"));
        Assert.Equal("var(--lyra-z-tooltip)", Value(Body(".lyra-title-tooltip"), "z-index"));
        Assert.Equal("var(--lyra-z-overlay)", Value(Body(".lyra-overlay"), "z-index"));

        // A literal of two digits or more is a layer written by hand; 1 to 4 order the parts of one component.
        var literals = Rules().Where(rule => Regex.IsMatch(rule.Body, @"z-index:\s*\d{2,}")).Select(rule => rule.Selector).ToList();
        Assert.Empty(literals);
    }

    /// <summary>
    /// The owner's rule: no accent bar on one edge. A rule on the start edge is a structural hairline of
    /// the border width, or none; no inset shadow is offset sideways to draw one.
    /// </summary>
    [Fact]
    public void NoRule_DrawsASideBar()
    {
        var edges = Rules()
            .SelectMany(rule => Regex.Matches(rule.Body, @"border-(?:inline-start|inline-end|left|right)\s*:\s*(?<value>[^;]+)").Select(match => (rule.Selector, Value: match.Groups["value"].Value.Trim())))
            .Where(edge => !edge.Value.StartsWith('0') && !edge.Value.StartsWith("var(--lyra-border-width", StringComparison.Ordinal))
            .Select(edge => $"{edge.Selector}: {edge.Value}")
            .ToList();
        var insetBars = Rules()
            .Where(rule => Regex.IsMatch(rule.Body, @"inset\s+-?(?!0[\s)])[0-9.]+(?:rem|px|em)\s+0\s+0"))
            .Select(rule => rule.Selector)
            .ToList();

        Assert.Empty(edges);
        Assert.Empty(insetBars);
        Assert.Contains("font-weight: 600", Body(".lyra-log-viewer__line--current"), StringComparison.Ordinal);
        Assert.Contains("background", Body(".lyra-rich-text blockquote"), StringComparison.Ordinal);
    }

    /// <summary>Selected, pressed and current take one fill everywhere: the accent fill and its ink.</summary>
    [Theory]
    [InlineData(".lyra-select-bar__item--selected")]
    [InlineData(".lyra-toggle-button--pressed")]
    [InlineData(".lyra-steps__item--selected .lyra-steps__number")]
    [InlineData(".lyra-pager__button[aria-current=\"page\"]")]
    public void SelectedStates_TakeTheAccentFillAndItsInk(string selector)
    {
        var body = Body(selector);
        Assert.Equal("var(--lyra-color-accent-fill)", Value(body, "background"));
        Assert.Equal("var(--lyra-color-on-accent-fill)", Value(body, "color"));
    }

    [Fact]
    public void TranslucentFloatingLayers_FallBackToTheOpaqueSurfaceWithoutBackdropFilter()
    {
        Assert.Matches(
            @"@supports not \(\(backdrop-filter: blur\(1px\)\) or \(-webkit-backdrop-filter: blur\(1px\)\)\) \{\s*\* \{ --lyra-overlay-background: var\(--lyra-color-surface\); \}",
            Uncommented(Css));
    }

    [Theory]
    [InlineData(".lyra-notification")]
    [InlineData(".lyra-menu")]
    [InlineData(".lyra-popover__panel")]
    [InlineData(".lyra-data-grid__popover-panel")]
    [InlineData(".lyra-combo__list")]
    [InlineData(".lyra-autocomplete__results")]
    [InlineData(".lyra-multi-select-compact__panel")]
    [InlineData(".lyra-mindmap__menu")]
    public void FloatingSurfaces_ReadTheOverlayLayerWithTheirPreviousSurfaceAsFallback(string selector)
    {
        var body = Rules().First(rule => rule.Selector == selector && rule.Body.Contains("background", StringComparison.Ordinal)).Body;
        Assert.Equal("var(--lyra-overlay-background, var(--lyra-color-surface))", Value(body, "background"));
        Assert.Equal("var(--lyra-overlay-filter, none)", Value(body, "backdrop-filter"));
        Assert.Contains("var(--lyra-card-border-color, var(--lyra-color-border))", Value(body, "border"), StringComparison.Ordinal);
    }

    [Fact]
    public void Dialog_KeepsNoBackdropFilterSoFixedDescendantsKeepTheViewport()
    {
        Assert.DoesNotContain("backdrop-filter", Body(".lyra-dialog"), StringComparison.Ordinal);
    }

    [Fact]
    public void IconDisc_IsAGreyDiscOfThePalette()
    {
        var disc = Body(".lyra-disc");
        Assert.Equal("var(--lyra-color-neutral-fill)", Value(disc, "background"));
        Assert.Equal("var(--lyra-radius-circle)", Value(disc, "border-radius"));
        Assert.Equal(Value(disc, "block-size"), Value(disc, "inline-size"));
    }

    // ---- T16: the small radius ----

    [Theory]
    [InlineData(".lyra-checkbox-nullable__indicator")]
    public void Checkboxes_TakeTheThemesSmallRadius(string selector)
    {
        Assert.Equal("var(--lyra-radius-sm)", Value(Body(selector), "border-radius"));
        // The half radius used to stand in for the small one in a dozen rules: the token is always declared.
        Assert.DoesNotContain("var(--lyra-radius) / 2", Css, StringComparison.Ordinal);
    }

    [Fact]
    public void Badges_ArePillsByDefault_TheThemesSmallRadiusWithRounded_NoneWithSquare()
    {
        // Recette R-3: the pill is the base rule of the badge, Rounded gives back the small radius of the
        // theme, Square drops it; the shape never touches the colours or the border.
        Assert.Equal("var(--lyra-radius-pill)", Value(Body(".lyra-badge"), "border-radius"));
        Assert.Equal("var(--lyra-radius-sm)", Value(Body(".lyra-badge--rounded"), "border-radius"));
        Assert.Equal("0", Value(Body(".lyra-badge--square"), "border-radius"));
        Assert.Equal("border-radius: var(--lyra-radius-sm);", Body(".lyra-badge--rounded").Trim());
        Assert.Equal("border-radius: 0;", Body(".lyra-badge--square").Trim());
        Assert.DoesNotContain("var(--lyra-radius) / 2", Css, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LyraBadgeShape.Pill, "lyra-badge--rounded", false)]
    [InlineData(LyraBadgeShape.Pill, "lyra-badge--square", false)]
    [InlineData(LyraBadgeShape.Rounded, "lyra-badge--rounded", true)]
    [InlineData(LyraBadgeShape.Square, "lyra-badge--square", true)]
    public void Badge_RendersAShapeClassOnlyForTheTwoNonPillShapes(LyraBadgeShape shape, string cssClass, bool expected)
    {
        var badge = Render<LyraBadge>(parameters => parameters.Add(p => p.Shape, shape).AddChildContent("3"));
        Assert.Equal(expected, badge.Find(".lyra-badge").ClassList.Contains(cssClass));
    }

    [Fact]
    public void Badge_DefaultsToThePillAndKeepsItsTextInATrimmableBox()
    {
        var badge = Render<LyraBadge>(parameters => parameters.AddChildContent("9+"));
        var root = badge.Find(".lyra-badge");
        Assert.DoesNotContain("lyra-badge--rounded", root.ClassList);
        Assert.DoesNotContain("lyra-badge--square", root.ClassList);
        Assert.Equal("9+", badge.Find(".lyra-badge > .lyra-badge__text").TextContent);
        // The trim is declared only where the browser knows it; the centring without it is unchanged.
        Assert.Contains("@supports (text-box: trim-both cap alphabetic) {\n    .lyra-badge__text { text-box: trim-both cap alphabetic; }\n}", Css, StringComparison.Ordinal);
        Assert.Contains("lining-nums tabular-nums", Value(Body(".lyra-badge"), "font-variant-numeric"), StringComparison.Ordinal);
    }

    [Fact]
    public void NotificationRegion_GivesEveryCardTheWidthOfTheStack()
    {
        // G-D23-09: a short and a long message in one stack were drawn 16.25rem and 22.5rem wide, each card
        // keeping the width of its own length class. The region takes the width of its longest message and
        // every card in it fills that width, aligned or grouped, wherever the stack is anchored.
        Assert.Equal("stretch", Value(BodyWith(".lyra-notification-region", "justify-items"), "justify-items"));
        Assert.Equal("auto", Value(Body(".lyra-notification-region .lyra-notification"), "inline-size"));
        Assert.DoesNotContain(Rules(), rule =>
            rule.Selector.Contains(".lyra-notification-region", StringComparison.Ordinal)
            && Regex.IsMatch(rule.Body, @"justify-items:\s*(start|end)\b"));

        // A card laid by hand, outside a region, keeps its own width: the long class stays.
        Assert.Equal("22.5rem", Value(Body(".lyra-notification--long"), "inline-size"));
    }

    /// <summary>
    /// The sideways overflow at 390 px that the Languages probe found under the themes in tracked capitals
    /// (Néon, Ardoise, Rétro, Octet) in German, Finnish, Greek and Hungarian: a label kept on one line with an
    /// ellipsis still gave its grid track its whole length, so one long entry widened every link of the menu
    /// past the window. The menu tracks are as wide as their frame, and the label is cut instead.
    /// </summary>
    [Theory]
    [InlineData(".lyra-panel-menu")]
    [InlineData(".lyra-panel-menu__group")]
    public void PanelMenu_TracksAreAsWideAsTheirFrame_SoALongLabelIsCutAndDoesNotWidenThePage(string selector)
    {
        Assert.Equal("minmax(0, 1fr)", Value(Body(selector), "grid-template-columns"));
    }

    [Fact]
    public void FactTile_NarrowRow_KeepsAGapThatFollowsTheDensity()
    {
        // The Density probe found the two-level rows of a narrow tile as tall in compact as in spacious: the
        // narrow rule dropped the row's own height and left no gap, so nothing in the row followed the density.
        var narrow = Rules().Last(rule => rule.Selector == ".lyra-fact-tile__row").Body;
        Assert.Equal("var(--lyra-field-gap)", Value(narrow, "row-gap"));
    }

    [Fact]
    public void FactTile_NarrowRow_IsAWrappingFlexLine_SoTheValueGoesDownOnlyWhenItDoesNotFitBesideTheLabel()
    {
        // The narrow tile (container query) decides row by row: icon, label and value are the items of a
        // wrapping flex line. The break uses the hypothetical sizes, so the label may not exceed the room beside
        // the icon and the value may not exceed the line, or a long label would push itself and its value down.
        var row = Rules().Last(rule => rule.Selector == ".lyra-fact-tile__row").Body;
        Assert.Equal("flex", Value(row, "display"));
        Assert.Equal("wrap", Value(row, "flex-wrap"));

        var icon = Rules().Last(rule => rule.Selector == ".lyra-fact-tile__icon").Body;
        Assert.Equal("none", Value(icon, "flex"));

        var label = Rules().Last(rule => rule.Selector == ".lyra-fact-tile__label").Body;
        Assert.Equal("0 1 auto", Value(label, "flex"));
        Assert.Contains("100%", Value(label, "max-inline-size"), StringComparison.Ordinal);
        Assert.Contains("--lyra-fact-tile-icon-width", Value(label, "max-inline-size"), StringComparison.Ordinal);

        var value = Rules().Last(rule => rule.Selector == ".lyra-fact-tile__value").Body;
        Assert.Equal("1 1 auto", Value(value, "flex"));
        Assert.Equal("100%", Value(value, "max-inline-size"));
        Assert.Equal("end", Value(value, "text-align"));

        // The wide mode keeps its shared tracks: the base row is still a subgrid of the rows block (the same
        // tracks again, declared first, where subgrid is missing).
        var baseRow = Rules().First(rule => rule.Selector == ".lyra-fact-tile__row").Body;
        Assert.Equal("grid", Value(baseRow, "display"));
        Assert.Contains("grid-template-columns: subgrid", baseRow, StringComparison.Ordinal);
    }

    // ---- helpers ----

    internal static IEnumerable<(string Selector, string Body)> Rules() =>
        Rule().Matches(Css).Select(match => (Selector: Normalise(match.Groups["selector"].Value), Body: match.Groups["body"].Value));

    /// <summary>The body of the first rule whose whole selector list is exactly <paramref name="selector"/>.</summary>
    internal static string Body(string selector)
    {
        var match = Rules().FirstOrDefault(rule => rule.Selector == selector);
        Assert.True(match.Body is not null, $"No rule for {selector.Replace("\n", " ", StringComparison.Ordinal)}.");
        return match.Body;
    }

    internal static string Value(string body, string property)
    {
        var match = Regex.Match(body, @"(?:^|;|\{)\s*" + Regex.Escape(property) + @"\s*:\s*(?<value>[^;]+)");
        Assert.True(match.Success, $"No {property} declaration in: {body.Trim()}");
        return Regex.Replace(match.Groups["value"].Value.Trim(), @"\s+", " ");
    }

    // A selector list keeps one line break after each comma, whatever its indentation inside an
    // at-rule, so a multi-line list is looked up as written.
    private static string Normalise(string selector) =>
        Regex.Replace(selector.Trim(), @"\s*\n\s*", "\n");

    /// <summary>The shape defaults declared on the root and again on every theme scope.</summary>
    internal static string ShapeDefaults() => BodyWith(":root,\n[data-lyra-theme]", "--lyra-border-width:");

    private static bool Declares(string body, string name) =>
        Regex.IsMatch(body, @"(?:^|;|\{)\s*" + Regex.Escape(name) + @"\s*:");

    internal static string BodyWith(string selector, string declaration)
    {
        var match = Rules().FirstOrDefault(rule => rule.Selector == selector && rule.Body.Contains(declaration, StringComparison.Ordinal));
        Assert.True(match.Body is not null, $"No rule for {selector} declaring {declaration}.");
        return match.Body;
    }

    internal static string Uncommented(string css) =>
        Regex.Replace(css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline).ReplaceLineEndings("\n");

    internal static string RepositoryRoot() => RepositoryRootLocator.Find();
}
