# Inventory of the "AI look" patterns of the shared themes and styles (2026-12-15)

Inventory only, without any style change (decision of the owner of 2026-12-15: only the left accent
bar and the "AI look" gradients are forbidden edge lines; draw up the list of the "AI look" patterns
to avoid, with recommendations). Each finding was read in the source; the paths are relative to
`src/LyraEuropa.Blazor/`. The line numbers are those of commit `8b286ecb` (branch `wt/oet1`).

Scope read: `Styles/01` to `16-*.css`, `Internal/Theming/ThemeCatalog.cs` (15 themes), `PaletteCatalog.cs`
(15 palettes), `Internal/Theming/Backdrops/*.cs` (14 animated backdrops), and the default looks of the tiles, badges,
menus and alerts. No emoji is present in `src` (`.razor`, `.css`, `.resx`: 0 occurrences).

## Counts by category

| Category | Findings |
| --- | --- |
| Left accent bar | 0 (the `SingleSideBorderGuardTests` guard forbids it) |
| Violet, blue, pink gradients (backdrops, tiles) | 6 |
| Gradient text | 0 |
| Frosted glass and blur | 3 |
| Colored glows and shadows | 4 |
| Large very rounded cards, all alike | 6 themes |
| Emojis and decorative icons | 1 (icon in a tinted square, 3 tiles) |
| Overuse of pills and badges | 3 |
| Giant figures | 1 |
| Default midnight blue with a violet or cyan accent | 4 |
| Hover that lifts everything or makes it shine | 1 |
| Centered and symmetrical layouts | 0 in the shared styles |
| **Total** | **29** |

## The 10 most marked

1. **Givre** (whole theme): frosted glass over pastel lavender, sky and mint orbs, the archetype of the "AI look".
2. **Halo**: Lavande palette, Bokeh backdrop, accent-tinted shadows, pill buttons.
3. **Néon**: Électrique palette (cyan and violet on midnight blue), luminous synthwave backdrop, glows.
4. **Tinted `LyraNavTile`**: diagonal gradient at 135° of the tile's tone.
5. **Essentiel menus and popovers**: blurred acrylic `blur(28px)` in the default theme.
6. **Opale palette**: accent `#4f46e5`, the default indigo of generated templates.
7. **Icon in an accent-tinted square** of the statistic, setting and navigation tiles.
8. **Trou noir**: buttons haloed with accent.
9. **Essentiel accent `#4340d2`** (indigo), kept by decision of the owner.
10. **Pills**: default badges and pill buttons of four themes.

## Detailed findings

### Left accent bar (0)

No rule draws a line on the left or start side alone (`border-left`, `border-inline-start`, four
values leaving only the left); the guard checks it at each test run. Not a finding:
`Styles/08-navigation-data.css:623` (3 px accent bar on a grid header) is the insertion indicator
of a column drag, functional and temporary, not a decoration.

### Violet, blue, pink gradients (6)

| Where | Theme | What it is | Why it looks AI-made | Proposed alternative |
| --- | --- | --- | --- | --- |
| `Internal/Theming/Backdrops/GivreBackdrop.cs:6`, `:23` | Givre | Four large pastel orbs (accent in lavender, sky, mint, warm glow) as drifting radial gradients | Blurry pastel "blobs" behind glass are the signature of generated pages | Lightly tinted solid backdrop, or a neutral texture (grain, weave) without accent color |
| `Internal/Theming/Backdrops/BokehBackdrop.cs:7`, `:25` | Halo | Eight blurry discs of light in the palette colors | Same family as the orbs: decorative colored halos without a function | Solid backdrop, or a discreet monochrome geometric pattern |
| `Internal/Theming/Backdrops/HorizonBackdrop.cs:7`, `:45` | Néon | Synthwave grid in perspective under a luminous horizon | "Neon retro-future" aesthetic on a night backdrop, very much reused by generated visuals | Solid dark backdrop; keep the grid without glow or horizon, in gray |
| `Internal/Theming/Backdrops/NenupharBackdrop.cs:24`, `:30` | Nénuphar | Blue-to-accent wash with rings of light | Luminous full-screen blue-green gradient | Very pale single-tint wash, rings in gray |
| `Internal/Theming/Backdrops/AquarelleBackdrop.cs:8`, `:29` | Papier | Colored ink blots that spread | Less marked (organic rendering), but four palette tints as radial gradients | A single ink, that of the text, at low opacity |
| `Styles/10-editors-settings.css:414-415` | All | `.lyra-nav-tile--tinted`: 135° gradient from the tile's tone to the card, stronger on hover | The diagonal gradient on a card is the most frequent tile pattern of generated interfaces | Flat `--lyra-nav-tile-tint` (one tint), hover one step darker |

Not retained: the skeleton shimmer (`Styles/04-actions-content.css:522`, loading convention), the
edge fades of the tabs (`Styles/08-navigation-data.css:78-85`, scroll indicators), the single-color
gradients of the grid and the scheduler (technique of layering backgrounds), the hatching of past
slots and of disabled choices (functional states).

### Gradient text (0)

No `background-clip: text` or `text-fill-color` in the styles.

### Frosted glass and blur (3)

| Where | Theme | What it is | Why it looks AI-made | Proposed alternative |
| --- | --- | --- | --- | --- |
| `Styles/02-theme-tokens.css:132`, `Internal/Theming/ThemeCatalog.cs:49-50` | Essentiel (default) | Menus, popovers, lists and notifications in translucent acrylic (`--lyra-layer-acrylic` at 84 %) blurred at 28 px | Systematic background blur, even discreet, marks the "glass" look; it also costs at render time | Opaque `--lyra-color-surface` background and neutral shadow; keep the blur for an explicit theme |
| `Internal/Theming/ThemeCatalog.cs:290`, `:293`, `:314`, `:317` | Givre | Translucent shell, frosted cards `blur(22px) saturate(1.6)`, layers `blur(24px)`, blurred dialog veil | Full glassmorphism, the style most associated with generated mockups | Keep the theme as an assumed option, but not as a showcase; cards at least 92 % opaque |
| `Styles/05-layout.css:187`, `Styles/04-actions-content.css:166` | Givre (hook) | The pseudo-element that frosts the sidebar and the cards | Support of the previous point | Tied to the fate of the Givre theme |

### Colored glows and shadows (4)

| Where | Theme | What it is | Why it looks AI-made | Proposed alternative |
| --- | --- | --- | --- | --- |
| `Internal/Theming/ThemeCatalog.cs:99-100`, `:107-108` | Halo | Button and card shadows tinted with accent (35 to 45 %) | The "soft neon" colored shadow under each button is a tic of generated interfaces | Neutral black shadow at low opacity, the accent reserved for the fill |
| `Internal/Theming/ThemeCatalog.cs:119-120`, `:127-128` | Néon | Accent glow around buttons and cards, stronger at night | Cyan or violet glow on a night backdrop | Keep the glow for focus alone or for the primary button alone |
| `Internal/Theming/ThemeCatalog.cs:200-201`, `:207-208` | Nénuphar | Card and button shadows tinted with accent, card halo at night | Same pattern as Halo | Neutral shadow |
| `Internal/Theming/ThemeCatalog.cs:446`, `:468-469` | Trou noir | Buttons haloed with accent (14 % by day, 26 % by night), layers with an accent halo | Colored halo on a black backdrop | Thin outline of the text color at 14 %, without halo |

### Large very rounded cards, all alike (6 themes)

`Internal/Theming/ThemeCatalog.cs:78` (Galet, 1.5rem cards), `:98` (Halo, 1.25rem), `:194` (Nénuphar, 2rem
asymmetric), `:245` (Relief, 1.5rem), `:289` (Givre, 1.5rem), `:353` (Aplat, 1.25rem). Why: cards
with 20 to 32 px of rounding, identical, laid out in a grid, are the template of generated dashboards. Alternative:
a card rounding of 0.5 to 0.75rem at most, smaller than that of pill buttons when there are any, and a
hierarchy (wider main card, flat secondary cards) rather than a uniform mosaic. Essentiel
(2.5 px), Ardoise, Papier, Octet and Épure (0) are not concerned.

### Emojis and decorative icons (1)

No emoji. One pattern: the icon set in a rounded accent-tinted square at the head of a tile,
`Styles/10-editors-settings.css:220` (`.lyra-stat-tile__icon`), `:342` (`.lyra-nav-tile__icon`) and `:419`
(`.lyra-settings-tile__icon`). Why: "icon in a pale accent badge" repeated on each card is
the default decoration of generated mockups. Alternative: bare icon in the muted text color, or a badge
only when the icon carries a state (success, alert).

### Overuse of pills and badges (3)

| Where | Theme | What it is | Proposed alternative |
| --- | --- | --- | --- |
| `Styles/04-actions-content.css:414` | All | `.lyra-badge` as a pill (`--lyra-radius-pill`) with tinted background and outline | `--lyra-radius-sm` rounding; reserve the pill for counters |
| `Internal/Theming/ThemeCatalog.cs:78`, `:98`, `:289`, `:353` | Galet, Halo, Givre, Aplat | All buttons as pills (`999px`) | Medium rounding (0.5rem); pill only for toggle filters |
| `Styles/15-media.css:112`, `:114`, `:117`, `:133` | All | Name, actions, badge and zoom of the media tiles as 60 % black pills | Low: videoconferencing convention; a solid bottom strip would be enough |

### Giant figures (1)

`Internal/Theming/ThemeCatalog.cs:411` (Épure): `h1` headings up to 3.25rem in 800 with tight letter spacing.
Why: very large bold headings at the top of a page are a code of generated showcase pages. Alternative: 2 to
2.25rem at most. Not retained: the value of `LyraStatTile` (1.375rem, 1.75rem in `Large`,
`Styles/10-editors-settings.css:215`, `:235`) remains measured.

### Default midnight blue with a violet or cyan accent (4)

| Where | Palette | What it is | Proposed alternative |
| --- | --- | --- | --- |
| `Internal/Theming/PaletteCatalog.cs:38` | Opale (Givre) | Accent `#4f46e5`, the indigo of generated templates, night `#10151f` | A less saturated blue or a non-blue tint (slate, teal) |
| `Internal/Theming/PaletteCatalog.cs:24` | Électrique (Néon) | Cyan accent `#008c9e`, violet information `#7c4dff`, night `#1a1036` / `#0b0a1a` | Neutral night (almost black gray), a single accent |
| `Internal/Theming/PaletteCatalog.cs:22`, `:40` | Lavande (Halo), Pastel (Aplat) | Violet accents `#7c5cbf`, `#b04fd0` | Keep as a choice, do not put them forward by default |
| `Internal/Theming/PaletteCatalog.cs:16` | Essentiel (default) | Indigo accent `#4340d2` | **Decision of the owner** (2026-09-27, indigo of the owner's production): flagged, to be changed only on their decision |

### Hover that lifts everything or makes it shine (1)

No `transform` on hover in the styles. A close case: `Styles/10-editors-settings.css:330`, the hover
of `LyraNavTile` adds a `--lyra-shadow-md` shadow and a 55 % accent outline. Why: the effect "the card
lifts and lights up" on hovering each tile. Alternative: only the background one step darker.

### Centered and symmetrical layouts (0)

The shared styles align at the start (`text-align: start` by default); the 29 `text-align: center` found
are cells, counters, badges and empty states. The composition of pages is the applications' business.

## General recommendations

- Keep the expressive themes (Givre, Halo, Néon) as options, but never as the default theme or the first
  image of the showcase.
- Neutral shadows everywhere; the accent serves for fill and focus, not for lighting.
- No background blur in the default theme.
- A single tone per surface: no gradient on the tiles.
- Any removal or change of these styles remains a decision of the owner; this inventory changes nothing.
