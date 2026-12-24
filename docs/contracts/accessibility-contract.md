# Accessibility contract

## Common rules

- Use the native HTML element when it exists (`button`, `input`, `select`, `nav`, `table`, `fieldset`).
- Keep a focus order identical to the document order; the library emits no positive `tabindex` by default and consumers must not provide one through `AdditionalAttributes` (no component exposes a `TabIndex` parameter).
- Show a contrasted `:focus-visible` ring and respect `prefers-reduced-motion`.
- Hold the contrast ratios (4.5 for a text, 3 for a fill or a mark, floor of 1.7 for a border) on each of the theme x palette x mode combinations of the catalogue (450 on 2026-09-30; 435 since 1.4.0, an always-dark theme, `LyraThemePreset.DarkOnly`, Trou noir, having only its dark combinations; the WebGL layer of its backdrop is not measured, its light being capped at 62% of the text color). Declared exception: the themes Relief, Givre and Aplat are marked "contrast not guaranteed" (decision of 2026-09-28, `LyraThemePreset.ContrastWaiver`); their gaps are measured and counted as accepted instead of failing, except the focus ring, mandatory everywhere. For all the other themes, Épure included: `ThemeContrastMatrixTests` checks it on the tokens, the probe `eng/Test-ThemeContrastProbe.mjs` on the painted page, a gradient background being measured on each color it crosses. These four themes draw a solid focus ring (surface edge line then opaque ring of the accent or of the text), where their relief, their transparency or their flat fills would erase the translucent ring shipped. The style compromises accepted for this are described in [foundation-components.md](../foundation-components.md).
- Expose `disabled`, `aria-busy`, `aria-invalid`, `aria-current`, `aria-selected` and `aria-expanded` as valid ARIA strings.
- Link labels, descriptions and errors with `for`, `aria-describedby` and the appropriate landmarks.
- Announce asynchronous results, notifications, progress and errors with `polite` live regions; reserve `assertive` for blocking errors.

## Keyboard patterns

| Family | Minimum commands |
|---|---|
| Buttons and choices | `Enter` and `Space` through the native elements. |
| Menus and overlays | `Escape` closes; arrows open or walk through when the pattern provides for it. |
| Tabs | Left/Right, Home/End, roving `tabindex`. |
| Accordion | `Enter` and `Space` through the native button of each header; Up/Down/Home/End move focus between headers without opening a row (`lyra-focus.js`, page keys). |
| Tree | A single tab stop (roving `tabindex`); Up/Down/Home/End move between the items on screen; Right opens a branch, then enters its first child; Left closes it, then goes to the parent (swapped right to left); Enter/Space selects without bubbling to the ancestor. |
| Grid | Sort headers and filters reachable; `th`/`td` associations and `aria-sort` announcement; columns reordered by keyboard with the named arrows of the column chooser (focus stays on the moved column), each move, hide or reset announced by a polite `role="status"` area. |

State colors are never the only information: text, icon, role or ARIA attribute always complements the visual signal.

## Opening focus of an overlay (documented exception to the no-autofocus rule)

The shared rules forbid `autofocus`: a page never claims focus
by itself at startup or during navigation. A single element of the library nevertheless carries
this attribute, and this is intentional:

| Component | Element | Why |
|---|---|---|
| `LyraDialog` | `button.lyra-dialog__close`, only on a modal dialog that has a cross and keeps `InitialFocus` at `CloseButton`, the default (`autofocus`) | The dialog is modal (`role="dialog"`, `aria-modal="true"`) and opened by the user. Moving focus into the dialog on opening is required by the dialog rule of the shared rules; the close button is the least destructive target. The markup is frozen by `OptInEvolutionTests`. |

Menus do not use `autofocus` (the split button carried it before PLAN-007, an exception removed
from the local configuration of the rules check). A single engine, in `lyra-focus.js`, serves the overflow
(`LyraOverflowMenu`), context (`LyraContextMenu`), split button (`LyraSplitButton`) and profile
(`LyraProfileMenu`) menus and the context menu of `LyraHtmlEditor`:

- `openMenu` places the menu in the portal of `LyraComponentsHost`, keeps it inside the window (above the trigger for lack of room below) and gives focus to its first entry, or to the last when the up arrow opened it;
- the keys are routed by .NET, and `moveMenuFocus` walks through the entries (arrows, Home, End);
- `closeMenu` returns focus to the trigger on Escape, on the choice of an entry or on a new press of the trigger; Tab closes the menu and resumes the tab order from the trigger; a press outside the menu closes it without taking focus back when focus has gone to another control.
- a submenu (`LyraSubMenu`) is a `role="menuitem"` entry with `aria-haspopup="menu"`, `aria-expanded` and `aria-controls` (while it is open), which owns a nested `role="menu"` named by it (`aria-labelledby`); `moveMenuFocus` and the first-focus entries only walk through the level where focus is; the arrow toward the end of the line opens the submenu and puts focus on its first active item, the reverse arrow and Escape close it alone, returning focus to its entry (the two arrows swap in right-to-left reading); a click, Enter or Space on the entry toggles it without closing the menu or raising an action;

The opening focus of `LyraDialog` depends on its form (`lyra-focus.js`, `activateDialog` and `activateWindow`, which target the first focusable element of the dialog, sentinels excluded):

- modal and closable (by default): focus goes to the close button, the first focusable element, and stays trapped in the dialog;
- `Dismissible="false"`: no close button is rendered; the dialog becomes `role="alertdialog"`, described by its content (`aria-describedby`), and focus goes to the first focusable element of the content or footer, or, for lack of an element, to the dialog itself (`tabindex="-1"`). The focus trap also holds against a press on the backdrop;
- `Modal="false"`: non-modal window (`aria-modal="false"`, without backdrop or sentinels); focus goes to the first focusable element, close button included, but it is not trapped: Tab can leave toward the page, which remains usable.

`InitialFocus` (`LyraDialogInitialFocus`, also in `LyraDialogRequest`) changes the opening target of each of these forms: `CloseButton`, the default, keeps what precedes; `Panel` gives focus to the panel itself (`tabindex="-1"`, without a ring), so that nothing appears selected before a click or Tab; `FirstFocusable` gives it to the first focusable element of the content (failing that, to the first of the dialog). From the panel, Tab goes to the first focusable element and Shift+Tab to the last; the trap and the return of focus do not change.

On closing, focus returns to the element that had it before opening (`restoreFocus`).

In all these cases focus follows a user action on an overlay that the user has just opened,
never a page render. The corresponding mechanical exclusion is declared in
the local configuration of the rules check with this section as the reason.

## State of verification

The current automated tests cover part of the semantic HTML, the ARIA attributes and the interactions simulated with bUnit. They are not an exhaustive validation in a browser: real keyboard paths, overlay focus, an accessibility audit engine and assistive technologies remain to be checked before claiming full conformance. `LyraTabs` exposes the `tablist`, `tab` and `tabpanel` roles, applies a roving `0/-1` `tabindex`, and its arrows, `Home` and `End` move DOM focus to the chosen tab before selecting it (`lyra-focus.js`, `configureTabs`). This path is not yet verified with an assistive technology.
