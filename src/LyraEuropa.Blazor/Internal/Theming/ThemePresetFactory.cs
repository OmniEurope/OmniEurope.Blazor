
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Turns a palette into the colour tokens of both modes, and lays a theme's shape over them.
/// </summary>
/// <remarks>
/// Colours are moved until they clear the WCAG ratios: 4.5 for body text and for text laid over a
/// filled surface, 3.0 for a fill against the page. Two kinds of colour are kept apart. A text token
/// (<c>--lyra-color-success</c>, <c>--lyra-color-accent-strong</c>) must read as text on the page
/// and on its own tint, so it may come out darker or lighter than written. A fill token
/// (<c>--lyra-color-success-fill</c>) only has to stand out from the page at 3.0, and it is the text
/// laid on it that is pushed to 4.5, so the brand colour survives. Never paint text with a fill token
/// or fill a surface with a text token. The shape of a theme (radii, borders, shadows, fonts, buttons)
/// is laid over both modes, then its dark-only shape over the dark mode.
/// </remarks>
internal static class ThemePresetFactory
{
    private const double BodyTextRatio = 4.5;
    private const double OverlaidTextRatio = 4.5;
    private const double AccentRatio = 3.0;
    private const double LightTint = 0.14;
    private const double DarkTint = 0.22;
    private const double HoverShare = 0.2;
    private const double ActiveShare = 0.34;

    /// <summary>The off-white laid over the deep warning and danger fills.</summary>
    internal const string OnDeep = "#faf7f2";

    /// <summary>The near-black laid over the bright info and success fills.</summary>
    internal const string OnBright = "#111111";

    /// <summary>The white laid over every solid badge, in both modes, by default.</summary>
    internal const string SolidBadgeInk = "#ffffff";

    /// <summary>The black of the solid badges that ask for it (<c>LyraBadgeInk.Black</c>), in both modes.</summary>
    internal const string SolidBadgeBlackInk = "#000000";

    /// <summary>Builds a palette, both modes derived.</summary>
    public static LyraThemePalette CreatePalette(PaletteDefinition palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return new LyraThemePalette(
            palette.Name,
            CatalogDescriptions.Neutral(palette.DescriptionKey),
            BuildColors(palette, LyraAppearance.Light),
            BuildColors(palette, LyraAppearance.Dark))
        {
            DescriptionKey = palette.DescriptionKey,
        };
    }

    /// <summary>
    /// Builds a theme painted with the given palette and drawn over the given backdrop, its own: the
    /// backdrop's tokens join the theme's shape, so a theme of the catalogue carries them as it always did.
    /// </summary>
    public static LyraThemePreset CreatePreset(ThemeDefinition theme, LyraThemePalette palette, LyraThemeBackdrop backdrop)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(backdrop);
        var bare = new LyraThemePreset(theme.Name, CatalogDescriptions.Neutral(theme.DescriptionKey), palette.Light, palette.Dark)
        {
            DescriptionKey = theme.DescriptionKey,
            Shape = LyraThemePreset.Merge(theme.Shape, backdrop.Shape),
            DarkShape = LyraThemePreset.Merge(theme.DarkShape, backdrop.DarkShape),
            ContrastWaiver = theme.ContrastWaiver,
            DarkOnly = theme.DarkOnly,
            Backdrop = backdrop,
        };
        return bare.With(palette);
    }

    /// <summary>
    /// The colour tokens of one mode. The order of the operations is the one of the reference mockup
    /// (<c>docs/plans/archive/PLAN-004-maquette-themes.html</c>, <c>buildTokens</c>): a divergence changes values.
    /// </summary>
    public static Dictionary<string, string> BuildColors(PaletteDefinition palette, LyraAppearance mode)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var dark = mode is LyraAppearance.Dark;
        var tint = dark ? DarkTint : LightTint;
        var accentColor = dark ? palette.DarkAccent ?? palette.Accent : palette.Accent;
        var surface = dark ? palette.DarkSurface : palette.LightSurface;
        var authoredText = dark ? palette.DarkText : palette.LightText;

        var text = PushApart(authoredText, surface, BodyTextRatio);
        var (accent, onAccent) = Fill(accentColor, surface);
        var (success, onSuccess) = Severity(palette.Success, surface, tint);
        var (danger, onDanger) = Severity(palette.Danger, surface, tint);
        var (warning, onWarning) = Severity(palette.Warning, surface, tint);
        var info = Visible(palette.Info, surface);
        var (infoText, onInfo) = Severity(palette.Info, surface, tint);
        var accentSubtle = ThemeColor.Mix(accent, surface, tint);

        // A button keeps one colour in both modes unless the palette gives dark mode an accent of its
        // own: the fill is the authored accent moved until it clears the non-text ratio on BOTH
        // surfaces, so it can be the same in light and dark (an indigo too deep for a dark page is
        // lightened once, for both). ReadableFill then keeps its label readable.
        var fills = BuildFills(palette, accentColor, surface);
        var (accentFill, successFill, infoFill, warningFill, dangerFill) = (fills.Accent, fills.Success, fills.Info, fills.Warning, fills.Danger);

        var warningDeep = PushApart(warningFill, OnDeep, BodyTextRatio);
        var dangerDeep = PushApart(dangerFill, OnDeep, BodyTextRatio);
        var infoBright = PushApart(infoFill, OnBright, BodyTextRatio);
        var successBright = PushApart(successFill, OnBright, BodyTextRatio);

        var (surfaceMuted, surfaceHover, surfaceHighlight) = RaisedSurfaces(surface, dark);
        // The strong accent is text on the page and on its hover and highlight rows: it clears the body
        // ratio against the furthest of them, the highlight, and not only against the plain surface.
        var accentStrong = PushApart(
            PushApart(
                PushApart(dark ? ThemeColor.Lighten(accent, 0.25) : ThemeColor.Darken(accent, 0.2), surface, BodyTextRatio),
                surfaceHighlight,
                BodyTextRatio),
            accentSubtle,
            BodyTextRatio);
        var neutralFill = ThemeColor.Mix(accent, ThemeColor.Mix(text, surface, dark ? 0.12 : 0.1), 0.05);
        var mutedText = PushApart(ThemeColor.Mix(text, surface, 0.65), surfaceHover, BodyTextRatio);

        var tokens = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["--lyra-color-accent"] = accent,
            ["--lyra-color-accent-strong"] = accentStrong,
            ["--lyra-color-surface"] = surface,
            ["--lyra-color-surface-muted"] = surfaceMuted,
            ["--lyra-color-surface-hover"] = surfaceHover,
            ["--lyra-color-surface-highlight"] = surfaceHighlight,
            ["--lyra-color-border"] = ThemeColor.Mix(text, surface, 0.3),
            ["--lyra-color-text"] = text,
            // Measured against the hovered surface, the furthest from the page of the three it sits on
            // (page, muted, hovered: darker in light mode, lighter in dark mode), so the discreet text of
            // a hovered row or menu item stays readable, and on the two others with it (PLAN-004 lot 8).
            ["--lyra-color-text-muted"] = mutedText,
            ["--lyra-color-success"] = success,
            ["--lyra-color-warning"] = warning,
            ["--lyra-color-danger"] = danger,
            ["--lyra-color-info"] = infoText,
            ["--lyra-color-on-accent"] = onAccent,
            ["--lyra-color-on-success"] = onSuccess,
            ["--lyra-color-on-warning"] = onWarning,
            ["--lyra-color-on-danger"] = onDanger,
            ["--lyra-color-on-info"] = onInfo,
            ["--lyra-color-accent-subtle"] = accentSubtle,
            ["--lyra-color-success-subtle"] = ThemeColor.Mix(success, surface, tint),
            ["--lyra-color-warning-subtle"] = ThemeColor.Mix(warning, surface, tint),
            ["--lyra-color-danger-subtle"] = ThemeColor.Mix(danger, surface, tint),
            ["--lyra-color-info-subtle"] = ThemeColor.Mix(infoText, surface, tint),
            ["--lyra-color-inverse-surface"] = dark ? ThemeColor.Lighten(surface, 0.2) : ThemeColor.Mix(text, surface, 0.9),
            ["--lyra-color-on-inverse"] = dark ? text : surface,
            ["--lyra-color-warning-deep"] = warningDeep,
            ["--lyra-color-warning-deep-hover"] = AwayFrom(warningDeep, OnDeep, HoverShare),
            ["--lyra-color-warning-deep-active"] = AwayFrom(warningDeep, OnDeep, ActiveShare),
            ["--lyra-color-danger-deep"] = dangerDeep,
            ["--lyra-color-danger-deep-hover"] = AwayFrom(dangerDeep, OnDeep, HoverShare),
            ["--lyra-color-danger-deep-active"] = AwayFrom(dangerDeep, OnDeep, ActiveShare),
            ["--lyra-color-on-deep"] = OnDeep,
            ["--lyra-color-info-bright"] = infoBright,
            ["--lyra-color-info-bright-hover"] = AwayFrom(infoBright, OnBright, HoverShare),
            ["--lyra-color-info-bright-active"] = AwayFrom(infoBright, OnBright, ActiveShare),
            ["--lyra-color-success-bright"] = successBright,
            ["--lyra-color-success-bright-hover"] = AwayFrom(successBright, OnBright, HoverShare),
            ["--lyra-color-success-bright-active"] = AwayFrom(successBright, OnBright, ActiveShare),
            ["--lyra-color-on-bright"] = OnBright,
            ["--lyra-color-neutral-fill"] = neutralFill,
            ["--lyra-color-neutral-fill-hover"] = TowardWhileReadable(neutralFill, text, text, 0.1),
            ["--lyra-color-neutral-fill-active"] = TowardWhileReadable(neutralFill, text, text, 0.18),
        };

        AddElevationTokens(tokens, dark);
        AddLayerTokens(tokens, surface, dark);
        AddChartSeries(tokens, dark ? DarkSeries : LightSeries);
        AddFill(tokens, "accent", accentFill);
        AddFill(tokens, "success", successFill);
        AddFill(tokens, "info", infoFill);
        AddFill(tokens, "warning", warningFill);
        AddFill(tokens, "danger", dangerFill);
        AddSolidBadges(tokens, new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["neutral"] = mutedText,
            ["accent"] = accentFill,
            ["info"] = infoFill,
            ["success"] = successFill,
            ["warning"] = warningFill,
            ["danger"] = dangerFill,
        });
        AnsiTokenBuilder.AddTo(tokens, dark);
        // The muted text is written on the shipped card (the layer fill) and on the settings tiles laid on it too;
        // a theme that tints its cards holds it again on its own fill (LyraThemePreset.With).
        CardMutedInk.Hold(tokens);
        return tokens;
    }

    /// <summary>Elevation depends on the mode, not on the palette: a 22 % black shadow disappears on a dark page, and the top-edge highlight only exists in dark mode.</summary>
    private static void AddElevationTokens(Dictionary<string, string> tokens, bool dark)
    {
        tokens["--lyra-elevation-shadow"] = dark ? "rgb(0 0 0 / 60%)" : "rgb(0 0 0 / 22%)";
        tokens["--lyra-elevation-shadow-soft"] = dark ? "rgb(0 0 0 / 40%)" : "rgb(0 0 0 / 12%)";
        tokens["--lyra-elevation-highlight"] = dark ? "rgb(255 255 255 / 7%)" : "rgb(255 255 255 / 0%)";
    }

    /// <summary>
    /// Trial (PLAN-004 T14), kept together so that removing it is one commit: a layer drawn after the menus of a
    /// desktop system, recreated from the rendering, no code reused. In dark mode the layer is one step lighter than
    /// the page with a light hairline and a top highlight, since a shadow alone detaches nothing there.
    /// </summary>
    private static void AddLayerTokens(Dictionary<string, string> tokens, string surface, bool dark)
    {
        tokens["--lyra-layer-fill"] = dark ? ThemeColor.Lighten(surface, 0.05) : surface;
        tokens["--lyra-layer-stroke"] = dark ? "rgb(255 255 255 / 9%)" : "rgb(0 0 0 / 7%)";
        tokens["--lyra-layer-shadow"] = dark
            ? "inset 0 1px 0 rgb(255 255 255 / 5%), 0 0 2px rgb(0 0 0 / 30%), 0 4px 10px rgb(0 0 0 / 34%)"
            : "0 0 2px rgb(0 0 0 / 10%), 0 4px 10px rgb(0 0 0 / 8%)";
        tokens["--lyra-layer-shadow-deep"] = dark
            ? "inset 0 1px 0 rgb(255 255 255 / 6%), 0 0 4px rgb(0 0 0 / 34%), 0 16px 40px rgb(0 0 0 / 46%)"
            : "0 0 4px rgb(0 0 0 / 10%), 0 16px 40px rgb(0 0 0 / 16%)";
        tokens["--lyra-layer-acrylic"] = WithAlpha(dark ? ThemeColor.Lighten(surface, 0.07) : ThemeColor.Darken(surface, 0.015), dark ? 0.86 : 0.84);
    }

    /// <summary>The muted, hovered and highlighted rows of a page surface: lighter in dark mode, darker in light mode.</summary>
    private static (string Muted, string Hover, string Highlight) RaisedSurfaces(string surface, bool dark) => dark
        ? (ThemeColor.Lighten(surface, 0.06), ThemeColor.Lighten(surface, 0.12), ThemeColor.Lighten(surface, 0.16))
        : (ThemeColor.Darken(surface, 0.04), ThemeColor.Darken(surface, 0.08), ThemeColor.Darken(surface, 0.1));

    private readonly struct Fills(string accent, string success, string info, string warning, string danger)
    {
        public string Accent { get; } = accent;
        public string Success { get; } = success;
        public string Info { get; } = info;
        public string Warning { get; } = warning;
        public string Danger { get; } = danger;
    }

    /// <summary>The fill of each tone: the authored colour moved until it stands out from the surface, then made readable.</summary>
    private static Fills BuildFills(PaletteDefinition palette, string accentColor, string surface)
    {
        var ownDarkAccent = palette.DarkAccent is not null
            && !string.Equals(palette.DarkAccent, palette.Accent, StringComparison.OrdinalIgnoreCase);
        var accentFill = ReadableFill(ownDarkAccent
            ? Visible(accentColor, surface)
            : Visible(Visible(palette.Accent, palette.LightSurface), palette.DarkSurface));
        return new Fills(
            accentFill,
            ReadableFill(Visible(palette.Success, surface)),
            ReadableFill(Visible(palette.Info, surface)),
            ReadableFill(Visible(palette.Warning, surface)),
            ReadableFill(Visible(palette.Danger, surface)));
    }

    /// <summary>
    /// The fills and the ink of the solid badge of each tone. White is the ink of every tone in both modes
    /// by default (owner decision of 2026-10-23, after a single ink per mode): <c>--lyra-badge-solid-ink-X</c>
    /// on <c>--lyra-badge-solid-fill-X</c>, the brand colour of the tone deepened just far enough for white
    /// to read on it at 4.5. A badge that asks for black letters (<c>LyraBadgeInk.Black</c>) reads
    /// <c>--lyra-badge-solid-black-fill-X</c>, the same colour lightened just far enough for black. They
    /// are tokens of the badge alone: the buttons, alerts and notification marks keep their own fills and
    /// inks.
    /// </summary>
    private static void AddSolidBadges(Dictionary<string, string> tokens, IReadOnlyDictionary<string, string> toneColors)
    {
        const string ink = SolidBadgeInk;
        foreach (var (tone, color) in toneColors)
        {
            tokens[$"--lyra-badge-solid-fill-{tone}"] = Settle(color, ink, OverlaidTextRatio);
            tokens[$"--lyra-badge-solid-ink-{tone}"] = ink;
            tokens[$"--lyra-badge-solid-black-fill-{tone}"] = Settle(color, SolidBadgeBlackInk, OverlaidTextRatio);
        }
    }

    /// <summary>
    /// Moves a colour away from a reference in small steps and stops at the first one that clears the
    /// ratio, so the brand colour is bent no further than the ratio requires (the coarse steps of
    /// <see cref="PushApart"/> overshoot, which matters for the grey neutral badge, held between the ratio
    /// of its ink and the ratio of the surface it stands on).
    /// </summary>
    private static string Settle(string color, string reference, double ratio)
    {
        var target = ThemeColor.Luminance(reference) > 0.35 ? "#000000" : "#ffffff";
        var candidate = color;
        // Ends: the reference is a mode ink (near-black or white), the target its opposite pole, 18:1 or more
        // away from it, so each 1% step gains contrast until the ratio is met far before the pole.
        while (ThemeColor.Contrast(candidate, reference) < ratio)
        {
            candidate = ThemeColor.Mix(target, candidate, 0.01);
        }

        return candidate;
    }

    /// <summary>
    /// The eight series of a chart on a light page: blue, yellow, red, green, violet, teal, pink, slate. Fixed in every
    /// theme and palette, so that the first ones are always clearly apart, whatever the accent (decision of the owner,
    /// 2026-11-01: colours that differ, adjusted by eye, no contrast threshold).
    /// </summary>
    private static readonly string[] LightSeries =
        ["#1565c0", "#f2b705", "#d32f2f", "#2e9e4f", "#8e24aa", "#00897b", "#e0218a", "#5f6b7a"];

    /// <summary>The same eight series on a dark page.</summary>
    private static readonly string[] DarkSeries =
        ["#64a8ff", "#ffd54a", "#ff6b6b", "#5fd38a", "#c77dff", "#4dd0c4", "#ff6fc1", "#9aa7b5"];

    /// <summary>The chart series tokens, numbered from 0.</summary>
    private static void AddChartSeries(Dictionary<string, string> tokens, string[] series)
    {
        for (var index = 0; index < series.Length; index++)
        {
            tokens[$"--lyra-chart-color-{index}"] = series[index];
        }
    }

    /// <summary>
    /// A fill, its text and its two states. Hover and press move the fill away from the colour of its
    /// text, so the contrast can only rise and the change is visible on any hue.
    /// </summary>
    private static void AddFill(Dictionary<string, string> tokens, string name, string fill)
    {
        var ink = PushApart(ThemeColor.ReadableOn(fill), fill, OverlaidTextRatio);
        tokens[$"--lyra-color-{name}-fill"] = fill;
        tokens[$"--lyra-color-{name}-fill-hover"] = AwayFrom(fill, ink, HoverShare);
        tokens[$"--lyra-color-{name}-fill-active"] = AwayFrom(fill, ink, ActiveShare);
        tokens[$"--lyra-color-on-{name}-fill"] = ink;
    }

    /// <summary>A fill on which neither white nor black would reach 4.5 is pushed away from the better of the two.</summary>
    private static string ReadableFill(string fill) => PushApart(fill, ThemeColor.ReadableOn(fill), OverlaidTextRatio);

    private static string AwayFrom(string fill, string ink, double amount) =>
        ThemeColor.Mix(ThemeColor.Luminance(ink) > 0.35 ? "#000000" : "#ffffff", fill, amount);

    /// <summary>Moves a colour towards another while a text colour still reads on it at 4.5.</summary>
    private static string TowardWhileReadable(string baseColor, string toward, string ink, double amount)
    {
        for (var share = amount; share > 0.001; share -= 0.02)
        {
            var candidate = ThemeColor.Mix(toward, baseColor, share);
            if (ThemeColor.Contrast(ink, candidate) >= OverlaidTextRatio)
            {
                return candidate;
            }
        }

        return baseColor;
    }

    private static string WithAlpha(string hex, double alpha)
    {
        var (r, g, b) = ThemeColor.Parse(hex);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"rgb({r} {g} {b} / {Math.Round(alpha * 100)}%)");
    }

    /// <summary>
    /// A filled surface and the text that sits on it. Both candidate text colours are tried, the
    /// fill being moved away from each until the pair is readable; the candidate that keeps the
    /// fill most visible against the page wins, so the brand colour is bent no further than the
    /// ratios require.
    /// </summary>
    private static (string Fill, string Over) Fill(string color, string surface)
    {
        var start = Visible(color, surface);
        var best = ("#000000", start, 0d);
        foreach (var over in new[] { "#ffffff", "#111111" })
        {
            var candidate = PushApart(start, over, OverlaidTextRatio);
            var visibility = ThemeColor.Contrast(candidate, surface);
            if (visibility > best.Item3)
            {
                best = (over, candidate, visibility);
            }
        }

        return (best.Item2, best.Item1);
    }

    /// <summary>
    /// A severity colour written as text. It keeps moving away from the surface until it reads on the
    /// page and on its own tint; the text laid over it is picked again at the end.
    /// </summary>
    private static (string Fill, string Over) Severity(string color, string surface, double tint)
    {
        var (fill, _) = Fill(color, surface);
        var target = ThemeColor.Luminance(surface) > 0.35 ? "#000000" : "#ffffff";
        for (var step = 0; step < 40 && !ReadsAsText(fill, surface, tint); step++)
        {
            fill = ThemeColor.Mix(target, fill, 0.05);
        }

        return (fill, ThemeColor.ReadableOn(fill));
    }

    private static bool ReadsAsText(string color, string surface, double tint) =>
        ThemeColor.Contrast(color, surface) >= BodyTextRatio
        && ThemeColor.Contrast(color, ThemeColor.Mix(color, surface, tint)) >= BodyTextRatio;

    /// <summary>Moves a colour away from the surface until it clears the large-element ratio.</summary>
    private static string Visible(string color, string surface) => PushApart(color, surface, AccentRatio);

    /// <summary>
    /// Walks a colour away from a reference until the two clear the given ratio, towards whichever
    /// pole the reference is not at. Stops when the ratio is met or the colour reaches the pole.
    /// </summary>
    internal static string PushApart(string color, string reference, double ratio)
    {
        var target = ThemeColor.Luminance(reference) > 0.35 ? "#000000" : "#ffffff";
        var candidate = color;
        for (var step = 0; step < 40 && ThemeColor.Contrast(candidate, reference) < ratio; step++)
        {
            candidate = ThemeColor.Mix(target, candidate, 0.05);
        }

        return candidate;
    }
}
