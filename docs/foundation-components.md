# Foundation components

This batch provides 15 components. They produce semantic HTML, reject `style` attributes and HTML handlers in string form, and use only the static CSS sheet of the library.

## Capabilities

| Need | LyraEuropa capability |
|---|---|
| Headings and text content | `LyraText`, `LyraHeading` |
| Icons and badges | `LyraIcon`, `LyraBadge` |
| Stacks, rows and columns | `LyraStack`, `LyraRow`, `LyraColumn` |
| Application shell | `LyraLayout`, `LyraBody`, `LyraMain`, `LyraHeader` |
| Sidebar and its toggle | `LyraSidebar`, `LyraSidebarToggle` |
| Linear or circular progress | `LyraProgressBar` with `Shape` |
| Theme, palette, density and appearance | `LyraThemeScope` (`Preset`, a theme of `LyraThemePresets`, `Palette`, a palette of `LyraThemePalettes`, and `Density`) and `LyraAppearanceSettings` |

| Component | Role |
| --- | --- |
| `LyraText` | Text rendered as `span`, `p`, `strong`, `em` or `small`, or as a block title and caption (`strong` and `small` with `display: block`), with static tones (`LyraTextTone`: `Neutral`, `Muted`, `Accent`, `Success`, `Danger`, `Info`, `Warning`) and truncation. |
| `LyraHeading` | Headings `h1` to `h6` set by `LyraHeadingLevel`, on the scale `--lyra-font-size-h1` to `h6` (2, 1.5, 1.25, 1.125, 1 and 0.875 rem), clearly decreasing. The title of `LyraPageHeader` follows its level, h1 by default. `Help` (`string?`) adds after the heading the "?" help of `LyraFormField.Help`, same rendering and same behaviour: tooltip on hover and on keyboard focus, text outside the name of the heading, id `{Id}-help-content` with an `Id`; the heading and the mark are then in a `div.lyra-heading-row` that carries the bottom margin. Without `Help`, the markup is unchanged. |
| `LyraIcon` | Phosphor `regular` paths built in for the uses of the package, decorative by default or named with `Label`; `Glyph` accepts any other path without making the package heavier. Without `Size`, the icon takes the size its container gives it (badge, shared button, small button), the medium size elsewhere; `Size` imposes a fixed size. The file icons (`FilePdf`, `FileDoc` for Word, `FileXls`, `FileCsv`, `FileMd`) take the colour of their format with `FormatColor` (tones of the palette: PDF danger, Word info, spreadsheets success, Markdown muted); only the path changes, the button keeps its variant. |
| `LyraBadge` | Short label, text as child content, tinted by `Tone` (`LyraTone`: `Neutral` by default, `Accent`, `Info`, `Success`, `Warning`, `Danger`). By default (`Fill="LyraFill.Solid"`), it carries a single white ink for all tones, in light as in dark mode (decision of 2026-10-23) on a background specific to the badge (`--lyra-badge-solid-fill-<ton>` and `--lyra-badge-solid-ink-<ton>`, generated with each palette, ink read at 4.5:1 at least; the buttons do not change); `Ink` (`LyraBadgeInk`) chooses the letters of the solid badge: `White` by default, `WhiteOutlined` (white surrounded by a 1 px black outline, eight shadows, one per direction) or `Black` (black without outline, on `--lyra-badge-solid-black-fill-<ton>`, the same tone lightened so that black is read on it at 4.5:1), with no effect on the other fills; `Fill="LyraFill.Tonal"` makes it a tonal badge (background, stroke and text drawn from the ink of the tone mixed with the surface and the text of the theme) readable in light as in dark mode; `Fill="LyraFill.Outline"` keeps only the stroke. `Shape` (`LyraBadgeShape`: `Pill` by default, `Rounded`, `Square`) sets the corners, whatever the fill: `Pill` fully rounded ends (`--lyra-radius-pill`), `Rounded` the small radius of the theme (`--lyra-radius-sm`, the former rendering), `Square` no radius (classes `lyra-badge--rounded` and `lyra-badge--square`, the pill being the base rule). `Size` (`LyraControlSize`, `Medium` by default) sets the height of the badge (`--lyra-badge-height`, also its minimum width and the side of an icon-only badge) and the text size: `Small` lower (1.125 rem), `Large` higher (2 rem) with a larger text, for a grade letter or a score (classes `lyra-badge--small` and `lyra-badge--large`, none for `Medium`). The text is in a `span.lyra-badge__text` trimmed to the cap height (`text-box: trim-both cap alphabetic`, under `@supports`) so that the middle of the pill is that of the letters; `lining-nums tabular-nums` digits. There is no separate label component: a label is a `Tonal` badge. `Width` (`LyraBadgeWidth`: `Auto` by default, `Small`, `Medium`, `Large`) sets a common minimum width so that status words of different lengths ("Failed", "Cancelled", "Success") align on the same width in a grid column or a list: the same step on each badge of the column, a longer text widens its badge without cutting anything, an icon-only badge stays a square. The floors are tokens in `em` of the badge text (`--lyra-badge-width-small`, `-medium`, `-large`, 5.5, 7.5 and 10 em), which the host sets in its sheet; no `style` attribute. A badge is never narrower than it is high: a one-character badge ("1", "F") is at least a square, a longer text widens it, and a `Width` step raises that floor without lowering it. `OnClick` (`EventCallback<MouseEventArgs>`) makes it a real `<button type="button">` (focusable, Enter and Space activate it), `Href` a real `<a>` link (address validated like that of `LyraNavTile`: `javascript:` or `data:` scheme and `//hôte` rejected); both together throw an `ArgumentException`. `Label` names a clickable badge whose text alone does not tell the action ("2" opens the list of the 2 users) and takes precedence over an `aria-label` of the host; a simple badge ignores it. A clickable badge keeps the shape and the tone of the badge (`Tone` applies), shows the focus ring of the package and, on hover, an underline and a light tint of its own ink, with no relief, shadow or background change: it does not read like a `LyraButton`. Without `OnClick` or `Href`, the badge stays a `<span>`, rendered as before. `Removable` (`bool`, false by default) adds at the end of the badge a small close button (`button.lyra-badge__remove`, a real `<button type="button">`, focus ring) and `OnRemove` (`EventCallback`) signals it, by click, Enter, Space, or Delete and Backspace on the button: the badge removes nothing itself, the host removes the badge from its list, which is enough to build a list of badges without its own markup or CSS. The name of the button is `RemoveLabel` if given, otherwise "Retirer {`Label`}", otherwise "Retirer" followed by the text of the badge (`aria-labelledby`). A removable badge is a simple badge: with `OnClick` or `Href`, `ArgumentException`. |
| `LyraLink` | Native link, named by `Label` if needed; a new tab automatically adds `noopener noreferrer` (merged with a `rel` of the host), an external link icon and a mention for assistive technologies. `OnClick` runs an action on click in addition to the navigation, without preventing it; without it, no handler is attached. Without `Href`, the component is an action: a keyboard `<button type="button">` of the same appearance (same classes) that runs only `OnClick`. `StopPropagation` (false by default) stops the propagation of the click and of the key to the ancestors: in a cell of `LyraDataGrid`, activating the link no longer triggers `OnRowClick`. It is explicit and not automatic, because the component does not know it is in a cell. |
| `LyraImage` | Responsive image with alternative text, lazy loading and optional native dimensions. |
| `LyraSkeleton` | Decorative loading state or named `status` region, with one to ten lines. |
| `LyraStack` | Vertical or horizontal flex stack (`Orientation`, a `LyraOrientation`) with typed spacing, alignment and justification. `Wrap` (off by default) wraps the elements to the next line; `Overflow` (`Scroll`, `Collapse`) on the contrary keeps a single line and takes precedence over `Wrap`. |
| `LyraRow` | Flex row of the `LyraColumn` elements, with typed spacing, alignment, justification and wrapping. Outside columns, a horizontal `LyraStack` (`Wrap="true"` to wrap) is enough. |
| `LyraColumn` | Column on twelve units with responsive variants `SmallSpan`, `MediumSpan` and `LargeSpan`. |
| `LyraLayout` | Full-width page container (header, body, sidebar); the width of the content is set on `LyraMain.ContentWidth`. |
| `LyraMain` | `main` landmark, targetable by a skip link thanks to `FocusTarget`. `ContentWidth` centres the content only (`Wide`, 90rem, or `Content`, 72rem); `Scrollable` makes it the scroll container of the page. |
| `LyraHeader` | `header` landmark, with an optional sticky position defined in the static sheet. `Brand` (application name, in bold) and `BrandLogo` (logo as an image, decorative) open the bar; `BrandHref` makes it a link to the home page; `SidebarToggle` receives the sidebar toggle, which the header places itself at the edge, before the brand, on the axis of the rail icons. This is the only reliable way to place it: wrapped in an element of the application, that element's padding would shift it off the axis; do not wrap the toggle or the brand. A toggle placed among the children stays drawn at the edge, as before. |
| `LyraFieldset` | Native field group with a required `legend` and a disabled state; `Collapsible` collapses it with the native `details` element, expanded as long as `Expanded` is true (by default). `ExpandedChanged` (optional) reports the state when the reader opens or closes the group, which allows `@bind-Expanded`: the native `toggle` event is listened to by `lyra-focus.js`, without an inline handler, and only if the parameter has a delegate; without it, the group is rendered and behaves as before, without script. |
| `LyraProgressBar` | Linear or circular progress, determinate or indeterminate, with ARIA values. The linear indeterminate one slides in a continuous movement, without stopping or going back; when no motion is requested, the track fills in half tint. `Segments` (`IReadOnlyList<LyraProgressSegment>?`, null by default) stacks several values on the same `Maximum` total, see "Several values out of one total" below. |

Parameters of `LyraText`: `ChildContent` (required) is the text; `Element` (`LyraTextElement`: `Span` by default, `Paragraph`, `Strong`, `Emphasis`, `Small`, `Title`, `Caption`) chooses the element drawn; `Title` (a `strong`) and `Caption` (a `small`) are blocks, for a section title placed above a grid or a list and its caption: the utility margins (`lyra-u-mb-sm`) apply to them without `lyra-u-block` (a heading of the page outline remains a `LyraHeading`); `Truncate` (false by default) keeps the text on one line, cut with an ellipsis when it does not fit.

## Application bar

The pieces of the top bar of the PLAN-004 mockup (`docs/plans/archive/serie-1/PLAN-004-maquette-themes.html`) are in the package, without a host sheet:

- logo and name: `LyraHeader.BrandLogo` and `LyraHeader.Brand`;
- search: `LyraTextBox` with `Icon` (see `docs/form-components.md`);
- bell badge: `LyraButton.Indicator` places a dot of the danger fill at the top end corner of the button, ringed with the surface colour (with the accent on the banner). It is decorative (`aria-hidden`): what it signals goes into the accessible name, for example `Label="Notifications, 3 non lues"`;
- application menu: `LyraAppMenu`, the same in all applications (user and role, rows of the application, language, mode, theme, settings, version and sign-out; see `docs/navigation-components.md`);
- avatar and account menu: `LyraProfileMenu` without `SummaryContent`, with `Initials` and `HeaderContent`, and its `LyraMenuItem` elements with `Icon` (see `docs/selection-components.md`).

```razor
<LyraHeader Brand="Boutique" BrandLogo="img/logo.svg">
    <SidebarToggle>
        <LyraSidebarToggle Controls="menu" Open="open" OpenChanged="@(value => open = value)" Label="Menu" />
    </SidebarToggle>
    <ChildContent>
    <LyraTextBox Type="LyraTextBoxType.Search" aria-label="Rechercher" @bind-Value="search">
        <Icon><LyraIcon Name="LyraIconName.Search" /></Icon>
    </LyraTextBox>
    <LyraButton Variant="LyraButtonVariant.Ghost" Indicator="true" Label="Notifications, 3 non lues">
        <Icon><LyraIcon Name="LyraIconName.Bell" /></Icon>
    </LyraButton>
    <LyraProfileMenu Label="Compte de Camille Martin" Initials="CM">
        <HeaderContent><strong>Camille Martin</strong><span>Administrateur</span></HeaderContent>
        <ChildContent>
            <LyraMenuItem Href="/parametres">
                <Icon><LyraIcon Name="LyraIconName.Settings" /></Icon>
                <ChildContent>Settings</ChildContent>
            </LyraMenuItem>
        </ChildContent>
    </LyraProfileMenu>
    </ChildContent>
</LyraHeader>
```

The layout of the bar (where the search goes, the gap between the actions) remains that of the host.

## Icons

The built-in paths come from the `regular` weight of [Phosphor Icons](https://github.com/phosphor-icons/core) `2.1.1` (MIT), taken as they are, except `ShieldX`: the set has no shield with a cross, its path assembles the outline of `shield-check` and the cross of `x-circle`. The package embeds a chosen catalogue: the paths it draws itself and each icon its applications display, one path per value of `LyraIconName`. The full catalogue is never distributed; an application that lacks an icon adds it to the catalogue, by its name: a value at the end of `LyraIconName` and a line in `src/LyraEuropa.Blazor/Internal/PhosphorIcons.txt` (the name, a tab, the path). That file is embedded in the assembly without its comment lines, in UTF-8, and the package reads it once, at the first rendering of an icon.

For a one-off path, Phosphor or not, the `Glyph` parameter remains available.

```razor
@* An icon from the catalogue. *@
<LyraIcon Name="LyraIconName.Save" Label="Enregistrer" />

@* A one-off path, here a Phosphor icon absent from the catalogue. *@
<LyraIcon Glyph="@Compass" Label="Boussole" />

@code {
    private static readonly LyraIconGlyph Compass = LyraIconGlyph.Phosphor(
        "M128,24A104,104,0,1,0,232,128,104.11,104.11,0,0,0,128,24Zm0,192a88,88,0,1,1,88-88A88.1,88.1,0,0,1,128,216Zm50.34-138.34a8,8,0,0,0-8.68-1.73l-56,24a8,8,0,0,0-4.2,4.2l-24,56a8,8,0,0,0,10.41,10.51l56-24a8,8,0,0,0,4.2-4.2l24-56A8,8,0,0,0,178.34,77.66ZM140,140l-33.42,14.32L120.9,120.9,154.32,106.6Z");
}
```

`LyraIconGlyph` accepts only SVG path data and rejects everything else: a glyph carries an outline, not markup. `LyraIconGlyph.Phosphor` fixes the 256-unit grid of the set; the constructor accepts another square grid.

Measurement of the extra cost of the eleven Phosphor paths, identical WebAssembly publication before and after: **+6656 raw bytes, +1392 bytes once compressed with brotli**, that is +0.9% of the delivered assembly. Move of the catalogue to 86 icons, `LyraEuropa.Blazor.dll` in Release before and after (2026-09-13): **+57,856 raw bytes, +11,318 bytes in brotli** (maximum level), that is +5.9% of the compressed assembly. Move to 162 icons (2026-09-14): the Release assembly measured by `eng/Test-Budgets.ps1` goes from 778,240 to 839,168 raw bytes, **+60,928 bytes**; the brotli size was not measured at that step. Move to 170 icons (2026-09-14): eight more paths; `LyraEuropa.Blazor.dll` of `bin/Release` at 966,144 raw bytes, a measurement that includes everything merged since the previous step and is therefore not comparable with it. A test guard fails if the number of built-in paths differs from that of the values of `LyraIconName`, so that a massive import of the catalogue does not go unnoticed. Move to 232 icons (2026-09-27): twenty-nine audio playback paths for a client application, values added at the end of `LyraIconName`. Move to 243 icons (2026-09-27): eleven more paths for a client application, at the end of `LyraIconName`. Move to 246 icons (2026-10-01): `FileMd`, `FileCsv` and `FileXls`, the format icons of the export bar of `LyraDataGrid` (acceptance review R2-009). Catalogue taken out of the code (2026-09-30, PLAN-010): written as C# literals, the paths cost two bytes per character (UTF-16); as a UTF-8 resource, `LyraEuropa.Blazor.dll` in Release goes from 2,031,104 to 1,900,544 raw bytes with batch 2 (reduced nullability attributes, −42,496 bytes measured separately), that is **−88,064 bytes** for the catalogue. A Deflate-compressed resource saved 63,000 more raw bytes, but reading it loads `System.IO.Compression` in a WebAssembly application (+11,264 bytes in brotli) and the brotli-compressed assembly, which is what the browser downloads, gained only 7,407 bytes: in total the download grew. The resource therefore stays uncompressed; the published `LyraEuropa.Blazor.wasm` goes from 510,061 to 500,585 bytes in brotli, batch 2 included.

## Themes, palettes and density

A **theme** decides the shape: roundings, thickness and relative colour of the borders, shadows and glows, fonts (system stacks or web fonts served by the package, see the Font setting), drawing of the buttons, cards and headings, and the press effect of the buttons. It writes no colour as a literal: a coloured border or glow is expressed relative to a token (`var(--lyra-color-accent)`, `color-mix(...)`), so that it follows any palette. A **palette** decides the colours: accent (and dark accent), success, information, warning, danger, surface and text of both modes. The package factory derives from them the tokens of each mode and moves them until the WCAG ratios are met.

Any palette paints any theme: fifteen themes by fifteen palettes, two hundred and twenty-five combinations, four hundred and fifty token sets with both modes. These numbers are not frozen: the tests and the probes read the catalogue, and one more theme or palette breaks none of them.

The names of the themes, palettes, backdrops and fonts of the catalogue stay in French in all languages: they are the keys of the preferences and of the startup snapshot. Their descriptions (`Description` of `LyraThemePreset`, `LyraThemePalette`, `LyraThemeBackdrop` and `LyraThemeFont`) are texts of the package, translated into the 24 languages (keys `ThemeDescription*`, `PaletteDescription*`, `BackdropDescription*` and `FontDescription*` of `AppStrings`) and read in the current UI culture at each read of the property, so that the shared entries of the catalogue follow the language of each circuit. A preset combined by `With` keeps the translated description of its theme. A description written by the host, in the constructor or by `with { Description = ... }`, is its own and is never replaced. `AddLyraEuropaTextOverrides` does not apply to these descriptions: they are read from the resources of the package, without going through the localizer.

| Theme | Shape signature | Default palette |
|---|---|---|
| Essentiel | A single rounding of 2.5 px everywhere, 1 px border, discreet elevation, sans-serif, headings in 600 | Essentiel |
| Ardoise | Sharp angles, no shadow (cards, buttons, alerts), buttons and headings in spaced capitals | Océan |
| Galet | Pill buttons shaded underneath and laid on a diffuse shadow, large cards without border, neutral edge line and diffuse shadow, rounded font | Forêt |
| Halo | Large roundings, pill buttons, edge line and halo of the cards drawn from the accent, tinted border | Lavande |
| Néon | Short radius, accent glows tight in light and wide in dark mode, 45% accent border, widely spaced capitals | Électrique |
| Papier | Sharp angles, 2 px rules in the text colour, no shadow (cards, buttons, alerts), serifs | Or ancien |
| Rétro | 2 px outlines, hard offset shadows without blur even under the solid alerts, bold capitals | Braise |
| Octet | Sharp angles, stepped frames (cards, buttons, solid alerts), screen font, console headings in capitals | Mono |
| Nénuphar | Asymmetric leaf-shaped corners, soft accent glow, cards without border | Lagune |
| Velours | Cards warmed by the accent, reflection at the top and deep shadow, cushion buttons (lit on top, shaded underneath), headings with serifs | Prune |
| Relief | Neumorphism: surfaces in the colour of the page, pair of soft shadows, light at the top left and dark at the bottom right, sunken press and fields, rounded font | Nuage |
| Givre | Frosted glass: large pastel blotches painted by the scope under the content, drifting slowly, frosted cards (blur and saturation) with a light edge line, top bar and side menu in glass, floating layers and dialog veil blurred, pill buttons | Opale |
| Aplat | Flat design: no shadow or gradient, solid cards without border, pill buttons, a press that only darkens, geometric font | Pastel |
| Épure | Minimalism: sharp angles, thin rules, no shadow, primary action in ink, very large headings in 800, Inter | Encre |
| Trou noir | Both modes, the same lensed hole behind the page whose accretion disk turns slowly (WebGL shader): in dark mode, black page (pure black with Horizon) and disk of light, white at the inner edge then accent colour, buttons that glow with the accent; in light mode, light page and the same disk in ink, colours inverted. Barely veiled cards closed by a thin rule, geometric font | Horizon |

| Palette | Light accent | Look |
|---|---|---|
| Essentiel | `#4340d2` | Indigo in both modes, clear-cut severities |
| Océan | `#0b63ce` | Frank blue on a sea-foam background, navy night in dark mode |
| Forêt | `#2f6f4f` | Fir green on a moss background, undergrowth in dark mode |
| Lavande | `#7c5cbf` | Lavender purple on lilac white, mauve night in dark mode |
| Électrique | `#008c9e` | Electric cyan and purple, ink night in dark mode |
| Or ancien | `#8a6a1c` | Burnished gold on cream paper, warm brown in dark mode |
| Braise | `#c2410c` | Ember orange on a peach background, red glow in dark mode |
| Mono | `#000000` | Pure black and white, only the severities in colour |
| Lagune | `#0e8a7a` | Lagoon turquoise, deep blue-green in dark mode |
| Prune | `#7b2d6e` | Plum and pink, dark velvet in dark mode |
| Nuage | `#2f6bff` | Bright blue on cloud grey, anthracite in dark mode, orange-red for alerts |
| Opale | `#4f46e5` | Frank indigo on pearly white, sky, mint and peach as severities, bluish night in dark mode |
| Pastel | `#b04fd0` | Lilac and pink on white, navy blue in dark mode, sky for information |
| Encre | `#27466f` | Black ink on off-white, a single discreet ink blue |
| Horizon | `#d9660b` | Accretion amber on pure white, absolute black in dark mode |

### Combining a theme and a palette

`LyraThemePresets.All` gives the fifteen themes, each painted with its default palette, Essentiel first; `LyraThemePalettes.All` gives the fifteen palettes. On a `LyraThemeScope`:

- `Preset` alone: the theme with its default palette;
- `Preset` and `Palette`: the shape of the theme, the colours of the palette;
- `Palette` alone: the colours of the palette on the delivered shape;
- neither: the delivered appearance, with no painted token at all (the script is loaded, in `System` mode, only to resolve the mode, see below).

`LyraThemePreset.With(palette)` makes the same combination in code: the tokens of the palette, then `Shape` (the shape, laid on both modes), then `DarkShape` (the settings specific to dark mode, laid on the dark mode only; Galet, Halo, Néon, Papier, Nénuphar, Velours, Relief, Givre and Trou noir raise their cards, shadows or glows there, and Aplat brings its light flat fills closer to the light text; Essentiel, Ardoise, Rétro, Octet and Épure have none). The name and the description remain those of the theme. A preset written by hand (`new LyraThemePreset(nom, description, clair, sombre)`) has an empty `Shape` and an empty `DarkShape`.

```razor
<LyraThemeScope Appearance="LyraAppearance.System"
                Preset="@Halo"
                Palette="@Braise"
                Density="LyraDensity.Compact">
    ...
</LyraThemeScope>

@code {
    private static readonly LyraThemePreset Halo = LyraThemePresets.All.Single(theme => theme.Name == "Halo");
    private static readonly LyraThemePalette Braise = LyraThemePalettes.All.Single(palette => palette.Name == "Braise");

    // Same combination, computed once: Preset="@HaloBraise", without Palette.
    private static readonly LyraThemePreset HaloBraise = Halo.With(Braise);
}
```

The theme repaints only its scope. The values are overrides of the variables of the sheet, written through the CSSOM (`lyra-theme.js`), never through a `style` attribute; the mode follows `Appearance`, and `System` follows the system setting when it changes. Under a theme marked `LyraThemePreset.DarkOnly` (no theme of the catalogue is since 1.7.0; a host can compose one), the scope always paints its dark half, whatever `Appearance` is, and the mode choice of `LyraAppearanceSettings` and of `LyraAppMenu` is locked on Sombre with the mention "This theme is always dark". The shape variables (`--lyra-button-*`, `--lyra-card-*`, `--lyra-heading-*`, `--lyra-border-width`) default to the delivered appearance: an application can also redefine them itself.

### Card edge line (`--lyra-card-border-width`)

The thickness of the card edge line is a public shape hook, which an application sets without any component or parameter. Unset, it equals `--lyra-border-width` (1 px); `0` removes the edge line. Six themes of the catalogue already set it to `0` (Galet, Octet, Nénuphar, Velours, Relief, Aplat, which draw their surfaces without a frame): the token is therefore the edge line of the **surfaces framed like a card**, not that of `LyraCard` alone.

```css
/* Sheet of the application, after that of the package. */
:root,
[data-lyra-theme] {
    --lyra-card-border-width: 0;
}
```

- **Where to set it.** Each theme scope (`[data-lyra-theme]`, hence `LyraThemeScope`) resets the token to `initial`: a rule on `:root` alone does not get past the first scope, hence the double selector above (written after the package sheet, at equal specificity). To remove the edge line only around a part of the page, the rule goes on a host class set on an ancestor of the cards (`.page-sans-liseré { --lyra-card-border-width: 0; }`), with no theme scope between it and the cards. A theme that sets a width itself takes precedence over the application sheet, since it writes it through the CSSOM on its scope.
- **What changes.** The surfaces that read the token: `LyraCard` (and the settings sections, which are one), `LyraAccordion`, the calendar of the date pickers, the frame and the scroll viewport of `LyraDataGrid`, `LyraSpreadsheet` (scroll viewport and formula bar), the body of `LyraGantt`, the editors `LyraHtmlEditor` and `LyraCodeEditor`, `LyraDiffViewer` and the files of `LyraUnifiedDiff`, the frame and the properties of `LyraMindMap`, `LyraLogViewer`, `LyraCodeBlock`, `LyraCodeViewer`, the cards of `LyraKanban` and the elements of `LyraSortableList`. An application that wants cards without edge line but framed grids sets the token to `0`, then gives it back to those surfaces (`.lyra-data-grid__frame, .lyra-data-grid__viewport { --lyra-card-border-width: 1px; }`): each one reads the token on its own element.
- **What does not change.** The tiles (`LyraSettingsTile`, `LyraStatTile`, `LyraNavTile`, `LyraFactTile`), the fields, the dropped files, the header, the menus and the tooltips keep their edge line: they read `--lyra-border-width`, and the colour `--lyra-card-border-color`, shared by all these surfaces, remains a theme token that one does not set to remove a frame. For the settings tiles, `LyraSettingsSection.Flat` (see [layout-components.md](layout-components.md)) removes the frame.
- **Guard.** `CardBorderWidthHookTests` fixes the list of the sheet rules that read the token: adding one requires updating this list and this section.

### Resolved mode

`data-lyra-theme` keeps the requested value (`light`, `dark` or `system`). The scope also carries `data-lyra-theme-resolved`, always `light` or `dark`: the mode actually drawn. In light or dark mode (and under a `DarkOnly` theme, always `dark`), the markup renders it directly; in `System`, only the browser knows the setting, so that `lyra-theme.js` writes it after the render and rewrites it when the system setting changes. A site rule can thus target the drawn mode without copying the system preference:

```css
[data-lyra-theme-resolved="dark"] .app-logo { filter: invert(1); }
```

A light or dark scope without theme, palette, font or snapshot key, and that does not follow `LyraAppearanceState` (at least one appearance parameter written), still loads no script; a scope that follows the system loads `lyra-theme.js` for this attribute alone. A scope that follows the state, the case of a scope set without any appearance parameter, also loads `lyra-appearance.js` at its first render for the text and control size (see "Appearance carried by the package").

### Painting the appearance before Blazor

The theme of a site is carried entirely by the package, first frame included, without any key or script of the application. It is enough to include `lyra-boot.js` once in the `head`, without any attribute:

```html
<head>
    <link rel="stylesheet" href="_content/LyraEuropa.Blazor/lyraeuropa.blazor.css" />
    <script src="_content/LyraEuropa.Blazor/lyra-boot.js"></script>
</head>
```

**Default path: the cache of `LyraPreferences`** (owner's decision of 2026-11-18). The script reads the local copy of the appearance that `LyraPreferences` already holds (`localStorage`, entry `omni:pref:<portée>:omni.appearance`, see [preferences.md](preferences.md), "Boot copy") and sets on `<html>`, before the first frame: `data-lyra-theme`, `data-lyra-theme-resolved` (`System` mode resolved by the system setting), `data-lyra-density`, `data-lyra-backdrop-motion`, `data-oe-text-size` and `data-oe-control-size`, plus the tokens of the resolved half (theme, palette, font, backdrop) and `data-lyra-theme-boot`. The startup screen (outside the Blazor root) and the first page are therefore drawn directly in the saved appearance. The content width is not set on the root: `LyraMain` reads it from the state at its first render.

The tokens are not recomputed: the outermost scope of the page (no scope around it), whether it follows `LyraAppearanceState` or its host binds it, stores at each appearance change, once the preference has been read, a copy of what it painted (same form as the snapshot below, plus `value`, the preference for which it was drawn) in the `Boot` member of that same entry. A copy drawn for another look than that of the entry (changed on another computer since) is discarded: the attributes then come from the preference alone, without the theme tokens. At startup, the copy also paints the outermost scope as soon as it is inserted (if it draws the same half). Handover: in the call that paints its tokens for the first time, or when it stores its copy, the scope calls `LyraBoot.handOverTheme(true)`; `LyraBootSplash` calls `LyraBoot.settleTheme()` when removing the startup screen, so that the copy leaves at the latest with it. No token is duplicated once the scope is in place.

Honest limit: on a **new computer** (or an emptied browser), nothing is stored locally; the first page shows once in the default appearance, then in that of the user as soon as the preference is read (from the database for a signed-in user). The next load is right from the first frame. Without `localStorage` (site data blocked, a read that throws), the script sets nothing and the page starts without error in the default appearance. When the browser holds the entries of several users, the last one drawn or changed is the one set (whoever signs in next sees that look at the first display, then their own). For the first frame and the scope to match, the application renders its scope with the saved choices from its first render (a scope that follows the state does so on its own; a host that binds its own waits for the read, like the layout of the showcase).

**Former form, still honoured: the keys of the host.** The scope that paints the application receives `SnapshotKey`: at each appearance change, it stores in `localStorage`, under that key, a snapshot of what it painted, and the script replays it when it receives the same key (`data-theme-snapshot-key`). A valid snapshot of the host takes precedence over the copy of the package; unreadable or absent, the copy of the package takes over. The simple keys (`data-appearance-key`, `data-text-size-key`...) apply first, then the copy of the package sets the same attributes on top.

```html
<head>
    <link rel="stylesheet" href="_content/LyraEuropa.Blazor/lyraeuropa.blazor.css" />
    <script src="_content/LyraEuropa.Blazor/lyra-boot.js"
            data-theme-snapshot-key="mon-site:theme"></script>
</head>
```

```razor
<LyraThemeScope SnapshotKey="mon-site:theme" Appearance="@Appearance" Preset="@Preset"
                Palette="@Palette" Font="@Font" Density="@Density">
    ...
</LyraThemeScope>
```

Snapshot contract (version 1), a JSON object: `version` (1), `appearance` (`light`, `dark` or `system`, the value of `data-lyra-theme`), `density` (`compact`, `comfortable` or `spacious`), `backdropMotion` (boolean), `light` and `dark` (the tokens of the two halves as the scope sets them, or `null` without theme, palette or font), and, for a scope that follows `LyraAppearanceState` only, `textSize` and `controlSize` (levels 1 to 10, replayed as `data-oe-text-size` and `data-oe-control-size` on the root). Both halves are kept: in `System`, the boot script chooses that of the system setting at load time. A snapshot of another version, unreadable or malformed, is ignored; only the `--*` properties with a text value are set.

At startup, the root receives the attributes of the scope (`data-lyra-theme`, `data-lyra-theme-resolved`, `data-lyra-density`, `data-lyra-backdrop-motion`), the tokens of the resolved half and `data-lyra-theme-boot`, on which the sheet paints the page as the scope paints itself (page background or surface, theme backdrop, text and font). As soon as Blazor renders the scope (identified by `data-lyra-theme-snapshot`, the same key), the same tokens are set on it, if it draws the same half: its first frame is already the saved appearance. In `System`, the copy follows a change of the system setting until the handover. The animated backdrop of Trou noir (WebGL) is drawn only once the scope is active; its CSS fallback backdrop shows until then.

Handover: in the call that paints it for the first time, the scope calls `LyraBoot.handOverTheme()`. The copy leaves the scope at once, then the root as soon as no element matches the `data-theme-hold` selector (by default `.lyra-boot-splash`, the startup screen of the package, painted in the colours of the copy until its removal; an empty value releases immediately; a site that has its own screen gives its selector, for example `data-theme-hold="#app-splash"`). The tokens of the root are removed, `data-lyra-theme-boot` too, and each attribute set takes back its previous value, unless something else changed it in the meantime. `LyraBoot.releaseTheme()` releases everything immediately. No token is therefore duplicated on the root once the scope is in place.

For the first frame and the scope to match, the site renders the scope with the saved choices from its first render: a scope rendered first with the default values takes over with those, and writes a default snapshot until the choices are loaded. Without `data-theme-snapshot-key` or `SnapshotKey`, nothing changes. `lyra-boot.js` also reads, on the keys the host names, the text size and the control size (`data-text-size-key`, `data-control-size-key`, level 1 to 10), set as `lyra-appearance.js` sets them and left in place.

Evidence: `tests/js/boot.test.mjs` (reading of the cache and of the snapshot, malformed values, several users, handover, storage that throws, no writing), `tests/js/preferences.test.mjs` (copy kept in the entry, never returned to .NET), `ThemeScopeBootSnapshotTests` and `ThemeScopeBootCopyTests` (bUnit: snapshot, copy of the outermost scope, handover, contract shared between the scripts and the sheet), and the `boot` part of the script probe (real showcase: each painted frame of the startup screen and of the first page recorded from the first one, see [testing.md](testing.md)).

### Relief, Givre, Aplat, Épure and Trou noir

The first four take up the spirit of four interface styles (neumorphism, frosted glass, flat design, minimalism), redrawn with the tokens of the package; Trou noir is a black page lit by an accretion disk in the colours of the accent.

Relief, Givre and Aplat are marked **contrast not guaranteed** (owner's decision of 2026-09-28): their style takes precedence over the contrast thresholds. The reason is declared in the catalogue (`ThemeDefinition.ContrastWaiver`) and exposed by `LyraThemePreset.ContrastWaiver`, which the showcase displays under the preview. These themes are still measured: `ThemeContrastMatrixTests` writes their gaps in the test output instead of failing, and the contrast probe counts them under `acceptedContrastWaiver`. Only the focus ring is never covered: it stays solid and at 3:1 at least in all themes and with all palettes (`ThemePaletteTests`). The text and the border of a focused control follow the waiver like the other states (decision of 2026-09-28). The list of the marked themes is frozen in the test: marking one more is a deliberate change, and the delivered appearance (Essentiel) cannot be marked. An application that must guarantee contrasts chooses an unmarked theme. Épure and Trou noir keep the full guarantees.

They read fourteen hooks of the sheet, neutral for any other theme and reset to zero on each scope (`[data-lyra-theme]`) so that a nested scope does not inherit them:

- `--lyra-backdrop`: image layers painted by the scope behind all its content, fixed to the window (`none` by default). Givre lays on it four very large blotches as radial gradients without a hard core, sized on the window so as to overlap under the content: `--lyra-backdrop-middle` (the accent), `--lyra-backdrop-start` (information), `--lyra-backdrop-end` (success) and the glow `--lyra-backdrop-glow` (warning in light mode, danger in dark mode), on a background that slides from the page towards information. Trou noir lays on it, for a browser without WebGL, the horizon in the colour of the page, a thin photon ring (`--lyra-backdrop-disk`, 9% of the text) and a halo (`--lyra-backdrop-halo`, 2% of the text), at the top right, where the shader draws the hole. The contrast checks measure each `--lyra-backdrop-*` stop that the backdrop names;
- `--lyra-scope-motion`: the animation of this backdrop (`none` by default), described under "Animated backdrop";
- `--lyra-scope-canvas`: a backdrop that a CSS background cannot draw (`none` by default); Trou noir lays `black-hole` on it (and `white-hole` in light mode), Étoiles `pixel-stars`, and the scope then renders under its content a `canvas` (`lyra-theme-scope__canvas`) drawn by `lyra-black-hole.js` (WebGL) or `lyra-pixel-stars.js` (2D canvas), the CSS backdrop remaining visible without a canvas;
- `--lyra-shell-background`: background of the top bar (`.lyra-header`) and of the side menu (`.lyra-sidebar__panel`), falling back to the surface of the page. Givre lays a translucent glass on it, so that the colour field runs from one edge to the other; the bar and the menu then carry the same frosting as the cards (a `::before` at `z-index: -1` that applies `--lyra-card-filter`), and a theme that sets this hook therefore also sets `--lyra-card-filter`. A side menu opened as an overlay, outside this frosting, takes the dense glass of the dialog (`--lyra-dialog-background`);
- `--lyra-card-filter` and `--lyra-scope-isolation`: the frosting of the cards, in a single hook (`none` and `auto` by default). Every surface painted with the card background (card, statistic tile, settings tile, appearance row, choice card, file of an upload) is positioned and carries a `::before` pseudo-element stretched under it, at `z-index: -1`, which applies `--lyra-card-filter` as `backdrop-filter`; Givre lays its frost on it and makes the scope a stacking context (`--lyra-scope-isolation: isolate`). The pseudo-element blurs and saturates the backdrop, and the card lays on top its translucent fill, its edge line and its reflection. The filter is never set on the card, which would become the containing block of the fixed tooltips, menus and popovers it contains, and the card creates no stacking context, so that its popovers always go above the following cards;
- `--lyra-input-shadow`: shadow of the fields (`.lyra-input`, `.lyra-password`), kept under the focus ring; Relief hollows its fields with it;
- `--lyra-input-border-color` and `--lyra-input-background`: border and background of the same fields (the border and the surface of the palette by default); Relief erases the border, Givre makes the background translucent;
- `--lyra-grid-background`: background of the frame of a grid, falling back to `--lyra-card-background`; Aplat keeps the surface of the page there, Givre a glass denser than its cards, read row by row;
- `--lyra-alert-shadow`: shadow of a solid alert, falling back to the relief and the coloured glow of the package. A solid alert takes the shape of its theme: Ardoise, Papier, Aplat and Épure, drawn without shadow, erase it; Rétro puts its hard offset shadow there and Octet its stepped frame. The radius follows the same rule through `--lyra-alert-radius` (shape token, 2.5 px as delivered): every theme that rounds its cards by at least 0.5 rem, or that has sharp angles, sets the radius of its alerts (`ThemeFieldMotionTests`);
- `--lyra-alert-fill-opacity`: share of the fill of a solid alert (100% by default); Givre brings it down to 82%, so that the backdrop can be made out through the alert, tinted glass under a light edge line;
- `--lyra-scrim-filter`: filter of the veil of a dialog (`.lyra-overlay`, `none` by default); the veil covers the whole window, so a filter on it moves no fixed descendant; Givre blurs the page under a light veil there (`--lyra-color-overlay` at 22% black in light mode);
- `--lyra-dialog-background`: background of the dialog, falling back to `--lyra-card-background`; Givre, whose cards are translucent, gives it a dense glass laid on the blurred veil, and Aplat, whose cards are a flat colour, gives it back the surface of the page. A non-modal window has no veil under it: its background is laid on the opaque surface of the page, so that the page cannot be read through it.

Without `backdrop-filter`, a translucent floating layer falls back to the opaque surface (`@supports not`).

#### Backdrops (`LyraThemeBackdrop`)

The backdrop drawn behind the page is an appearance setting, like the palette (acceptance review R1-2, owner's decisions of 2026-11-12). `LyraThemeBackdrops.All` is the catalogue: `LyraThemeBackdrops.None` ("None", the plain page) first, then Givre (the orbiting pastel blotches), Trou noir (the accretion disk), Quadrillage, Ricochets, Bokeh, Horizon, Aquarelle, Rayons and Étoiles (see the list below), Nénuphar (water reflections and drifting leaves), Velours (a moiré reflection on a drape), Relief (rippling contour lines), Aplat (floating Memphis-style pastel shapes) and Épure (a screen of dots that pulses gently). Each theme has its default backdrop, `LyraThemePresets.DefaultBackdropFor` (acceptance review R1-3, approved by the owner on 2026-11-12): Givre, Trou noir, Nénuphar, Velours, Relief, Aplat and Épure their own, Ardoise Quadrillage, Galet Ricochets, Halo Bokeh, Néon Horizon, Papier Aquarelle, Rétro Rayons and Octet Étoiles; Essentiel is on "None". All themes offer all the backdrops, Essentiel included (owner's decision of 2026-11-12, which replaces that of R1-2 where Essentiel offered none): `LyraThemePresets.BackdropsFor` returns the whole catalogue, and "None" remains the default of Essentiel, suffixed "(default)" in the list. A theme of the catalogue carries the tokens of its backdrop (`LyraThemePreset.Backdrop`), so that its default rendering is the previous one; `LyraThemePreset.With(LyraThemeBackdrop)` removes the tokens of the carried backdrop then sets those of the other, and `LyraThemeScope.Backdrop` (null: the backdrop of the theme) does so for the scope. Under "None", the theme keeps all the rest of its shape (the frosting of Givre, the deep page of Trou noir) on the plain page. Without a chosen theme (`Preset` null, "Essentiel (default)"), the scope still draws the chosen backdrop: it then writes only the tokens of that backdrop, so that the default theme remains that of the style sheet, with the token overrides of the host.

The appearance window shows the "Background" row when the host binds `BackdropChanged` (`LyraAppearanceSettings` passes it on): a list of the catalogue, the backdrop of the theme suffixed "(default)" like the palettes, "None" translated into the 24 languages, and the "Default" button. The "Animation" switch has its own row under that of the backdrop. A new theme resets the backdrop to that of the theme (`null`), like the palette and the font; "Reset all" too. The choice is kept by name in the preference (`backdrop`, `LyraAppearanceState.Backdrop`, `SetBackdropAsync`); an absent or unknown name keeps the backdrop of the theme. The startup snapshot (`SnapshotKey`) replays the painted tokens, backdrop included.

The seven backdrops of acceptance review R1-3, each the default backdrop of its theme. All move through the single mechanism of the scope (`--lyra-scope-motion`), so the "Animation" switch and `prefers-reduced-motion` freeze them; all are drawn from the tokens of the palette and tinted at most by what the readability thresholds allow (see below):

- Quadrillage (Ardoise): an architect's grid, a 1 px rule every 24 px and a more marked one every 96 px, sliding diagonally, one large square in 90 s. CSS only: four repeated linear gradients whose first stop is offset by `--lyra-scope-sweep`.
- Ricochets (Galet): three pebbles skipping, each sending concentric waves (information, the accent for the third one) that widen and fade, one step apart per cycle of 90 s. CSS only: one radial gradient per pebble, whose rings read `--lyra-scope-sweep` for their radius and strength (zero at birth and at the end, without a jolt).
- Bokeh (Halo): eight blurred discs of light (accent, information, success, warning) that breathe and drift on small orbits, a cycle of 120 s. CSS only: radial gradients whose position and radius read `--lyra-scope-turn` by integer multiples.
- Horizon (Néon): a synthwave grid in perspective that runs towards a luminous horizon, one row per second, a cycle of 90 s. CSS only: the fan of the verticals is a repeated conic gradient that converges at the horizon, the fourteen horizontals are placed according to the square of their depth and slide with `--lyra-scope-sweep`, a haze in the colour of the page hides the fan above the horizon and melts the grid into it. A CSS background has no perspective: this one is drawn, not projected.
- Aquarelle (Papier): four ink blotches spreading like watercolour, born small and pale, widened then faded, offset by a quarter of a cycle (120 s). CSS only: pairs of radial gradient ellipses whose size and strength follow `--lyra-scope-sweep` brought back to their phase (`mod()`), the strength being sin(pi p).
- Rayons (Rétro): the rays of a seventies sun, twenty-four sectors of the accent around a warm disc, fading before the edges and making one turn in 120 s. CSS only: a repeated conic gradient whose starting angle is `--lyra-scope-turn`.
- Étoiles (Octet): pixel stars (2 px squares) that twinkle in steps and scroll in three layers of different speeds, downwards and to the left (parallax). A CSS background cannot draw squares aligned on a grid or a twinkle specific to each star: a 2D canvas (`lyra-pixel-stars.js`, 30 frames per second, paused when the page is hidden, one frame if motion is off) draws them in the colours of two stops of the CSS backdrop (`--lyra-backdrop-star`, `--lyra-backdrop-spark`) and never lighter; without a canvas, a few fixed stars in CSS.

Adding a backdrop:

1. a file `src/LyraEuropa.Blazor/Internal/Theming/Backdrops/<Nom>Backdrop.cs` that exposes a `BackdropDefinition`: the name (in French, never translated, like the theme names: it is the key of the preference), the resource key of its description (`BackdropDescription<Nom>`, added to `AppStrings.resx` and to its 23 translations), the tokens of both modes (`Shape`) and those of the dark mode only (`DarkShape`);
2. a line in `BackdropCatalog.All`, then, for the theme that carries it by default, `DefaultBackdrop: "<Nom>"` in `ThemeCatalog`. Nothing else: the window, the preference, the snapshot and the showcase take it from the catalogue;
3. the drawing: `--lyra-backdrop` (image layers, fixed to the window by the scope) and its `--lyra-backdrop-*` stops, which the contrast checks measure. The colours come from the tokens of the palette (`var(--lyra-color-*)`, `color-mix`), never from a literal colour, apart from neutral black and white. A rule that the tokens cannot carry (its own `@keyframes`) goes into a sheet of `src/LyraEuropa.Blazor/Styles/`;
4. the motion: `--lyra-scope-motion: lyra-scope-turn <N>s linear infinite` (never less than a minute) and `var(--lyra-scope-turn)` (an angle, 0 to 360 degrees per cycle) or `var(--lyra-scope-sweep)` (a number, 0 to 1 per cycle, for what slides or spreads) read in `--lyra-backdrop` (or, for shapes laid as tiles, in `--lyra-scope-backdrop-position`), so that the backdrop at the end of the cycle is that of the start (integer multiples of the angle, offset of a whole period, zero strength at both ends). The "Animation" switch (`data-lyra-backdrop-motion="off"`) and `prefers-reduced-motion: reduce` then freeze the backdrop without other code; a still backdrop does not set `--lyra-scope-motion`, and the switch is not shown;
5. a backdrop on a canvas: `--lyra-scope-canvas: <genre>` in the tokens and `CanvasScript` (the internal path of a script module of the package) in the definition. The module exports `start(canvas, scope, motion)` (returns `true` if it draws), `refresh(canvas)`, `stop(canvas)` and `sweep()`, reads its colours in the computed tokens of the scope, draws a single frame when `motion` is `false` or motion is reduced, and touches the DOM only through the canvas API and the CSSOM (strict CSP: no `style` attribute, no injected sheet, no inline script). The CSS backdrop remains the fallback without a canvas (without WebGL for Trou noir); the scope is isolated while the canvas draws.

A backdrop made of shapes or screens gives each layer of `--lyra-backdrop` its own tile through three lists with one entry per layer: `--lyra-scope-backdrop-size`, `--lyra-scope-backdrop-position` (which may read the angle, hence registered as non-inherited like `--lyra-backdrop`) and `--lyra-scope-backdrop-repeat`. The scope reads them in `background-size`, `background-position` and `background-repeat` (`auto`, `0% 0%` and `repeat` without them, the drawing of Givre and of Trou noir is unchanged); Aplat lays one tile per shape, without repetition, floating on its own orbit, Épure the mesh of its two dot screens.

Each theme and backdrop pair is measured by `ThemeContrastMatrixTests.Text_reads_on_every_stop_of_every_backdrop_under_every_theme`: each theme, Essentiel included, on each backdrop, with each palette, in light and in dark mode. The text, the muted text and the strong accent must read at 4.5:1 on each stop and on the card laid on it, except under a theme marked "contrast not guaranteed" or for the backdrop of a marked theme (Givre, Relief, Aplat), whose stops are the marked style itself; a backdrop that fails is fixed with a lighter field, never with a lower threshold. This is what bounds the tint of the backdrops: at most 9% of the accent in light mode and 13% in dark mode, for example. The frame (the border at 1.7:1 at least on the stop, the solid neutral badge on the card) is measured too, but written in the test output as an accepted gap pending the owner's decision: the borders of the palettes are barely above the threshold on the page (Essentiel palette, white surface, in light mode: 1.71), so that any visible tint brings them below. Only Trou noir on its own backdrop keeps this strict check.

#### Animated backdrop

All the drawn backdrops move (owner's decision of 2026-09-30 for Givre and Trou noir, extended to the twelve backdrops of acceptance review R1-3 on 2026-11-12, frozen in `ThemeFieldMotionTests` for the themes on their own backdrop: a theme without a backdrop does not move). The motion of the CSS backdrops is pure CSS, without script; that of Étoiles is drawn by `lyra-pixel-stars.js` (2D canvas, see its description); that of Trou noir is drawn by `lyra-black-hole.js` (WebGL, 30 frames per second, paused when the page is hidden, a single frame if `BackdropMotion` is off or if motion is reduced, the setting being followed when it changes; a WebGL that the browser reports as slow, software-rendered, keeps the CSS backdrop, and three frames in a row spaced by more than 100 ms switch to the still frame). For the CSS backdrop:

- the sheet registers an angle, `@property --lyra-scope-turn` (`<angle>`, not inherited, `0deg`), and a number, `@property --lyra-scope-sweep` (`<number>`, not inherited, `0`), which a same `lyra-scope-turn` animation drives to 360 degrees and to 1; `--lyra-backdrop` is registered as non-inherited too, so that neither the angle, nor the number, nor the backdrop is recomputed on each element of the scope at each frame;
- the scope carries `animation: var(--lyra-scope-motion, none)`; a backdrop that moves sets `--lyra-scope-motion: lyra-scope-turn <N>s linear infinite` (from 90 to 120 s, never less than a minute) and reads `var(--lyra-scope-turn)` or `var(--lyra-scope-sweep)` in its `--lyra-backdrop`: the orbit of the blotches of Givre, the sliding of the grid of Quadrillage;
- the backdrop stays still, angle at zero, when `LyraThemeScope.BackdropMotion` is `false` (the scope sets `data-lyra-backdrop-motion="off"`) and always under `prefers-reduced-motion: reduce`. A browser without `@property` also keeps the backdrop still.
- a rendering engine too slow to move it freezes it too: the CSS backdrop is repainted in full at each frame, and without a graphics processor a frame took from 130 to 500 ms at 1440 x 900 (Edge without GPU, 2026-11-24), delaying the clicks and keystrokes of the page by as much. As for the canvas of Trou noir, three frames in a row spaced by more than 100 ms and `lyra-theme.js` sets `data-lyra-backdrop-slow` on the scope, which the sheet freezes for the life of the scope; the time spent with the page hidden does not count.

`BackdropMotion` is `true` by default. `LyraAppearanceWindow` and `LyraAppearanceSettings` expose `BackdropMotion` and `BackdropMotionChanged`: the "Animation" row (a switch, text in the 24 languages) is always shown as soon as the host binds the change; on a backdrop that does not move ("None" for example), the switch is disabled and shown as false, without touching the stored value, which reappears on the next backdrop that moves (owner's decision of 2026-11-12, acceptance review R1-4). The host stores the value and hands it back to its scope. Without a binding, the value goes into `LyraAppearanceState`.

```razor
<LyraThemeScope Preset="@_preset" BackdropMotion="@_backdropMotion">
    <LyraAppearanceSettings @bind-Preset="_preset" @bind-BackdropMotion="_backdropMotion" />
</LyraThemeScope>
```

Cost measured in the showcase on 2026-09-30 (Personnalisation page, 1440 x 900, 180 frames): median frame at 6.9 ms with and without motion under Givre; style recalculation of 0.16 s in motion against 0.05 s at rest under Givre, 0.125 s against 0.052 s under Trou noir.

The five backdrops of acceptance review R1-3 are drawn in CSS only (no script, no canvas: a gradient is enough) and moved by the angle, one turn in 120 s; all their colours are `color-mix` values of the palette tokens, in light and in dark mode:

- Nénuphar: the water is a wash from the information blue towards the accent; three families of thin light rings (`repeating-radial-gradient`), centred on wandering points and whose step breathes by a few pixels, cross in a net of light like caustics; four water lily leaves (green ellipses with a pale edge line) drift on a small orbit.
- Velours: a drape of the accent made of two sets of vertical folds of different widths that sway, under two lattices of thin lines (5 and 5.4 px) whose angle breathes by one or two degrees, their beats being the moiré of a silk, and a wide diagonal reflection that sweeps the fabric.
- Relief: a topographic map, three hills of elliptical contour lines (a firmer index line every five for two of them) on a veil of accent that rises towards the summit; the summits wander and the step of the curves breathes, so that the relief ripples.
- Aplat: ten Memphis-style pastel shapes (discs, rings, triangles, a plus sign, a half-disc, a row of dashes, a square), eleven layers (the plus sign takes two), each in its tile (`--lyra-scope-backdrop-size`, without repetition) that floats on its own orbit (`--lyra-scope-backdrop-position`), one tint of the palette per shape.
- Épure: a screen of very fine dots in two meshes (14 and 42 px), whose radius swells and shrinks by a few tenths of a pixel, the two meshes in opposite phase, one breath in twenty seconds; no luminance variation anywhere near three per second.

Nénuphar, Velours and Épure carry no contrast waiver: their backdrop stays under the thresholds of `ThemeContrastMatrixTests` (the `--lyra-color-border` stroke at 1.7 on each stop, the text at 4.5). The edge line of the palette is already at the floor of 1.7 there on a white page, no backdrop tint could have been darker than the page; these three themes therefore harden the edge line (40% of the text on the page in light mode, 36% in dark mode, like Trou noir), which leaves the stops room to be tinted from 8 to 15%.

The design stance of each one (below the thresholds for the first three):

- Relief: cards, fields and secondary button have the colour of the page and stand out only through a pair of marked soft shadows (light at the top left, dark at the bottom right, the dark one drawn from the darkened page); the fields no longer have a border and are hollowed by inner shadows, the press becomes sunken. In dark mode, the same logic on the anthracite of the palette.
- Givre: airy frosted glass. In light mode, four very large pastel blotches (lavender, sky, mint, peach) on a cold white, overlapping under the content instead of staying in the corners; in dark mode, deeper blotches on a bluish night, the warm glow taking the tint of danger, an aurora. Each blotch drifts on a small orbit, one turn in two minutes. The top bar and the side menu are of the same glass. The accent remains a single frank and deep colour, which stands out from all the tints of the backdrop. The cards are really frosted: the backdrop is blurred and saturated under them (see the hooks above), then the card lays a translucent milky fill, a 1 px light edge line, a reflection at the top and a large soft shadow; the fields, the secondary button and the grids are of the same glass, denser for the grids. Freed from the thresholds, only the focus ring remains guaranteed; the muted text is one notch lighter than the text and remains readable by eye on the blotches.
- Aplat: the cards are a solid flat fill of the accent, the primary button a light badge of the accent in almost black ink, the secondary button a flat fill of information, the grids and the dialog remain panels of the page, ringed like the menus with a flat 1 px rule that sets them off from it, and the solid alerts lose their glow; the muted text remains that of the palette.
- Épure: the primary action is drawn in the ink of the text, its hover takes the strong accent of the palette, the only touch of colour along with the links and the current tab.
- Trou noir: both modes (owner's decision of 2026-10-09; it used to be always dark). In dark mode, the page is the dark surface of the palette and nothing else (pure black with Horizon). In light mode, the page is the surface mixed with white (75% surface) and the shader draws the same hole inverted: it receives the text and the accent inverted and removes its light from the page instead of adding it, so that the image is that of the dark mode inverted, in ink on the page; the cards there are the surface at 78% opacity, the rule 40% of the text, the stops of the CSS backdrop being closer to it on a light page. The cards are a veil of 4% of the text closed by a thin rule, so that the backdrop shows through; grids and dialogs are opaque, one notch above the page. At the top right, a lensed black hole: the accretion disk, tilted, passes in front of the horizon and its far side forms an arc above and a ring below. The gas is white at the inner edge (text colour), then the accent colour, then ember at the rim; it winds in filaments streaked with dark dust, bathes in a halo, and a few pale stars can be seen around. Its light softens without saturating and stays below 50%; this layer is not measured by the contrast tests. The rule is firmer than that of the palette (36% of the text) to hold its floor on the stops of the CSS backdrop.

### The delivered appearance

Without `LyraThemeScope`, or with a scope without theme or palette, the page has the look of the Essentiel theme with the Essentiel palette. These tokens are not written by hand: they are generated by the factory between the `lyra:theme-tokens` markers of the sheet, for light (`:root`, `[data-lyra-theme="light"]`), dark and system mode, and `ShippedThemeTokensTests` rejects any manual edit. Each colour token therefore has its dark value.

### Colour tokens

Each severity (success, information, warning, danger) and the accent have a text token (`--lyra-color-X`, held at 4.5 on the page and on its pale `-subtle` tint) and a fill token (`--lyra-color-X-fill`, with `-fill-hover`, `-fill-active` and its ink `--lyra-color-on-X-fill`): the fill moves only up to 3 against the page, and it is the ink laid on it that is pushed to 4.5, so that the brand colour remains recognisable. The intents additionally have their solid backgrounds: `--lyra-color-info-bright` and `--lyra-color-success-bright` with the ink `--lyra-color-on-bright`, `--lyra-color-warning-deep` and `--lyra-color-danger-deep` with `--lyra-color-on-deep`, each with its hover and its press. The secondary button reads `--lyra-color-neutral-fill`. The solid badge has its own tokens, `--lyra-badge-solid-fill-<ton>` and `--lyra-badge-solid-ink-<ton>` for `neutral`, `accent`, `info`, `success`, `warning` and `danger`: a single ink per mode (`#111111` in light, `#ffffff` in dark) on a background derived from the palette so that this ink is read on it at 4.5:1. The usage rule is in [ui-conventions.md](ui-conventions.md). `ThemeContrastMatrixTests` checks 64 pairs on each of the sets of the catalogue (450 on 2026-09-30; 4.5 for a text, 3 for a fill or the accent against the page, floor of 1.7 for a border), and, for a theme that paints a coloured backdrop (Givre, Trou noir), the text, the muted text and the strong accent on each stop of that backdrop and on the translucent card laid on it.

The relief tokens depend on the mode, not on the palette: `--lyra-elevation-shadow` and `--lyra-elevation-shadow-soft` colour the shadows of the package (buttons, header, sidebar, alerts, frozen columns of the grid; 22% and 12% black in light mode, 60% and 40% in dark mode). `--lyra-elevation-highlight` (7% white in dark mode, transparent in light mode) is the reflection of the top edge of the buttons: the first layer of `--lyra-button-shadow` by default, and that of the icon disc of the tiles. A reflection on the top edge is not a bar on the left: the rule on edge lines does not forbid it.

### Density

`LyraDensity` has three values: `Compact`, `Comfortable` (by default) and `Spacious`. `LyraThemeScope.Density` sets the whole scope; `LyraCard`, `LyraAlert`, `LyraTabs`, `LyraPanelMenu`, `LyraProfileMenu`, `LyraContextMenu` and `LyraSettingsTile` have their own `Density`, null by default to inherit, which takes precedence for the component and everything it contains. `LyraDataGrid.Density` does the same (null by default, it follows the theme scope). Density is a `data-lyra-density` attribute that sets inherited tokens (control height of 1.5, 1.75 or 2.125 rem, that is 24, 28 and 34 px, margins, calendar cells, size of the checkboxes, switches and alert icons, and `--lyra-tile-height`, the height floor of a row of `LyraTileGrid` with `UniformSize`: 8.5, 10 or 11.5 rem), read by each component that has its own size. The minimum width of a column of these grids, `--lyra-tile-min-width` (18 rem), does not follow the density: it is a token of the application on `:root` (see [layout-components.md](layout-components.md), "Tile rule").

### Reusable appearance settings

`LyraAppearanceSettings` carries inline the light/dark/system mode (segmented radio group), then a
"Theme, palette and sizes" row whose Modifier button (`Primary`, the main action of the row)
opens the appearance window, without veil and movable. The font is set only in this window,
when the host binds `FontChanged` (acceptance review, points 84 and 92); the mode is repeated there. `WindowOpen` and `WindowOpenChanged` follow
the opening of this window, which allows the host to remove its menu veil, if any.
This window is also a component, `LyraAppearanceWindow`, which a host opens from its own menu
entry ("Theme") through `Open`/`OpenChanged`. Presented as "video game options" (acceptance review R1-1): a narrow
column (40rem, never more than the screen), one row per setting, the short label at the start and the setting over all the remaining
width, under three titled sections (a real `h3` heading names each group), in reading and tab order.
Style: the mode (first row, three joined icon buttons, locked on dark under a `DarkOnly` theme), the theme, the palette, the backdrop,
then the animation of the backdrop (switch on its own row, label "Animation"). Texte: the font and the size. Disposition: the density,
the controls and the width. The structure is the same on a phone: the label column (9rem at most) and that of the settings are shared
by subgrid, and the label icons give way to the setting under 40rem. The rows that have a default value carry a reset
icon button (name and tooltip "Default"); the size scales are set by a slider framed by the minus and plus buttons, the percentage drawn at the end of the slider (75% to 131%, 100% at
level 5, the steps of `data-oe-text-size` and `data-oe-control-size`), then the reset. Whatever the theme, the window never scrolls horizontally: a theme that widens its buttons (Rétro: capitals, weight 800, offset shadows) wraps the control row of a setting to the next line (the list takes the remaining width, down to 8rem, and the reset button keeps its own), and the two groups of the footer (Aléatoire and Tout par défaut on the left, Restaurer and Valider on the right) share the line and, when they do not fit in it (Octet: spaced capitals, screen font), the second goes under the first as a second row in which each button stretches to the width of the row; a label wider than its whole row wraps inside its button, without leaving the frame. In the footer of the window, the "Random" button draws a theme other than the current one and, if the
palette is bound, a palette other than the one in force, and likewise a font if it is bound (`PresetChanged`, `PaletteChanged`, then
`FontChanged` with `null` for a font chosen for the former theme), then, if `BackdropChanged` is bound, a backdrop other than the one in force among those the new theme offers, "None" included (`BackdropChanged` receives `null` when the draw is the backdrop of the theme); never the mode, the density, the sizes or the width; then come "Reset all", then "Restore" (`Secondary`, cancelling is not destructive) before "Apply" (`Primary`). 
When the host binds appearance parameters, each row appears only if it binds its change
(`AppearanceChanged`, `PresetChanged`, `PaletteChanged`, `FontChanged`, `BackdropChanged`, `TextSizeLevelChanged`, `DensityChanged`,
`ControlSizeLevelChanged`, `FullWidthChanged`, `BackdropMotionChanged`); the "Animation" row is disabled and shown as false on a backdrop
that does not move (see "Animated backdrop"), and a section appears only if one of its rows appears. Each row with a list or a scale is a group named by its label; the slider of a scale carries the same name and states the percentage, and the minus and plus buttons
of a scale carry distinct names.
The "Width" row (`FullWidth`, `FullWidthChanged`, acceptance review R1-1) chooses between "Centred"
(`false`, by default) and "Full width" (`true`). The component only raises the choice: the host
keeps its own centred column and passes `LyraLayoutWidth.FullWidth` to `LyraMain.ContentWidth` when
`FullWidth` is `true`, for example
`ContentWidth="@(fullWidth ? LyraLayoutWidth.FullWidth : LyraLayoutWidth.Content)"`. An application that does not bind
`FullWidthChanged` but binds others does not see the row and keeps its layout; without any binding, the window follows `LyraAppearanceState` and the width applies by itself to the outermost `LyraMain` (see "Appearance carried by the package"). "Reset all" restores
the default width of the application, `DefaultFullWidth` (`false`, "Centred", by default; `true` for a full-width application), "Restore" the width at opening. `LyraAppearanceSettings` passes these three parameters on to
its window.
In both components, choosing a theme raises `PresetChanged` then `PaletteChanged` and `FontChanged`
with `null` for a palette or a font chosen for the previous theme: the new theme is displayed
with its own, the host only stores what it receives.
In `Compact`, labels and controls align on two columns and the appearance row reads "Theme
and sizes" followed by a summary ("Essentiel · Texte 5 · Confortable", control size included when
the host binds it).
The measurements of the window are captured at opening (`FreezeScale`): the controls remain stable
during the changes of size and density, then take the new scale at the next
opening. The rest of the application keeps its active scale. A new theme, a new palette
or a new font make these measurements be taken again, at the scale of the moment: the labels change
font, case and spacing, and a width captured for the former theme would clip them.
The reference theme and palette are named "Essentiel"; hosts that stored the former name "Default"
must treat it as an alias when restoring their preferences.
Density is a `LyraDensity` (`Density`/`DensityChanged`), chosen in a segmented radio group
(Compact, Comfortable, Spacious), which the host passes as is to `LyraThemeScope.Density`. The text size
and the control size offer levels 1 to 10, set by a slider (`LyraSlider`, one step per level) framed by the minus and plus buttons, with the percentage
drawn (level 5, the default, is 100%; each level adds or removes 6.25 points, from 75% to 131.25%): a row fits on a
single line. The saved values remain the levels 1 to 10, with the same meaning. The control receives the values and emits their changes; the application keeps
the responsibility for storage and applies them to its scope when it binds these parameters; otherwise `LyraAppearanceState` keeps and applies them. The reset icon buttons ("Default") restore the initial
value of their row, "Reset all" all of them at once: it raises each bound change, including `PresetChanged` (with `null`) even if the theme is already the default one, so that the host that clears its own additions on a theme change really resets everything (owner's decision of 2026-11-12, R1-7), and the button stays enabled at the default values. The footer of the window places "Random" and "Reset all" on the left,
"Restore" (grey, `Secondary`: cancelling is not destructive) then "Apply" (blue) on the right. The changes apply live during
the trial; "Apply", the cross and Escape close while keeping the appearance tried, only "Restore"
brings back the appearance in force at opening (mode included) before closing (acceptance review, point 88).
The Font setting offers the ten fonts of `LyraThemeFonts.All`: six system stacks and four free
web fonts (Inter, Lexend, Source Serif 4, JetBrains Mono, OFL 1.1) served by the package from `fonts/`, with system fallback;
that of the theme is marked "(default)" and `LyraThemePresets.DefaultFontFor(preset)` provides it.
`Font` and `FontChanged` drive it, `LyraThemeScope.Font` applies it to the text and headings of the scope.
The palette of the theme is named in the selector, for example "Océan (default)" for Ardoise;
`LyraThemePresets.DefaultPaletteFor(preset)` provides this value. `Compact` shrinks the panel for
a header menu. The text size is driven by the font tokens
of the site; the component does not modify the document root behind its host's back (only a `LyraThemeScope` that follows `LyraAppearanceState` sets it, see below). To reproduce
the scale of a client application without CSS specific to the application, the host sets `data-oe-text-size` (1 to 10) on
`<html>`: the OE sheet then applies 75% to 131.25% to the root size, 5 being 100%.
The module `./_content/LyraEuropa.Blazor/lyra-appearance.js` exposes `setTextSizeLevel(level)` and
`clearTextSizeLevel()` to set or remove this attribute. The control size follows the same
principle: `data-oe-control-size` (1 to 10) on `<html>` sets `--lyra-control-scale` from 0.75 to 1.3125,
which `--lyra-control-height`, `--lyra-control-font` and `--lyra-button-pad-x` read in the three
densities, without touching the text of the page; `setControlSizeLevel(level)` and
`clearControlSizeLevel()` set or remove it. When the host binds appearance parameters, the window shows this setting only
if it provides `ControlSizeLevelChanged`, since it is the one that applies it; a window that follows `LyraAppearanceState` always shows it. The demo of the package applies
the chosen level and removes it when leaving the page; a live preview also shows the selected theme,
palette and density, next to the examples of fixed combinations.

### Appearance carried by the package (`LyraAppearanceState`)

`LyraAppearanceState`, a scoped service registered by `AddLyraEuropaBlazor`, holds the appearance of
the user (mode, theme, palette, font, density, animated backdrop, text size, control size,
content width) and keeps it as a preference of `LyraPreferences`, under the key
`LyraAppearanceState.PreferenceKey` (`omni.appearance`): versioned JSON, the enumerations and the
catalogue entries by their name (`{"version":1,"appearance":"Dark","preset":"Givre","palette":null,…,"textSize":5,"controlSize":5,"fullWidth":false}`).
A name the catalogue does not have, an unknown enumeration value or a level outside 1 to 10 keeps the
default of that setting alone; an unreadable value keeps them all. The defaults are those of the parameters
of the components (system, Essentiel, `Comfortable`, animated backdrop, levels 5, centred column), so that
an application that moves to the service sees nothing change as long as the user chooses nothing.

Members: ten read properties (`Appearance`, `Preset`, `Palette`, `Font`, `Backdrop`, `Density`,
`BackdropMotion`, `TextSizeLevel`, `ControlSizeLevel`, `FullWidth`), `LoadAsync(CancellationToken)` which
reads the preference, one write method per setting (`SetAppearanceAsync` … `SetFullWidthAsync`) and
the `Changed` event (`Action`), which can be raised outside the renderer thread (value received from the database or
from another tab): a component goes through `InvokeAsync`.

The components follow it without wiring when the host does not control them; the choice is made at the first
render, according to what the markup writes:

- `LyraThemeScope` that writes none of `Appearance`, `Density`, `Preset`, `Palette`, `Font`, `Backdrop`,
  `BackdropMotion`: it takes them from the state, sets the text and control size on the document
  root (`data-oe-text-size`, `data-oe-control-size`; level 5 removes the attribute, the last
  scope to leave removes both) and adds them to its snapshot (`SnapshotKey`), which `lyra-boot.js` sets
  before the first display. It draws nothing until the preference has been read.
- `LyraAppearanceWindow` and `LyraAppearanceSettings` that write none of the eighteen appearance
  parameters (the nine values and their `…Changed`): all rows are shown ("Animation" disabled on a backdrop that does not move), the values
  come from the state and the changes are written to it; the host only opens the window (`Open`).
- `LyraAppMenu` that writes neither `Appearance`, nor `AppearanceChanged`, nor `Preset`: the mode and the theme
  come from the state, the chosen mode is written to it; `OnThemeOpen` still opens the window of the host.
- The outermost `LyraMain` (not nested in another): "Full width" draws it in
  `LyraLayoutWidth.FullWidth`; "Centred" keeps its `ContentWidth`, the column of the host. A main
  element left at `FullWidth` is therefore not changed by this setting.

A host that writes these parameters keeps its components exactly as before, and they neither read nor
write the state. A preference received from the database (`ILyraPreferenceStore`, other computer) or from another
tab repaints the page without any action. During prerendering, `LyraPreferences` reads the database directly: a
host that has a database renders the attributes of the scope with the appearance of the user from the first byte; the
theme tokens and the root sizes follow with the script, the snapshot covering the first
display. The showcase (Themes) demonstrates it: its preview binds nothing.

### Scale tokens of the sheet

The sheet declares on `:root` a few scales that the components read and that a host can read for its own surfaces:

- Layers, from the lowest to the highest: `--lyra-z-sticky` (10), `--lyra-z-drawer-backdrop` (25), `--lyra-z-drawer` and `--lyra-z-popover` (30), `--lyra-z-progress` (35), `--lyra-z-popover-top` (40, floating surface opened from another), `--lyra-z-overlay` (100), `--lyra-z-portal` and `--lyra-z-toast` (120), `--lyra-z-window` (1200), `--lyra-z-tooltip` (1300, above the window that carries its trigger), `--lyra-z-blocking` (1400, lost connection veil) and `--lyra-z-splash` (startup screen). Only these values stack a surface against the rest of the page; a small internal `z-index` (1 to 4) only orders the parts of a component.
- Transition durations: `--lyra-duration-press` (80 ms, press of a button), `--lyra-duration-fast` (120 ms, hover or fade), `--lyra-duration-medium` (200 ms, chevron or fill that moves) and `--lyra-duration-slow` (300 ms, sliding panel). Transitions and animations respect `prefers-reduced-motion`.
- Focus rings: `--lyra-focus-ring` (a single ring for all controls), `--lyra-focus-ring-danger` (invalid field) and `--lyra-focus-ring-inset` (inner ring, for an element that an outer ring would make overflow). They name palette tokens and are redeclared on each theme scope.
- Text: `--lyra-font-size-xs` (0.6875 rem) and `--lyra-font-size-label` (0.8125 rem, labels, captions, help texts and counters), around `--lyra-font-size-sm` and `--lyra-font-size-base`; `--lyra-font-family-serif` (Source Serif 4 then system stacks), a reading serif for long prose such as the document sheet.
- The shape tokens (heading scale, border thickness, veil, shape of the buttons and headings) are reset to their default value on each `[data-lyra-theme]` scope: a value set by the host on `:root` does not reach the inside of a theme scope; set it on the scope itself.

## Content width and scrolling

`LyraTabs.ScrollablePanels` (off by default) makes the selected panel the area that scrolls:
the tabs take the whole height of their parent, which must therefore be sized (flex element
with a zero minimum or fixed height), and the tab bar stays in place while the content scrolls
under it. Scrolling stops at the edge of the panel instead of passing to the page. A tab placed
in such a panel does not carry its own scrolling.

The shell takes the whole width; `LyraMain.ContentWidth` centres the content only, the header and sidebar staying on the whole width. With `Scrollable`, the main element becomes the scroll container of the page: it covers the whole area left by the sidebar, so that its scrollbar stays at the right edge of the window, never at the edge of the centred column. The column is centred by the padding of the element and includes its gutter, `--lyra-main-gutter` (the medium spacing by default). A child at `block-size: 100%` fills the area exactly; taller content makes it scroll, bottom margin included.

`LyraMain.AutoHideScrollbar` (off by default, with `Scrollable`) keeps the room of the scrollbar but leaves it transparent: it appears only during scrolling and fades shortly after, like an overlay bar.

`LyraWindowControls`, the last child of a `LyraHeader`, draws the caption buttons of a borderless desktop window (MAUI, WebView2): minimise to the notification area (`OnMinimizeToTray`), minimise (`OnMinimize`), maximise or restore (`OnMaximizeRestore`, `Maximized`) and close (`OnClose`). Only the buttons whose callback is set are rendered. They are square, take the whole height of the header by crossing its padding, touch each other, and close occupies the top right corner, red on hover. `Actions` takes other header buttons (a theme toggle), square at the same height, before the caption buttons and separated from them by a small space. The group is named by `Label`; button labels localised by default, replaceable through `MinimizeToTrayLabel`, `MinimizeLabel`, `MaximizeLabel`, `RestoreLabel` and `CloseLabel` (all `string?`).

The shell must have a bounded height: a `LyraLayout` whose body carries a scrolling main element becomes a column, and the host gives it its height, for example that of the window. The two ceilings are read from `--lyra-layout-wide-width` and `--lyra-layout-content-width`, which a host can set on an ancestor.

```razor
<LyraLayout Class="app-shell">  @* .app-shell { block-size: 100dvh; } *@
    <LyraHeader>...</LyraHeader>
    <LyraBody>
        <LyraSidebar Open="true" Label="Navigation">...</LyraSidebar>
        <LyraMain Scrollable="true" ContentWidth="LyraLayoutWidth.Content">@Body</LyraMain>
    </LyraBody>
</LyraLayout>
```

## Sizes and durations: `LyraValueFormatter`

`LyraValueFormatter` (injectable service, registered by `AddLyraEuropaBlazor`) writes a file size or a duration the same way everywhere, in the language and with the decimal separator of a culture. A service rather than a static class: the unit symbols are texts of the package, read by the injected `IStringLocalizer<AppStrings>`, so `AddLyraEuropaTextOverrides` replaces them like the others, and a culture the package does not ship falls back to the French symbols. `culture` is `null` by default, the current UI culture.

- `FileSize(long bytes, CultureInfo? culture = null)`: base 1024 (1 KB = 1024 bytes, like Windows Explorer), units o, Ko, Mo, Go, To in French and B, KB, MB, GB, TB in English (`FormatByte`, `FormatKilobyte`, `FormatMegabyte`, `FormatGigabyte`, `FormatTerabyte`, in the 24 languages), one digit after the decimal separator when there is one, a space between the number and the unit. `FileSize(3_931_000_000)` gives "3,7 Go" in French and "3.7 GB" in English; a decimal that would round to 1024 moves to the next unit ("1 Mo", never "1024 Ko"). A negative size throws `ArgumentOutOfRangeException`. `LyraUpload` uses it for its file sizes and gains GB and TB.
- `Duration(TimeSpan value, CultureInfo? culture = null)`: duration truncated to the second, written without spaces with the two most useful units. Less than a minute: the seconds (`45s`). Less than an hour: the minutes, with the seconds only under ten minutes and when there are any (`9min59s`, `10min`, `42min`). Less than a day: the hours and minutes, minutes omitted when zero (`1h44min`, `2h`). A day or more: the days and hours, hours omitted when zero (`1j2h`, `3j`). `Duration(TimeSpan.FromSeconds(2532))` gives `42min`, `6260` seconds `1h44min`, `45` seconds `45s`. Symbols `FormatSecond`, `FormatMinute`, `FormatHour`, `FormatDay` in the 24 languages (French s, min, h, j; English s, min, h, d). A negative duration throws `ArgumentOutOfRangeException`.

```razor
@inject LyraValueFormatter Format
<span>@Format.FileSize(Run.OutputBytes)</span> <span>@Format.Duration(Run.Elapsed)</span>
```

## Example

```razor
<LyraMain Id="content" AriaLabelledBy="page-title">
    <LyraHeading Id="page-title" Level="LyraHeadingLevel.H1">
        Importation
    </LyraHeading>

    <LyraProgressBar Label="Importing the data"
                     Value="42"
                     ShowValue="true" />
</LyraMain>
```

### Several values out of one total

`LyraProgressBar.Segments` stacks several values on a single total, for example the words of a lesson discovered, known and mastered. Each `LyraProgressSegment` is a record `(Value, Label, Tone)`: `Value` (`double`) in the unit of `Maximum`, `Label` (`string`, required and non-empty) its name, and `Tone` (`LyraTone`, `Accent` by default) its colour, taken from the text tints of the palette like that of a simple bar.

```razor
<LyraProgressBar Label="Lesson progress" Maximum="30" ShowLegend="true"
                 Segments="@(new LyraProgressSegment[]
                 {
                     new(12, "Discovered", LyraTone.Info),
                     new(8, "Known", LyraTone.Accent),
                     new(3, "Mastered", LyraTone.Success)
                 })" />
```

- The segments are laid end to end from the start of the track (the starting side of the language: a right-to-left page fills from the right) and never exceed `Maximum`: what would exceed it is cut, a negative value counts as zero. `Value` and `Tone` of the bar are not read; an `Indeterminate` bar draws no segment, and a null or empty `Segments` leaves the simple bar unchanged.
- A linear bar rounds each boundary to the nearest 5% step, like the simple indicator (one class per step, never an inline style, to stay compatible with a strict CSP); a segment of less than 2.5% of the total is therefore not drawn, but remains in the announced text and the legend. The ring draws each arc at its exact value.
- Semantics: the element keeps `role="progressbar"`, `aria-valuemax` is `Maximum` and `aria-valuenow` the sum of the segments. `aria-valuetext` is `ValueText` if set, otherwise the summary "Discovered 12, Known 8, Mastered 3" (label and quantity of each segment, in order). A more telling `ValueText` ("23 mots sur 30") is therefore the right setting for a full sentence. `ShowValue` writes the percentage of the sum, or `ValueText`.
- `ShowLegend` (`bool`, false by default) adds under the bar a list of a colour badge, the label and the quantity of each segment: colour is thus never the only way to tell them apart. Each segment also carries its label as a tooltip.
- An empty `Label` or a value that is not a finite number throws an `ArgumentException`; no text is localised by the package (the labels are those of the host).

## Status strip and startup screen

`LyraStatusStrip` (Feedback family) lines up statuses: the latest runs of a task as dots
(`Shape="LyraStatusStripShape.Dot"`, by default) or the slices of an availability window as
segments that share the width (`Segment`). The statuses are the words of the host (`success`,
`failed`, `up`...): `Map` (`LyraStatusMap<string>`) gives the tone of each, only `LyraStatus.Tone` being read (`LyraTone.Neutral` for an absent status, or for all without `Map`),
`Pulsing` names those that pulse (what is still in progress; reduced motion stops it). Each
`LyraStatusStripItem` carries its `Label`, accessible name and tooltip, and can lead somewhere:
`Href` makes it a link (address checked, a dangerous scheme throws), `OnItemClick` makes the others
native buttons, otherwise they are `role="img"` marks. The list is named by `Label` ("Status
history"); without any element, `EmptyText` ("No status to show"). A link or a button keeps a target
of 44 px; in segments, which share the width, the target keeps only its 44 px of height.

`LyraBootSplash` (Layout family) removes the startup screen from the page once the application is rendered.
The screen is written by the host in its page, outside the element where Blazor renders, so as to appear from the
first frame:

```html
<div id="lyra-boot-splash" class="lyra-boot-splash" role="status">
    <span class="lyra-boot-splash__spinner" aria-hidden="true"></span>
    <span class="lyra-visually-hidden">Chargement</span>
</div>
```

The package sheet draws it over the page, in the colours of the appearance that `lyra-boot.js`
set. Placed once in the layout, `<LyraBootSplash />` fades it out then deletes it after
the first render, `OnHide` receiving true if there was one (`SplashId`, `lyra-boot-splash` by
default). The component renders no element: it takes neither `Id`, nor `Class`, nor preset, and an
attribute passed to it is rejected at render rather than ignored. The removal does not depend on the end of the transition: a 600 ms timer guarantees it in a
background tab, and reduced motion removes the screen without a fade. `lyra-boot.js`, a classic
script to include in the `head` before Blazor (no inline script, hence compatible with
`script-src 'self'`), applies before the first frame, without any attribute, the appearance that the cache
of `LyraPreferences` holds (see "Painting the appearance before Blazor"), and, in the former form, the appearance,
the theme and the language saved under the keys the host names (`data-appearance-key`, `data-theme-key`,
`data-text-size-key`, `data-control-size-key`, `data-language-key`) or the snapshot of `LyraThemeScope.SnapshotKey`
(`data-theme-snapshot-key`). It publishes `window.LyraBoot` (`culture`, `handOverTheme()`, `settleTheme()`,
`releaseTheme()`). When removing the screen, `LyraBootSplash` calls `settleTheme()`. It does not remove the startup
screen: only `LyraBootSplash` does so, with or without `lyra-boot.js`.

Evidence: `StatusStripAndBootSplashTests` (roles and names, tones, shapes, links, buttons, texts, call of the
removal and its result).

## Validation

The tests of the batch check the rendering of the 15 components, their main semantics, the responsive classes, the ARIA states, the numeric bounds and the absence of inline style. The CSP scanner inspects all the Razor, C# and JavaScript sources of the library.

## `lyra-u-*` utility classes

The package ships utility classes prefixed `lyra-u-`, to format the markup that an application writes around the components, not to restyle a component: each rule targets a single utility class, never the class of a component (guard `UtilityClassesTests`). Declared at the end of the sheet, they take precedence over a component rule of the same specificity.

| Family | Classes |
|---|---|
| Spacing | `lyra-u-{m,mt,mb,ms,me,mx,my,p,pt,pb,px,py}-{0,xs,sm,md,lg,xl,2xl}`, `lyra-u-mx-auto`. The scale is that of the `--lyra-space-*` tokens: it follows the density. |
| Text | `lyra-u-text-{muted,accent,success,warning,danger}`, `lyra-u-text-center`, `lyra-u-text-end`, `lyra-u-bold`, `lyra-u-mono`, `lyra-u-truncate`, `lyra-u-nowrap`, `lyra-u-small` |
| Background and border | `lyra-u-bg-muted`, `lyra-u-bg-{accent,success,warning,danger}-subtle`, `lyra-u-border-accent` (border colour only) |
| Layout | `lyra-u-w-100`, `lyra-u-grow`, `lyra-u-block`, `lyra-u-rounded`, `lyra-u-pointer` |
