namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The themes of the library, drawn for this project. A theme decides the shape only: radii,
/// borders, shadows, fonts and the way buttons are drawn and pressed. The first ten take the values of
/// the reference mockup (<c>docs/plans/archive/PLAN-004-maquette-themes.html</c>, constant <c>THEMES</c>); Relief,
/// Givre, Aplat and Épure recreate four interface styles (neumorphism, glassmorphism, flat design and
/// minimalism) from our own tokens, Trou noir is a black page lit by its accent alone in dark mode, the same disc drawn in ink on a light page in light mode. Relief, Givre and Aplat declare a <see cref="ThemeDefinition.ContrastWaiver"/>:
/// their style wins over the contrast thresholds (owner decision of 2026-09-28), Épure keeps them.
/// </summary>
/// <remarks>
/// A shape writes no colour of its own: a coloured shadow or border is drawn from a colour token, so it
/// follows any palette. Only neutral black and white (<c>rgb(0 0 0 / x%)</c>, <c>rgb(255 255 255 / x%)</c>)
/// are literal: the shadows and Trou noir's page, the palette surface mixed with black in dark mode and with white in light mode. Fonts come from <see cref="FontCatalog"/>: system stacks and four web fonts the package serves itself.
/// </remarks>
internal static class ThemeCatalog
{
    private const string Sans = FontCatalog.Sans;
    private const string Serif = FontCatalog.Serif;
    private const string Rounded = FontCatalog.Rounded;
    private const string Technical = FontCatalog.Technical;
    private const string Geometric = FontCatalog.Geometric;
    private const string Soft = FontCatalog.Soft;
    private const string Transitional = FontCatalog.Transitional;
    private const string Screen = FontCatalog.Screen;
    private const string Console = FontCatalog.Console;
    private const string Humanist = FontCatalog.Humanist;
    private const string NoShadow = "0 0 #0000";

    // One radius everywhere for Essentiel, the button's: small, medium, large, cards, alerts and floating
    // surfaces are all 2.5 px. Chosen smaller than the 4 px of the reference production on purpose.
    private const string DefaultRadius = "0.15625rem";

    public static IReadOnlyList<ThemeDefinition> All { get; } =
    [
        new("Essentiel", "ThemeDescriptionEssentiel", "Essentiel",
            Shape(
                ("--lyra-radius", DefaultRadius), ("--lyra-radius-sm", DefaultRadius), ("--lyra-radius-lg", DefaultRadius),
                ("--lyra-button-radius", DefaultRadius),
                // Button elevation reads two mode tokens: a denser black shadow in dark mode, where
                // 22 % no longer shows, and a light top-edge highlight that only exists there.
                ("--lyra-button-shadow", "inset 0 1px 0 var(--lyra-elevation-highlight), 0 0.0625rem 0.125rem var(--lyra-elevation-shadow)"),
                // Trial (PLAN-004 T14), removable as a block: the layer of cards, tiles, alerts,
                // notifications, dialogs and menus.
                ("--lyra-card-radius", DefaultRadius), ("--lyra-alert-radius", DefaultRadius),
                ("--lyra-card-background", "var(--lyra-layer-fill)"),
                ("--lyra-card-border-color", "var(--lyra-layer-stroke)"),
                ("--lyra-card-shadow", "var(--lyra-layer-shadow)"),
                ("--lyra-overlay-background", "var(--lyra-layer-acrylic)"),
                ("--lyra-overlay-filter", "blur(28px) saturate(1.3)"),
                ("--lyra-overlay-shadow", "var(--lyra-layer-shadow-deep)"),
                ("--lyra-button-font-weight", "500"), ("--lyra-heading-font-weight", "600"),
                ("--lyra-font-family", Sans)),
            Shape()),

        new("Ardoise", "ThemeDescriptionArdoise", "Océan",
            Shape(
                // Press: no movement, the button sinks like a flat key.
                ("--lyra-button-press-transform", "none"), ("--lyra-button-press-shadow", "inset 0 0.125rem 0.25rem rgb(0 0 0 / 30%)"),
                ("--lyra-radius", "0"), ("--lyra-radius-sm", "0"), ("--lyra-radius-lg", "0"),
                ("--lyra-button-radius", "0"), ("--lyra-card-radius", "0"), ("--lyra-alert-radius", "0"),
                ("--lyra-button-text-transform", "uppercase"), ("--lyra-button-letter-spacing", "0.06em"),
                ("--lyra-button-font-weight", "600"),
                ("--lyra-heading-text-transform", "uppercase"), ("--lyra-heading-letter-spacing", "0.05em"),
                ("--lyra-card-shadow", NoShadow), ("--lyra-button-shadow", NoShadow), ("--lyra-alert-shadow", NoShadow),
                // The rule stays legible over the tint of the backdrop (the contrast checks measure it on every stop).
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 40%, var(--lyra-color-surface))"),
                ("--lyra-font-family", Sans)),
            Shape(
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 36%, var(--lyra-color-surface))")),
            DefaultBackdrop: "Quadrillage"),

        new("Galet", "ThemeDescriptionGalet", "Forêt",
            Shape(
                // Press: the pebble squashes a little under the finger.
                ("--lyra-button-press-transform", "scale(0.95)"),
                ("--lyra-radius", "0.875rem"), ("--lyra-radius-sm", "0.625rem"), ("--lyra-radius-lg", "1.5rem"),
                ("--lyra-button-radius", "999px"), ("--lyra-card-radius", "1.5rem"), ("--lyra-alert-radius", "1.125rem"),
                ("--lyra-card-border-width", "0"),
                ("--lyra-card-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-text) 7%, transparent), 0 0.75rem 2rem rgb(0 0 0 / 12%)"),
                // A pebble: shaded underneath, resting on a soft diffuse shadow.
                ("--lyra-button-shadow", "inset 0 -0.125rem 0 rgb(0 0 0 / 10%), 0 0.125rem 0.5rem rgb(0 0 0 / 14%)"),
                ("--lyra-button-font-weight", "600"),
                // The rule stays legible over the tint of the backdrop (the contrast checks measure it on every stop).
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 40%, var(--lyra-color-surface))"),
                ("--lyra-font-family", Rounded), ("--lyra-heading-font-weight", "700")),
            Shape(
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 36%, var(--lyra-color-surface))"),
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-text) 5%, var(--lyra-color-surface))"),
                ("--lyra-card-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-text) 12%, transparent), 0 0.5rem 1.5rem rgb(0 0 0 / 45%)")),
            DefaultBackdrop: "Ricochets"),

        new("Halo", "ThemeDescriptionHalo", "Lavande",
            Shape(
                // Press: the halo tightens under the button, which shrinks a touch.
                ("--lyra-button-press-transform", "scale(0.97)"), ("--lyra-button-press-shadow", "0 0.0625rem 0.25rem color-mix(in srgb, var(--lyra-color-accent) 55%, transparent)"),
                ("--lyra-radius", "1rem"), ("--lyra-radius-sm", "0.625rem"), ("--lyra-radius-lg", "1.5rem"),
                ("--lyra-button-radius", "999px"), ("--lyra-card-radius", "1.25rem"), ("--lyra-alert-radius", "1rem"),
                ("--lyra-button-shadow", "0 0.25rem 0.75rem color-mix(in srgb, var(--lyra-color-accent) 35%, transparent)"),
                ("--lyra-card-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-accent) 20%, transparent), 0 0.75rem 2.25rem color-mix(in srgb, var(--lyra-color-accent) 28%, transparent)"),
                // The field outline clears the non-text ratio over the bokeh of every palette.
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-accent) 60%, var(--lyra-color-surface))"),
                ("--lyra-button-font-weight", "500"), ("--lyra-heading-font-weight", "600"),
                ("--lyra-font-family", Sans)),
            Shape(
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-accent) 7%, var(--lyra-color-surface))"),
                ("--lyra-card-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-accent) 24%, transparent), 0 0.75rem 2rem color-mix(in srgb, var(--lyra-color-accent) 20%, transparent)"),
                ("--lyra-button-shadow", "0 0.25rem 1rem color-mix(in srgb, var(--lyra-color-accent) 45%, transparent)"),
                // At night the bokeh lights the page: the lit accent outlines the fields.
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-accent-strong) 62%, var(--lyra-color-surface))")),
            DefaultBackdrop: "Bokeh"),

        new("Néon", "ThemeDescriptionNeon", "Électrique",
            Shape(
                // Press: no movement, the glow flares up.
                ("--lyra-button-press-transform", "none"), ("--lyra-button-press-shadow", "0 0 0.25rem var(--lyra-color-accent), 0 0 1.75rem color-mix(in srgb, var(--lyra-color-accent) 85%, transparent)"),
                ("--lyra-radius", "0.375rem"), ("--lyra-button-radius", "0.375rem"), ("--lyra-card-radius", "0.5rem"), ("--lyra-alert-radius", "0.375rem"),
                // On a light page a wide glow smears: the tube is tight there, and flares at night (below).
                ("--lyra-button-shadow", "0 0 0.5rem color-mix(in srgb, var(--lyra-color-accent) 40%, transparent)"),
                ("--lyra-card-shadow", "0 0 1rem color-mix(in srgb, var(--lyra-color-accent) 16%, transparent)"),
                // The tube outlines a field at the non-text ratio over the tinted backdrop, in every palette.
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-accent) 58%, var(--lyra-color-surface))"),
                ("--lyra-button-text-transform", "uppercase"), ("--lyra-button-letter-spacing", "0.1em"),
                ("--lyra-heading-letter-spacing", "0.08em"), ("--lyra-heading-text-transform", "uppercase"),
                ("--lyra-font-family", Technical)),
            Shape(
                ("--lyra-button-shadow", "0 0 0.9rem color-mix(in srgb, var(--lyra-color-accent) 60%, transparent)"),
                ("--lyra-card-shadow", "0 0 1.5rem color-mix(in srgb, var(--lyra-color-accent) 22%, transparent)"),
                // A deep accent (Encre) cannot outline a field at night: the lit accent does.
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-accent-strong) 55%, var(--lyra-color-surface))")),
            DefaultBackdrop: "Horizon"),

        new("Papier", "ThemeDescriptionPapier", "Or ancien",
            Shape(
                // Press: a stamp, the rule doubles and the button slides one pixel diagonally.
                ("--lyra-button-press-transform", "translate(1px, 1px)"), ("--lyra-button-press-shadow", "inset 0 0 0 1px var(--lyra-color-text)"),
                ("--lyra-radius", "0"), ("--lyra-radius-sm", "0"), ("--lyra-radius-lg", "0"),
                ("--lyra-button-radius", "0"), ("--lyra-card-radius", "0"), ("--lyra-alert-radius", "0"),
                ("--lyra-border-width", "2px"), ("--lyra-button-border-width", "2px"),
                ("--lyra-button-border-color", "var(--lyra-color-text)"),
                ("--lyra-color-border", "var(--lyra-color-text)"),
                ("--lyra-card-shadow", NoShadow), ("--lyra-button-shadow", NoShadow), ("--lyra-alert-shadow", NoShadow),
                ("--lyra-button-font-weight", "700"),
                ("--lyra-font-family", Serif), ("--lyra-heading-font-family", Serif)),
            Shape(
                // A 2 px rule in the full text colour is garish on a near-black page.
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-text) 4%, var(--lyra-color-surface))"),
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 58%, var(--lyra-color-surface))"),
                ("--lyra-button-border-color", "color-mix(in srgb, var(--lyra-color-text) 58%, var(--lyra-color-surface))")),
            DefaultBackdrop: "Aquarelle"),

        new("Rétro", "ThemeDescriptionRetro", "Braise",
            Shape(
                // Press: the button drops into its shadow, which disappears.
                ("--lyra-button-press-transform", "translate(0.25rem, 0.25rem)"), ("--lyra-button-press-shadow", "0 0 0 2px var(--lyra-color-surface)"),
                ("--lyra-radius", "0.25rem"), ("--lyra-button-radius", "0.25rem"), ("--lyra-card-radius", "0.25rem"), ("--lyra-alert-radius", "0.25rem"),
                // A filled alert is a block of the same family: the hard offset shadow, no blur.
                ("--lyra-alert-shadow", "0.25rem 0.25rem 0 var(--lyra-color-text)"),
                ("--lyra-border-width", "2px"), ("--lyra-button-border-width", "2px"),
                ("--lyra-button-border-color", "var(--lyra-color-text)"),
                ("--lyra-color-border", "var(--lyra-color-text)"),
                // A surface-coloured ring comes before the offset shadow: without it, a button filled
                // with the text colour and its shadow of the same colour read as one block.
                ("--lyra-button-shadow", "0 0 0 2px var(--lyra-color-surface), 0.25rem 0.25rem 0 var(--lyra-color-text)"),
                ("--lyra-card-shadow", "0 0 0 2px var(--lyra-color-surface), 0.375rem 0.375rem 0 var(--lyra-color-text)"),
                ("--lyra-button-text-transform", "uppercase"), ("--lyra-button-font-weight", "800"),
                ("--lyra-font-family", Geometric), ("--lyra-heading-font-weight", "800")),
            Shape(),
            DefaultBackdrop: "Rayons"),

        new("Octet", "ThemeDescriptionOctet", "Mono",
            Shape(
                // Press: the console key drops one step and takes a pixel shadow on top.
                ("--lyra-button-press-transform", "translateY(0.125rem)"), ("--lyra-button-press-shadow", Staircase("0.1875rem") + ", inset 0 0.1875rem 0 rgb(0 0 0 / 35%)"),
                ("--lyra-radius", "0"), ("--lyra-radius-sm", "0"), ("--lyra-radius-lg", "0"),
                ("--lyra-button-radius", "0"), ("--lyra-card-radius", "0"), ("--lyra-alert-radius", "0"),
                ("--lyra-alert-shadow", Staircase("0.1875rem")),
                ("--lyra-border-width", "2px"), ("--lyra-card-border-width", "0"),
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 70%, var(--lyra-color-surface))"),
                ("--lyra-card-shadow", Staircase("0.25rem")),
                ("--lyra-button-shadow", Staircase("0.1875rem")),
                ("--lyra-button-text-transform", "uppercase"), ("--lyra-button-letter-spacing", "0.06em"),
                ("--lyra-button-font-weight", "700"),
                ("--lyra-font-family", Screen), ("--lyra-heading-font-family", Console),
                ("--lyra-heading-text-transform", "uppercase"), ("--lyra-heading-letter-spacing", "0.04em")),
            Shape(),
            DefaultBackdrop: "Étoiles"),

        new("Nénuphar", "ThemeDescriptionNenuphar", "Lagune",
            Shape(
                // Press: a ripple leaves the button, like a drop on water.
                ("--lyra-button-press-transform", "scale(0.97)"), ("--lyra-button-press-shadow", "0 0 0 0.375rem color-mix(in srgb, var(--lyra-color-accent) 22%, transparent)"),
                ("--lyra-radius", "0.5rem"), ("--lyra-radius-sm", "0.375rem"), ("--lyra-radius-lg", "1rem"),
                ("--lyra-button-radius", "1.125rem 0.25rem"), ("--lyra-card-radius", "2rem 0.375rem"), ("--lyra-alert-radius", "1.25rem 0.375rem"),
                ("--lyra-card-border-width", "0"),
                // The card stays the layer fill of the shipped look; the contrast checks of a backdrop read it.
                ("--lyra-card-background", "var(--lyra-layer-fill)"),
                // The rule stays legible over the tint of the backdrop (the contrast checks measure it on every stop).
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 40%, var(--lyra-color-surface))"),
                ("--lyra-card-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-accent) 24%, transparent), 0 0.75rem 1.75rem color-mix(in srgb, var(--lyra-color-accent) 16%, transparent)"),
                ("--lyra-button-shadow", "0 0.25rem 0.75rem color-mix(in srgb, var(--lyra-color-accent) 28%, transparent)"),
                ("--lyra-button-font-weight", "600"),
                ("--lyra-font-family", Soft)),
            Shape(
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 36%, var(--lyra-color-surface))"),
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-accent) 6%, var(--lyra-color-surface))"),
                ("--lyra-card-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-accent) 32%, transparent), 0 0.75rem 1.75rem rgb(0 0 0 / 40%), 0 0 2rem color-mix(in srgb, var(--lyra-color-accent) 10%, transparent)"),
                ("--lyra-button-shadow", "0 0.25rem 0.875rem color-mix(in srgb, var(--lyra-color-accent) 40%, transparent)")),
            DefaultBackdrop: "Nénuphar"),

        new("Velours", "ThemeDescriptionVelours", "Prune",
            Shape(
                // Press: the button sinks into the velvet, the highlight vanishes.
                ("--lyra-button-press-transform", "translateY(1px)"), ("--lyra-button-press-shadow", "inset 0 0.125rem 0.375rem rgb(0 0 0 / 40%)"),
                ("--lyra-radius", "0.625rem"), ("--lyra-radius-sm", "0.375rem"), ("--lyra-radius-lg", "1rem"),
                ("--lyra-button-radius", "0.5rem"), ("--lyra-card-radius", "1rem"), ("--lyra-alert-radius", "0.75rem"),
                ("--lyra-card-border-width", "0"),
                // Velvet has a pile: the card is warmed by the accent, lit along its top edge and sits on
                // a deep shadow; a button is a cushion, lit above and shaded below.
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-accent) 4%, var(--lyra-color-surface))"),
                // The rule stays legible over the tint of the backdrop (the contrast checks measure it on every stop).
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 40%, var(--lyra-color-surface))"),
                ("--lyra-card-shadow", "inset 0 1px 0 rgb(255 255 255 / 70%), 0 0 0 1px color-mix(in srgb, var(--lyra-color-text) 10%, transparent), 0 0.25rem 0.5rem rgb(0 0 0 / 8%), 0 1.25rem 2.5rem rgb(0 0 0 / 20%)"),
                ("--lyra-button-shadow", "inset 0 1px 0 rgb(255 255 255 / 30%), inset 0 -0.125rem 0 rgb(0 0 0 / 16%), 0 0.25rem 0.625rem rgb(0 0 0 / 24%)"),
                ("--lyra-button-font-weight", "600"),
                ("--lyra-font-family", Sans), ("--lyra-heading-font-family", Transitional), ("--lyra-heading-font-weight", "600")),
            Shape(
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 36%, var(--lyra-color-surface))"),
                // The bright top edge of the light card would be a white line at night.
                ("--lyra-card-shadow", "inset 0 1px 0 rgb(255 255 255 / 10%), 0 0 0 1px color-mix(in srgb, var(--lyra-color-text) 9%, transparent), 0 1.25rem 2.5rem rgb(0 0 0 / 45%)")),
            DefaultBackdrop: "Velours"),

        // Neumorphism: the surfaces are the colour of the page and stand out by a pair of soft shadows,
        // a light one up and to the left, a dark one down and to the right; a press turns them inward.
        // Below the contrast thresholds (waiver): the fields lose their rule and are creased into the
        // page by inset shadows alone, and the secondary button is moulded in the page colour. The
        // dark shadow is the page darkened, so it keeps the palette's hue. The focus state keeps its
        // guarantee: a solid accent ring, and the focused field takes the accent rule.
        new("Relief", "ThemeDescriptionRelief", "Nuage",
            Shape(
                // Press: the key sinks, its two shadows turn inward.
                ("--lyra-button-press-transform", "scale(0.98)"),
                ("--lyra-button-press-shadow", $"inset 0.25rem 0.25rem 0.5rem {ReliefShade}, inset -0.25rem -0.25rem 0.5rem rgb(255 255 255 / 90%)"),
                ("--lyra-radius", "0.75rem"), ("--lyra-radius-sm", "0.5rem"), ("--lyra-radius-lg", "1.25rem"),
                ("--lyra-button-radius", "0.875rem"), ("--lyra-card-radius", "1.5rem"), ("--lyra-alert-radius", "1rem"),
                ("--lyra-card-border-width", "0"),
                ("--lyra-card-background", "var(--lyra-color-surface)"),
                ("--lyra-card-shadow", $"-0.5625rem -0.5625rem 1.25rem rgb(255 255 255 / 95%), 0.5625rem 0.5625rem 1.25rem {ReliefShade}"),
                ("--lyra-button-shadow", $"-0.3125rem -0.3125rem 0.75rem rgb(255 255 255 / 95%), 0.3125rem 0.3125rem 0.75rem {ReliefShade}"),
                ("--lyra-input-shadow", $"inset 0.1875rem 0.1875rem 0.4375rem {ReliefShade}, inset -0.1875rem -0.1875rem 0.4375rem rgb(255 255 255 / 95%)"),
                ("--lyra-input-border-color", "var(--lyra-color-surface)"),
                // The secondary button is the page itself, raised by its shadows; hovered it dips a
                // little, pressed it is hollowed.
                ("--lyra-color-neutral-fill", "var(--lyra-color-surface)"),
                ("--lyra-color-neutral-fill-hover", "var(--lyra-color-surface-muted)"),
                ("--lyra-color-neutral-fill-active", "var(--lyra-color-surface-muted)"),
                ("--lyra-overlay-background", "var(--lyra-color-surface)"), ("--lyra-overlay-filter", "none"),
                ("--lyra-overlay-shadow", $"-0.375rem -0.375rem 1rem rgb(255 255 255 / 80%), 0.625rem 0.75rem 1.75rem {ReliefShade}"),
                ("--lyra-focus-ring", FocusRing), ("--lyra-focus-ring-danger", FocusRingDanger), ("--lyra-focus-ring-inset", FocusRingInset),
                ("--lyra-button-font-weight", "600"), ("--lyra-heading-font-weight", "700"),
                ("--lyra-font-family", Rounded)),
            Shape(
                // Charcoal: the light shadow is a faint white, the dark one close to black.
                ("--lyra-button-press-shadow", "inset 0.25rem 0.25rem 0.5rem rgb(0 0 0 / 60%), inset -0.25rem -0.25rem 0.5rem rgb(255 255 255 / 7%)"),
                ("--lyra-card-shadow", "-0.5625rem -0.5625rem 1.25rem rgb(255 255 255 / 12%), 0.5625rem 0.5625rem 1.25rem rgb(0 0 0 / 74%)"),
                ("--lyra-button-shadow", "-0.3125rem -0.3125rem 0.75rem rgb(255 255 255 / 10%), 0.3125rem 0.3125rem 0.75rem rgb(0 0 0 / 70%)"),
                ("--lyra-input-shadow", "inset 0.1875rem 0.1875rem 0.4375rem rgb(0 0 0 / 55%), inset -0.1875rem -0.1875rem 0.4375rem rgb(255 255 255 / 7%)"),
                ("--lyra-overlay-shadow", "-0.375rem -0.375rem 1rem rgb(255 255 255 / 6%), 0.625rem 0.75rem 1.75rem rgb(0 0 0 / 60%)")),
            ContrastWaiver: "Relief par ombres douces : bordures et marques non textuelles sous les seuils WCAG.",
            DefaultBackdrop: "Relief"),

        // Glassmorphism, airy glass: frosted panes over a colour field painted by the theme scope. The
        // field is four very large orbs of the palette with no hard core (the accent as lavender, the
        // information as sky, success as mint and a small warm glow, laid as radial gradients that reach
        // under the content) over a cool white page in light mode; on the night page of dark mode the
        // orbs are deeper and the glow takes the danger hue, an aurora. Each orb drifts on a small
        // orbit, one turn in two minutes (--lyra-scope-motion). The accent stays one deep confident
        // colour for actions, so it stands out from the pale hues under it. The shell (app bar, sidebar)
        // is glass too, so the field runs edge to edge. Cards are clearly frosted: a pseudo-element under each card blurs and saturates the field (the card
        // itself takes no filter, which would make it the containing block of the fixed popovers and
        // tooltips it holds), and the card lays over it a milky translucent fill, a 1 px light rim, a top
        // highlight and a large soft shadow. Below the contrast thresholds (waiver): only the focus ring
        // keeps its guarantee.
        new("Givre", "ThemeDescriptionGivre", "Opale",
            Shape(
                // Press: the pane gives a little under the finger and frosts from inside.
                ("--lyra-button-press-transform", "scale(0.96)"), ("--lyra-button-press-shadow", "inset 0 0.125rem 0.5rem rgb(0 0 0 / 20%)"),
                ("--lyra-radius", "0.875rem"), ("--lyra-radius-sm", "0.625rem"), ("--lyra-radius-lg", "1.5rem"),
                ("--lyra-button-radius", "999px"), ("--lyra-card-radius", "1.5rem"), ("--lyra-alert-radius", "1.125rem"),
                ("--lyra-shell-background", "color-mix(in srgb, var(--lyra-color-surface) 62%, transparent)"),
                // One hook frosts every card surface; the scope isolates so the frost paints just above the field.
                ("--lyra-scope-isolation", "isolate"),
                ("--lyra-card-filter", "blur(22px) saturate(1.6)"),
                ("--lyra-color-text-muted", "color-mix(in srgb, var(--lyra-color-text) 76%, var(--lyra-color-surface))"),
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 26%, transparent)"),
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-surface) 52%, transparent)"),
                ("--lyra-card-border-color", "rgb(255 255 255 / 90%)"),
                ("--lyra-card-shadow", "inset 0 1px 0 rgb(255 255 255 / 95%), 0 0.25rem 0.75rem rgb(0 0 0 / 4%), 0 1.5rem 3rem rgb(0 0 0 / 7%)"),
                // A grid, an editor or a log is read line by line, and its scrolling frame cannot carry
                // the frost: a pane dense enough to read as the frosted cards do.
                ("--lyra-grid-background", "color-mix(in srgb, var(--lyra-color-surface) 86%, transparent)"),
                // The dialog sits on the frosted scrim, which already blurs the page: a dense pane.
                ("--lyra-dialog-background", "color-mix(in srgb, var(--lyra-color-surface) 92%, transparent)"),
                // A filled alert is tinted glass: the field shows through its fill, under a light rim.
                ("--lyra-alert-fill-opacity", "82%"),
                ("--lyra-alert-shadow", "inset 0 1px 0 rgb(255 255 255 / 45%), 0 0.5rem 1.5rem rgb(0 0 0 / 8%)"),
                // Fields and the secondary button are glass as well.
                ("--lyra-input-background", "color-mix(in srgb, var(--lyra-color-surface) 66%, transparent)"),
                ("--lyra-color-neutral-fill", "color-mix(in srgb, var(--lyra-color-surface) 64%, transparent)"),
                ("--lyra-color-neutral-fill-hover", "color-mix(in srgb, var(--lyra-color-surface) 84%, transparent)"),
                ("--lyra-color-neutral-fill-active", "color-mix(in srgb, var(--lyra-color-surface) 94%, transparent)"),
                ("--lyra-button-shadow", "inset 0 1px 0 rgb(255 255 255 / 35%), 0 0.25rem 0.875rem rgb(0 0 0 / 9%)"),
                ("--lyra-overlay-background", "color-mix(in srgb, var(--lyra-color-surface) 72%, transparent)"),
                ("--lyra-overlay-filter", "blur(24px) saturate(1.6)"),
                ("--lyra-overlay-shadow", "inset 0 1px 0 rgb(255 255 255 / 85%), 0 1.25rem 3rem rgb(0 0 0 / 14%)"),
                // A light frosted veil: the page keeps its colours behind the dialog.
                ("--lyra-color-overlay", "rgb(0 0 0 / 22%)"), ("--lyra-scrim-filter", "blur(12px) saturate(1.4)"),
                ("--lyra-focus-ring", FocusRing), ("--lyra-focus-ring-danger", FocusRingDanger), ("--lyra-focus-ring-inset", FocusRingInset),
                ("--lyra-button-font-weight", "500"), ("--lyra-heading-font-weight", "600"),
                ("--lyra-font-family", Sans)),
            Shape(
                ("--lyra-shell-background", "color-mix(in srgb, var(--lyra-color-surface) 50%, transparent)"),
                ("--lyra-color-text-muted", "color-mix(in srgb, var(--lyra-color-text) 80%, var(--lyra-color-surface))"),
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 28%, transparent)"),
                // Night glass is a light veil, not a darker pane: the aurora shows through it.
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-text) 7%, transparent)"),
                ("--lyra-card-border-color", "rgb(255 255 255 / 14%)"),
                ("--lyra-card-shadow", "inset 0 1px 0 rgb(255 255 255 / 14%), 0 0.25rem 0.75rem rgb(0 0 0 / 16%), 0 1.5rem 3rem rgb(0 0 0 / 30%)"),
                ("--lyra-grid-background", "color-mix(in srgb, var(--lyra-color-surface) 84%, transparent)"),
                ("--lyra-dialog-background", "color-mix(in srgb, var(--lyra-color-surface) 90%, transparent)"),
                ("--lyra-alert-shadow", "inset 0 1px 0 rgb(255 255 255 / 16%), 0 0.5rem 1.5rem rgb(0 0 0 / 30%)"),
                ("--lyra-input-background", "color-mix(in srgb, var(--lyra-color-surface) 52%, transparent)"),
                ("--lyra-color-neutral-fill", "color-mix(in srgb, var(--lyra-color-text) 9%, transparent)"),
                ("--lyra-color-neutral-fill-hover", "color-mix(in srgb, var(--lyra-color-text) 15%, transparent)"),
                ("--lyra-color-neutral-fill-active", "color-mix(in srgb, var(--lyra-color-text) 21%, transparent)"),
                ("--lyra-button-shadow", "inset 0 1px 0 rgb(255 255 255 / 18%), 0 0.25rem 1rem rgb(0 0 0 / 28%)"),
                ("--lyra-overlay-background", "color-mix(in srgb, var(--lyra-color-surface) 76%, transparent)"),
                ("--lyra-color-overlay", "rgb(0 0 0 / 45%)"),
                ("--lyra-overlay-shadow", "inset 0 1px 0 rgb(255 255 255 / 12%), 0 1.25rem 3rem rgb(0 0 0 / 48%)")),
            ContrastWaiver: "Panneaux translucides sur un fond coloré : la lisibilité dépend du fond, les seuils WCAG ne sont pas garantis.",
            DefaultBackdrop: "Givre"),

        // Flat design: no shadow, no gradient, no relief anywhere; solid colour fields, pill buttons,
        // large rounded cards told apart by their fill alone, and a press that only changes the fill. Below the
        // contrast thresholds (waiver): the cards are a bold field of the accent, the secondary button a
        // field of the information colour, and the filled alerts lose the glow the package gives them.
        // Grids stay plain panels of the page, the white block laid on the field.
        new("Aplat", "ThemeDescriptionAplat", "Pastel",
            Shape(
                // Press: nothing moves, the fill changes shade (the primary field pales, away from its ink).
                ("--lyra-button-press-transform", "none"), ("--lyra-button-press-shadow", NoShadow),
                ("--lyra-radius", "0.625rem"), ("--lyra-radius-sm", "0.375rem"), ("--lyra-radius-lg", "1rem"),
                ("--lyra-button-radius", "999px"), ("--lyra-card-radius", "1.25rem"), ("--lyra-alert-radius", "0.75rem"),
                ("--lyra-card-border-width", "0"),
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-accent) 34%, var(--lyra-color-surface))"),
                ("--lyra-card-border-color", "transparent"),
                ("--lyra-grid-background", "var(--lyra-color-surface)"),
                ("--lyra-dialog-background", "var(--lyra-color-surface)"),
                // The primary button is a light field of the accent with the near-black ink of the bright
                // fills, the secondary a field of the information colour.
                ("--lyra-color-accent-fill", "color-mix(in srgb, var(--lyra-color-accent) 44%, var(--lyra-color-surface))"),
                ("--lyra-color-accent-fill-hover", "color-mix(in srgb, var(--lyra-color-accent) 36%, var(--lyra-color-surface))"),
                ("--lyra-color-accent-fill-active", "color-mix(in srgb, var(--lyra-color-accent) 28%, var(--lyra-color-surface))"),
                ("--lyra-color-on-accent-fill", "var(--lyra-color-on-bright)"),
                ("--lyra-color-neutral-fill", "color-mix(in srgb, var(--lyra-color-info-fill) 34%, var(--lyra-color-surface))"),
                ("--lyra-color-neutral-fill-hover", "color-mix(in srgb, var(--lyra-color-info-fill) 46%, var(--lyra-color-surface))"),
                ("--lyra-color-neutral-fill-active", "color-mix(in srgb, var(--lyra-color-info-fill) 58%, var(--lyra-color-surface))"),
                ("--lyra-card-shadow", NoShadow), ("--lyra-button-shadow", NoShadow), ("--lyra-alert-shadow", NoShadow),
                ("--lyra-overlay-background", "var(--lyra-color-surface)"), ("--lyra-overlay-filter", "none"),
                // A menu or a window is the page's own colour laid over the page: without an edge it
                // cannot be told from it. A flat hairline, no blur, so still no shadow.
                ("--lyra-overlay-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-text) 22%, transparent)"),
                ("--lyra-elevation-shadow-soft", "transparent"), ("--lyra-elevation-highlight", "transparent"),
                ("--lyra-focus-ring", FocusRing), ("--lyra-focus-ring-danger", FocusRingDanger), ("--lyra-focus-ring-inset", FocusRingInset),
                ("--lyra-button-font-weight", "600"), ("--lyra-heading-font-weight", "700"),
                ("--lyra-font-family", Geometric)),
            Shape(
                // On the dark page the light fields are drawn towards the light text.
                ("--lyra-color-accent-fill", "color-mix(in srgb, var(--lyra-color-accent) 50%, var(--lyra-color-text))"),
                ("--lyra-color-accent-fill-hover", "color-mix(in srgb, var(--lyra-color-accent) 40%, var(--lyra-color-text))"),
                ("--lyra-color-accent-fill-active", "color-mix(in srgb, var(--lyra-color-accent) 30%, var(--lyra-color-text))"),
                ("--lyra-color-neutral-fill-hover", "color-mix(in srgb, var(--lyra-color-info-fill) 40%, var(--lyra-color-surface))"),
                ("--lyra-color-neutral-fill-active", "color-mix(in srgb, var(--lyra-color-info-fill) 46%, var(--lyra-color-surface))")),
            ContrastWaiver: "Aplats de couleur vifs : certaines paires de texte et de fond passent sous les seuils WCAG.",
            DefaultBackdrop: "Aplat"),

        // Minimalism: black on white, no shadow, no radius, hairlines, very large bold headings. The
        // primary action is drawn in ink and the palette's accent is kept for one discreet place: the
        // hover of that action and the text accents (links, current tab).
        new("Épure", "ThemeDescriptionEpure", "Encre",
            Shape(
                // Press: the ink key drops one pixel, nothing else.
                ("--lyra-button-press-transform", "translateY(1px)"), ("--lyra-button-press-shadow", NoShadow),
                ("--lyra-radius", "0"), ("--lyra-radius-sm", "0"), ("--lyra-radius-lg", "0"),
                ("--lyra-button-radius", "0"), ("--lyra-card-radius", "0"), ("--lyra-alert-radius", "0"),
                ("--lyra-color-accent-fill", "var(--lyra-color-text)"),
                ("--lyra-color-accent-fill-hover", "var(--lyra-color-accent-strong)"),
                ("--lyra-color-accent-fill-active", "color-mix(in srgb, var(--lyra-color-accent-strong) 60%, var(--lyra-color-text))"),
                ("--lyra-color-on-accent-fill", "var(--lyra-color-surface)"),
                ("--lyra-card-background", "var(--lyra-color-surface)"),
                // The hairline stays legible over the dots of the backdrop (the contrast checks measure it on every stop).
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 40%, var(--lyra-color-surface))"),
                ("--lyra-card-border-color", "var(--lyra-color-border)"),
                ("--lyra-card-shadow", NoShadow), ("--lyra-button-shadow", NoShadow), ("--lyra-alert-shadow", NoShadow),
                ("--lyra-overlay-background", "var(--lyra-color-surface)"), ("--lyra-overlay-filter", "none"),
                ("--lyra-overlay-shadow", NoShadow),
                ("--lyra-elevation-shadow-soft", "transparent"), ("--lyra-elevation-highlight", "transparent"),
                ("--lyra-focus-ring", "0 0 0 2px var(--lyra-color-surface), 0 0 0 3px var(--lyra-color-text)"),
                ("--lyra-focus-ring-danger", "0 0 0 2px var(--lyra-color-surface), 0 0 0 3px var(--lyra-color-danger)"),
                ("--lyra-focus-ring-inset", "inset 0 0 0 2px var(--lyra-color-text)"),
                ("--lyra-font-size-h1", "clamp(2rem, 1.25rem + 3vw, 3.25rem)"), ("--lyra-font-size-h2", "clamp(1.5rem, 1.1rem + 1.6vw, 2.25rem)"),
                ("--lyra-font-size-h3", "1.5rem"), ("--lyra-font-size-h4", "1.25rem"),
                ("--lyra-heading-font-weight", "800"), ("--lyra-heading-letter-spacing", "-0.03em"),
                ("--lyra-button-font-weight", "500"),
                ("--lyra-font-family", Humanist)),
            Shape(("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 36%, var(--lyra-color-surface))")),
            DefaultBackdrop: "Épure"),

        // A black hole, the same in both modes but turned over (owner decision of 2026-10-09: its light half is
        // the white hole tried in review R1-3, no theme of its own). High on the right, the horizon is a disc
        // ringed by a thin photon ring, its accretion disc tilted down to the left and bent by the hole, the
        // far side arching over the horizon (its own backdrop, TrouNoirBackdrop, review R1-2). Dark, the page is the
        // palette's surface taken three quarters of the way to black and the disc is drawn in light, white
        // hot at the inner edge then the accent; light, the page is the surface a quarter of the way to
        // white and the shader draws the same disc in ink, its colours inverted (black-hole and white-hole,
        // the canvas kinds the shader reads from the scope). The cards are a faint veil closed by a hairline,
        // so the field shows through them; the dense surfaces (grids, dialogs) are opaque. The theme holds
        // the contrast thresholds with every palette in both modes.
        new("Trou noir", "ThemeDescriptionTrouNoir", "Horizon",
            Shape(
                // Press: the button gives way from its edge, a soft shade falling inside (deeper in dark mode).
                ("--lyra-button-press-transform", "scale(0.96)"), ("--lyra-button-press-shadow", "inset 0 0 0.75rem rgb(0 0 0 / 18%)"),
                ("--lyra-radius", "0.5rem"), ("--lyra-radius-sm", "0.375rem"), ("--lyra-radius-lg", "0.875rem"),
                ("--lyra-button-radius", "0.5rem"), ("--lyra-card-radius", "0.875rem"), ("--lyra-alert-radius", "0.625rem"),
                // A firmer rule than the palette's, for its floor on the stops of the field: on a light page they
                // sit closer to it than on a black one.
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 40%, var(--lyra-color-surface))"),
                // The page a quarter of the way from the surface to white, a neutral white as the shadows are
                // neutral black: the shader's ink reads on it, and text and fills, measured against the
                // surface, only gain contrast.
                ("--lyra-scope-page", "color-mix(in srgb, var(--lyra-color-surface) 75%, rgb(255 255 255 / 100%))"),
                ("--lyra-scope-isolation", "isolate"),
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-surface) 78%, transparent)"),
                ("--lyra-card-border-color", "color-mix(in srgb, var(--lyra-color-text) 12%, transparent)"),
                ("--lyra-card-shadow", "0 1px 3px rgb(0 0 0 / 6%)"),
                ("--lyra-button-shadow", "0 1px 2px rgb(0 0 0 / 14%), 0 0 1rem color-mix(in srgb, var(--lyra-color-accent) 14%, transparent)"),
                ("--lyra-overlay-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-text) 12%, transparent), 0 1.25rem 3rem rgb(0 0 0 / 14%)"),
                // A grid is read line by line and its frozen columns cover the rows that slide under them; a
                // dialog sits over the page: both are opaque, one step off the page.
                ("--lyra-grid-background", "color-mix(in srgb, var(--lyra-color-text) 2%, var(--lyra-color-surface))"),
                ("--lyra-dialog-background", "var(--lyra-color-surface)"),
                ("--lyra-focus-ring", FocusRing), ("--lyra-focus-ring-danger", FocusRingDanger), ("--lyra-focus-ring-inset", FocusRingInset),
                ("--lyra-button-font-weight", "600"), ("--lyra-heading-font-weight", "600"),
                ("--lyra-heading-letter-spacing", "0.01em"),
                ("--lyra-font-family", Geometric)),
            Shape(
                // Dark: the light falls in, the button shrinks and darkens from its edge.
                ("--lyra-button-press-shadow", "inset 0 0 0.75rem rgb(0 0 0 / 55%)"),
                ("--lyra-color-border", "color-mix(in srgb, var(--lyra-color-text) 36%, var(--lyra-color-surface))"),
                // A deep black page whatever the palette: its dark surface three quarters of the way to black
                // (owner decision of 2026-10-02), a neutral black as the shadows are.
                ("--lyra-scope-page", "color-mix(in srgb, var(--lyra-color-surface) 25%, rgb(0 0 0 / 100%))"),
                ("--lyra-card-background", "color-mix(in srgb, var(--lyra-color-text) 4%, transparent)"),
                ("--lyra-card-border-color", "color-mix(in srgb, var(--lyra-color-text) 13%, transparent)"),
                // On black a dark shadow shows nothing: the card takes a top highlight and the buttons glow with
                // the accent, as does the floating layer.
                ("--lyra-card-shadow", "inset 0 1px 0 rgb(255 255 255 / 5%)"),
                ("--lyra-button-shadow", "inset 0 1px 0 rgb(255 255 255 / 12%), 0 0 1.125rem color-mix(in srgb, var(--lyra-color-accent) 26%, transparent)"),
                ("--lyra-overlay-shadow", "0 0 0 1px color-mix(in srgb, var(--lyra-color-text) 14%, transparent), 0 1.5rem 4rem rgb(0 0 0 / 85%), 0 0 3.5rem color-mix(in srgb, var(--lyra-color-accent) 10%, transparent)"),
                // The grid stays at 3 %: its header darkens the frame by 6 % more, and muted titles must still
                // read there.
                ("--lyra-grid-background", "color-mix(in srgb, var(--lyra-color-text) 3%, var(--lyra-color-surface))"),
                ("--lyra-dialog-background", "color-mix(in srgb, var(--lyra-color-text) 5%, var(--lyra-color-surface))")),
            DefaultBackdrop: "Trou noir"),
    ];

    /// <summary>
    /// The focus ring of the themes (Relief, Givre, Aplat, Trou noir) whose surfaces stand out by relief, translucency,
    /// fill or a faint veil alone: a solid accent ring of 2 px separated from the control by a ring of the surface, so it
    /// shows on a pressed hollow, a glass pane or a filled block alike.
    /// </summary>
    private const string FocusRing = "0 0 0 2px var(--lyra-color-surface), 0 0 0 4px var(--lyra-color-accent)";

    /// <summary>The same solid ring in the danger colour, around an invalid field.</summary>
    private const string FocusRingDanger = "0 0 0 2px var(--lyra-color-surface), 0 0 0 4px var(--lyra-color-danger)";

    /// <summary>
    /// The same ring drawn inside a surface whose overflow would clip an outer one (an editor, a
    /// scrolling list): 2 px of solid accent within the edge.
    /// </summary>
    private const string FocusRingInset = "inset 0 0 0 2px var(--lyra-color-accent)";

    /// <summary>
    /// Relief's dark shadow in light mode: the page darkened, so the shadow keeps the hue of the
    /// palette's surface like the moulded material it imitates.
    /// </summary>
    private const string ReliefShade = "color-mix(in srgb, var(--lyra-color-surface) 64%, rgb(0 0 0 / 100%))";

    /// <summary>A pixel-staircase frame drawn with four hard shadows, reserved to a zero radius.</summary>
    private static string Staircase(string step) =>
        $"0 -{step} 0 0 var(--lyra-color-text), 0 {step} 0 0 var(--lyra-color-text), -{step} 0 0 0 var(--lyra-color-text), {step} 0 0 0 var(--lyra-color-text)";

    private static Dictionary<string, string> Shape(params (string Name, string Value)[] tokens) =>
        tokens.ToDictionary(token => token.Name, token => token.Value, StringComparer.Ordinal);
}
