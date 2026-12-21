# Selectors and advanced inputs

This lot provides typed controls bound to `EditContext`, with native semantics and exclusively static styles.

## Options and selections

`LyraRating` binds a nullable integer value through `Value`/`ValueChanged`/`ValueExpression`.
`Maximum` is five and must be positive; clicking a star chooses its rank and fills the
previous stars. The rating is a native radio group (`role="radiogroup"`, an `input type="radio"`
hidden behind each star): a single tab stop, the arrows move and check without
script, `aria-invalid` follows validation. `ReadOnly` renders a single image (`role="img"`) that announces the
value ("Note : 3 sur 5"), out of the tab order, and draws its stars without fading them;
`Disabled` keeps the radio buttons, disabled and faded, and wins over `ReadOnly`. `Label`
(`string?`) names the group, localized "Rating" by default, or the label of an enclosing `LyraFormField`
(`aria-labelledby`). Editing takes part in `EditContext`.

`ReadOnly` (false by default) exists on each input component of the family: `LyraDropDown`, `LyraAutocomplete`, `LyraMultiSelect`, `LyraListBox`, `LyraCheckBoxList`, `LyraRadioButtonList`, `LyraSelectBar`, `LyraSelectableCard` and `LyraSelectableCardGroup`, `LyraSlider`, `LyraColorPicker` and `LyraUpload`. The control keeps its look, its selection and the focus, and no click, key or dropped file changes the value or raises `ValueChanged`. A native `select` cannot be read-only: `LyraDropDown` then shows the chosen text in a read-only field, `LyraListBox` draws its rows as the options of a list (`role="listbox"`, `aria-readonly`) and `LyraUpload` lists its files without a picker or a remove button.

`LyraUpload` raises `OnFilesSelect` when the browser hands over files and `OnFileRemove` when one is removed; `Files` / `FilesChanged` is the list of the held files.

`LyraOption<TValue>` carries the value, the text, the disabled state and the optional group. This model feeds:

- `LyraDropDown<TValue>` (sole source of the choices, through `Options`; `Filterable` adds a search, with the chevron of the lists at the end of the field (`LyraAutocomplete.ShowToggle`) which opens the full list and closes it again, just like a click or the focus of the field, a click on its label included, `Label` names it, rendered as `aria-label` only if set; with `Filterable`, `Size` applies to the field, the search ignores case and accents and `AllowEmpty` places the empty choice at the head of the full list; without `Filterable` it is a native `<select>`, which a click on its label opens (`showPicker()`, called by the focus module on the click itself), and whose open list is styled like a package menu where the browser allows it, `appearance: base-select`, Chromium 135 and later, and drawn by the system elsewhere) and `LyraMultiSelect<TValue>`;
- `LyraDropDown.AllowEmpty` (false by default) adds a first empty option that resets the value to `default` (`null` for a nullable `TValue`);
- `LyraCheckBoxList.Columns` (`int?`, from 1 to 6) arranges the checkboxes in balanced columns, read from top to bottom, of at least 5rem each: a narrow list draws fewer of them. The error line stays under all the columns.
- `LyraListBox<TValue, TSelection>`, and `LyraCheckBoxList<TValue>`, whose `Error` marks the list `aria-invalid` and makes it described by the error;
- `LyraRadioButtonList<TValue>`, which draws each radio button itself; `Error` (optional) draws under the choices, inside the `fieldset`, the error line of `LyraFormField` (decorative glyph, in a polite live region, identifier `{Id}-error`, or `{Name}-error` without an identifier), marks the group `aria-invalid="true"` (also when the `EditContext` carries an error), makes it described by this line after `AriaDescribedBy` and borders each radio button with the danger colour; disabled options are marked as such;
- `LyraSelectBar<TValue>`, which draws each option itself; `IconTemplate` (`RenderFragment<TValue>`) draws an icon before the text of each one, according to its value. Too narrow for its options, the bar scrolls and brings the chosen option into view, clear of the chevrons, at display then at each change of choice; neither the page nor the focus moves.

`LyraListBox` is an always-open native list (`select` with `size`) whose height is given
by `VisibleRows`. It chooses one option; with `Multiple="true"`, it becomes a `select multiple`
and chooses several (Ctrl or Shift with a click). `TSelection` is inferred from `@bind-Value`: a
value (`TValue`, or its nullable form) for a single option, a collection (`IReadOnlyList<TValue>`,
an array) with `Multiple`; a binding that does not match the mode throws `InvalidOperationException`.
Disabled options are never retained.

`LyraMultiSelect<TValue>` holds on a single line, opens its checkbox list on demand and
summarizes the selection: `Placeholder` when nothing is chosen, the option text when there is only
one, the count beyond that. The collapse labels and the clear button come from the
`MultiSelectEmpty`, `MultiSelectSelected` and `MultiSelectClear` resources. `Label` names the control (the summary alone,
a count or the chosen text, does not say which field it is); without it, the label of a `LyraFormField` whose
`For` is the `Id` names it, and the panel keeps the summary as name as a last resort. The search ignores case and
accents, like the match highlighting of `LyraAutocomplete`.

It also accepts a search and two templates. `Filterable` adds a field that narrows the list
to the options whose text contains the input; `FilterText` binds both ways so that the
page knows what has been typed, and resetting it to `null` empties the field; `FilterPlaceholder` replaces the
label and the hint text of the search field. `FilterTextChanged` is raised with the new text at each input. `OptionTemplate` draws
an option next to its checkbox, `FooterContent` occupies the bottom of the panel, outside the
scrolling area: together, they give the tag selector that offers to create the one that the search
did not find. The filter always applies to the option text, whatever the template draws, and
`MultiSelectNoMatch` is displayed when the search leaves nothing, an empty panel reading like
a control that has not loaded its options.

The panel closes on Escape (the focus returns to the summary, the key does not bubble up: a dialog that contains the control stays open, and the text typed in the search field remains, the browser does not empty it) and, as long as `CloseOnOutsideClick`
stays `true`, its default value, on a press elsewhere in the page. A press in an element
marked `data-lyra-keep-open` never counts as outside: a settings column that modifies the
open field carries this attribute and does not close it. Closing goes through `lyra-focus.js`, the only one
to see a press outside the component; the document listener exists only while the panel is
open. Disabled (`Disabled`), the summary no longer opens and leaves the tab order.

A disabled option (`LyraOption.Disabled`) reads as such before anyone tries to choose it:
muted with a forbidden cursor in the choice lists, the multiple selection and the suggestions,
hatched in `LyraSelectBar`. An entirely disabled bar carries `.lyra-select-bar--disabled` and
`aria-disabled`, and keeps its chosen option in a faded accent. Too wide for its place, the bar
scrolls under a chevron on each side that still hides options, like the tabs, without a
scrollbar; the chevrons are out of the tab order. As a radio group, the bar is a single tab
stop (the chosen option, otherwise the first one that can be chosen): the arrows go to the neighbouring option
and choose it, Home and End to the first and the last, disabled options being skipped.

```razor
<LyraMultiSelect TValue="Guid" Options="tags" @bind-Value="selectedTagIds"
                 Filterable="true" @bind-FilterText="search">
    <OptionTemplate Context="tag">
        <svg class="tag-swatch" viewBox="0 0 10 10" aria-hidden="true" focusable="false">
            <circle cx="5" cy="5" r="5" fill="@ColorOf(tag.Value)" />
        </svg>
        <span>@tag.Text</span>
    </OptionTemplate>
    <FooterContent>
        @if (CanCreate)
        {
            <LyraButton Variant="LyraButtonVariant.Ghost" OnClick="CreateAsync">+ @search</LyraButton>
        }
    </FooterContent>
</LyraMultiSelect>
```

`LyraAutocomplete<TValue>` receives a cancellable asynchronous function, applies a delay (`Debounce`, a `TimeSpan`, 250 ms by default) and announces the number of results in a live region. An option is committed to the model only after explicit selection (except with `AllowFreeText`, see below). The keyboard is that of a combo box: arrows, Home and End walk through the suggestions (`aria-activedescendant`, options as `li role="option"`), Enter chooses, Escape closes the open list (and never empties the field: the native search field empties itself on Escape in Chromium browsers, `lyra-focus.js` cancels this emptying, closed list included). In a `LyraDialog`, the first Escape closes the open list and the dialog stays open (the list stops the key as long as it is open), the second closes the dialog; with the list closed, the key keeps reaching the page. The same goes for `LyraDropDown` with `Filterable` (which is a `LyraAutocomplete`) and for the filter combo of `LyraDataGrid`. A search failure raises `OnSearchError` with the exception and displays `SearchErrorMessage` (localized text by default).

`MinimumLength` (`int`, 1 by default) is the number of characters to type before a search is sent; 0 also searches in an empty field.

```razor
<LyraAutocomplete TValue="Guid"
                  Search="SearchPeopleAsync"
                  Debounce="TimeSpan.FromMilliseconds(300)"
                  @bind-Value="personId" />
```

`HighlightMatches`, true by default, marks in each suggestion the letters that match the
input (`mark.lyra-autocomplete__match`), ignoring case and accents in the current
culture: "liege" marks "Liège". The text read by a screen reader stays that of the option.

`OptionIconTemplate` draws, before the text of each suggestion, an icon or a flag that says what the
entry is; it is decorative (`aria-hidden`), the text and its highlighting still naming the option.

`AllowFreeText` (`bool`, `false`) takes the typed text as the value, for a field whose suggestions help
without closing the choice (a known list plus any name it does not know). The text is taken on leaving the
field, and on Enter when no suggestion is highlighted; a highlighted suggestion is still
chosen by Enter, and a suggestion whose text is the typed one, case ignored, gives its own value.
An emptied field (or one left with spaces) gives the default value; an unchanged text raises nothing.
`ParseFreeText` (`Func<string, TValue>?`) converts the text, required except for `string` (otherwise
`InvalidOperationException` at render); a `FormatException`, `OverflowException` or `ArgumentException`
that it throws leaves the value unchanged and marks the field invalid in its form, with the localized
invalid value message.

```razor
<LyraAutocomplete TValue="string" @bind-Value="modele" Search="ChercherModelesAsync"
                  MinimumLength="0" ShowToggle="true" AllowFreeText="true" />
```

`ReplaceTextOnType` (`bool`, `false`) makes what is typed replace the field text, like the combo
box of a word processor: entering the field selects its text (releasing the mouse does not
undo this selection), and once a suggestion is chosen (click on it, or Enter on the highlighted one) the
first inserted text, typed, pasted, dictated or composed, replaces the chosen text instead of adding to it. A Left or
Right arrow, Home, End, a press in the field or leaving it end this state: the text typed afterwards
is added to the text. False by default, because selection on entry changes the behaviour of existing fields; the
behaviour comes from the field script (`lyra-focus.js`) and has no effect without it. Demo: Autocomplete page
of the showcase, "Remplacer en tapant"; proof in a browser: `combo` part of the script probe.

```razor
<LyraAutocomplete TValue="string" @bind-Value="modele" Search="ChercherModelesAsync"
                  MinimumLength="0" ShowToggle="true" AllowFreeText="true" ReplaceTextOnType="true" />
```

## Menus: profile and context

All the menus of the package take the same entries, `LyraMenuItem` (`Icon`, `Href`, `Disabled`, `Tone`, `OnClick` as `EventCallback<MouseEventArgs>`, required child content), and the same engine (`lyra-focus.js`, see [accessibility-contract.md](contracts/accessibility-contract.md)): rendered in the portal of `LyraComponentsHost`, arrows, Home and End, Escape which returns the focus to the trigger, Tab which closes. A destructive entry takes `Tone="LyraTone.Danger"`. A menu with a trigger (`LyraOverflowMenu`, `LyraSplitButton`, `LyraProfileMenu`) is driven by `Open` (`bool?`, `null` = own state) and `OpenChanged`; `Label` names the trigger, `MenuLabel` the list.

`LyraProfileMenu` is a button (`lyra-profile-menu__trigger`, which carries `Id`) that opens its menu in the portal. It closes on Escape, once an entry is
chosen and, with `CloseOnOutsideClick` (true by default), on a press elsewhere in the page, with the
same `data-lyra-keep-open` exception as the multiple selection. `Disabled` disables the button.

Without `SummaryContent`, the trigger is the avatar: a disc in the grey of the palette that carries `Initials` (a few letters, in the page text) or, without them, the user glyph. It is decorative, the trigger is named by `Label`, which must therefore name the account; its target reaches 44 px through a transparent area around the disc, and the focus draws the ring on the circle there. `HeaderContent` (optional) places the identity at the top of the open menu, next to a large avatar: its first element reads as the name, the following ones as muted details (role, organization, link to the profile). The header is rendered outside the `role="menu"` list, which contains only entries; the `lyra-profile-menu__popup--header` panel then carries the floating surface. Each entry is a `LyraMenuItem`; a secondary line goes in its child content.

`LyraContextMenu` opens at the pointer on a right click (bound or not: `Open` is a `bool?`, `null` letting the menu hold its state; `Disabled` disables it), under its trigger on the Menu key or
Shift+F10, and a second right click moves it. `lyra-focus.js` sets its position through the CSSOM
(`--lyra-menu-x`, `--lyra-menu-y`, `data-lyra-placed` attribute) and brings it back into the window near
an edge. Rendered by the portal of `LyraComponentsHost`, the menu is found by its identifier
(`{Id}-menu`) and not by an element reference; each portal entry is indexed by its
owner and follows the menu entries when they change while it is open. Arrows,
Home and End walk through the `role="menuitem"` entries, Escape closes and returns the focus to the trigger;
a press elsewhere closes the menu and leaves the focus where it was put.

`LyraOverflowMenu` is the "⋮" menu of a row, a card or a header: three dots alone, without a
frame (`Ghost` button, named by `Label`, "More actions" by default), which open a vertical list
of `LyraMenuItem` (`Icon` in a fixed column, then the label; `Disabled`, `Tone`), named by
`MenuLabel`. `Id` is set on the trigger. The
trigger opens and closes the menu on its own click (`aria-haspopup="menu"`, `aria-expanded`); a
press on it does not count as an outside press, which reopened the menu. The menu is rendered by the
portal of `LyraComponentsHost` (no scrolling area or `container-type` of the page cuts it or
becomes the containing block of its fixed position), placed under the trigger, end edge against end edge,
and brought back into the window: shifted sideways near an edge, opened above for lack of room below,
realigned on scroll and resize. Arrows, Home and End walk through the entries; Escape
closes and returns the focus to the trigger; Tab closes and continues from the trigger; Down or Up arrow
on the trigger opens on the first or last entry. A chosen entry first closes the menu,
the focus returned to the trigger, then runs its action: a dialog opened by the action finds it there and
returns it there on closing. In a grid row, the trigger takes the height of the badges like the
other icon-only buttons; the entries are not buttons and keep their menu geometry.

## Cards to choose: `LyraSelectableCard` and `LyraSelectableCardGroup`

`LyraSelectableCard` is a choice that deserves more than a radio button: `Icon`, `Title` (required),
`Description` as a muted line, `ChildContent` as additional text (text and badges, nothing
interactive: the card is a button). `Multiple="false"` (by default) makes it one choice among several
(`role="radio"`); on its own, it binds through `Value`/`ValueChanged` (`bool`), and `ValueChanged` always receives
`true`, even on the already chosen card, so that the host can chain (move to the next step).
`Multiple="true"` makes it an option (`role="checkbox"`) that toggles. The choice reads from the frame and the
accent tint: the frame keeps 2 px in all states, the text never moves. A checkable card
also draws a real visible checkbox before its content, checked when the card is chosen (request from a
client application, R2-4); the checkbox is decorative (`aria-hidden`, neither `input` nor `tabindex`, never a second
control): the only control remains the card, with its `role="checkbox"` and its `aria-checked`, announced only
once, and a click on the checkbox is a click on the card. It keeps its size checked or not, so the text does not
move. `ShowCheckBox="false"` (on the card or on the group) keeps only the frame and the tint; a radio
card never draws a checkbox. Hover leans the frame and the backdrop towards the accent, in light as in dark.
Layout, the same for every card and without a parameter: a one-column grid. The first row is
the header (`lyra-selectable-card__head`), which gathers the checkbox (checkable card), the icon (if it exists) and the
title, centered on one line; the `Description` and the `ChildContent` (`lyra-selectable-card__extra`) come
below, from the start edge of the card (under the checkbox) and over the full width of its content, never
in a narrow column next to the checkbox and the icon. The button stays single and contains only `span` elements;
the accessible name stays the title then the description. `Disabled` keeps the state
(an option imposed by another), leaves the card focusable and announces it as unavailable
(`aria-disabled`).

`LyraSelectableCard.Tone` (`LyraTone?`, `null` by default) distinguishes the cards of a group by colour: the icon sits on a tinted square, as on `LyraNavTile`, and the hover, the frame, the tint and the checkbox of the chosen card take the tone. The tone never carries the choice alone: the frame, the checkbox and `aria-checked` remain.

`LyraSelectableCardGroup<TValue, TSelection>` binds the selection of several cards through `@bind-Value`: the cards come from `Options` (the text becomes the title), or are written inside the group with their `Choice`, or both (options first). Single choice by default (`role="radiogroup"`, `TSelection` being a value): a single card is in the tab order (the chosen one, otherwise the first available one) and the arrows, Home and End move the choice and the focus, like a native radio group. In a `dir="rtl"` page, the Left and Right arrows follow the reading direction (the Left arrow goes to the next card): the group carries `data-lyra-mirror-arrows`, which the focus module reads to swap the two keys before they reach .NET, and it loads it at the first focus of the group. `Multiple="true"` makes it a checkbox group (`role="group"`, `TSelection` a collection). `Label` names the group (failing that, the label of an enclosing `LyraFormField` through `aria-labelledby`); `Disabled` disables all the cards. In a group, `Value`, `ValueChanged`, `Multiple` and `ShowCheckBox` of each card are those of the group. `Columns` (from 1 to 6, null by default: the cards stack) arranges the cards like a `LyraTileGrid`: columns of equal width, a single height, `DoubleWidth` of a card over two columns (tile rule of [layout-components.md](layout-components.md), default mode: the group has neither `MinColumnWidth` nor `UniformSize`).

## Specialized inputs

- `LyraDatePicker` (`DateOnly?`), `LyraTimePicker` (`TimeOnly?`) and `LyraDateTimePicker` (`DateTime?`, local time) are a text field and a button that opens a home-made panel on the floating surfaces layer (tokens `--lyra-overlay-*`), under the field. The panel is fixed to the window and placed by `lyra-focus.js` (above the field for lack of room below, always entirely inside the window, repositioned at each scroll): in a dialog, a card or a grid, it opens on top and creates no scrollbar there. The native date control drew its window itself, with no possible styling; it is no longer used. In the day grid, the Left and Right arrows follow the reading direction: in a `dir="rtl"` page, the Left arrow goes to the next day (the grid carries `data-lyra-mirror-arrows`, read by the focus module).
- Entry: the date follows the order and separators of the culture's short date, on two digits (`21/09/2026` in French, `09/21/2026` in American English); the time is always on 24 hours (`HH:mm`; `HH:mm:ss` with `ShowSeconds`, which only `LyraDateTimePicker` offers). Reading also accepts the ISO form (`yyyy-MM-dd`, `yyyy-MM-ddTHH:mm`) and what the culture's parser understands. The hint text comes from the pattern (`jj/mm/aaaa`, `hh:mm`), replaceable through `Placeholder`.
- `Culture` (`CultureInfo?`, null by default: the page culture) on `LyraDatePicker` writes and reads the date in that culture, and the calendar takes from it the month names, the day names and the first day of the week. The localized texts of the package (button, "Today", "Clear") keep the page language. `LyraTimePicker` has no culture (fixed 24 hours); `LyraDateTimePicker` follows the page culture.
- Calendar: week starting on the first day of the culture (Monday in French), months named in its language, always six weeks, today circled (`aria-current="date"`), chosen day filled with the accent (`aria-selected`), previous and next month. `role="grid"` named by the month title, `role="row"` rows, `columnheader` headers with the full day name. A single day is in the tab order; the arrows move by a day or a week, Page Up and Page Down by a month (by a year with Shift), Home and End go to the start and end of the week, Enter and Space choose. Footer: "Today" and "Clear"; choosing a day, "Today" or "Clear" closes the panel and returns the focus to the button.
- Time: two scrolling columns (`listbox`), hours from 00 to 23 and minutes by `Step` (a `TimeSpan` of whole minutes, 5 minutes by default, from 1 to 30), and a third column of seconds for a `LyraDateTimePicker` with `ShowSeconds`; a choice applies at once, the arrows, Home and End walk through a column, Tab moves to the next. Footer: "Now" (the time of the `TimeProvider` registered by the host, the system clock otherwise, rounded down to the lower step; `TimeZone`, empty by default, reads "today" and "now" in a time zone other than that of the clock) and "Confirm", which closes and returns the focus to the button. The date and time picker puts the calendar and the columns side by side: a day keeps the time (midnight if there is none), a time keeps the day (today if there is none).
- First and last day: the calendar opens on January 1 of year 1 as well as on December 31, 9999; the month buttons and the keys stop at the first and last day that exist, and the cells beyond stay empty (`aria-hidden`).
- Bounds: `Minimum` and `Maximum` disable the days, hours and minutes out of bounds and stop the keyboard at the bound; an out-of-bounds entry is refused and marks the field invalid, without being brought back to the bound. In the date and time picker, a panel choice that would leave the bounds (a day whose kept time exceeds them) is brought back to the closest bound.
- Closing: a press outside the picker closes the panel and leaves the focus where it was put; Escape closes it, returns the focus to the button and does not bubble up (a dialog that contains the picker stays open). Only one picker panel is open at a time in the page. This wiring is in `lyra-focus.js` (`attachPicker`, `detachPicker`, `focusPickerItem`); it writes no style, only the `scrollTop` of the columns is set to center the chosen value.
- Density: the calendar cells measure `--lyra-cal-cell`, the panel margin `--lyra-pop-pad`, the field and its button follow `--lyra-control-height`, the column items `--lyra-item-pad-y`. The cells and column items stay under 44 px in compact and comfortable density, as the mockup draws them; the field button reaches a 44 px target through an invisible area.
- Accepted deviation from the mockup: in the date-only picker, choosing a day closes the panel (the mockup left it open, for lack of a "Confirm" button in that footer).
- `LyraSlider` exposes `Orientation` (`LyraOrientation`: `Horizontal` by default, `Vertical`), `Minimum`, `Maximum`, `Step`, ARIA value and `aria-invalid`. `SelectableMinimum` (null by default) places the smallest
  choice above `Minimum`: the track starts from `Minimum`, so the thumb is at its true proportion (5 on a scale from 0 to 10 is in the middle),
  but a drag or a key below this value is brought back to it (`ValueChanged` and `OnValueCommit` never go below it) and
  `aria-valuemin` announces the value that can be chosen. A value out of bounds (below `SelectableMinimum` or `Minimum`, above
  `Maximum`, or that is not a number) is drawn and announced at the closest bound, like `LyraProgressBar`, and the model keeps its value as long as
  the user does not move the thumb. A wrong configuration (`Maximum` below `Minimum`, `Step` zero or negative, `SelectableMinimum` outside
  `Minimum` and `Maximum`) still throws `ArgumentOutOfRangeException`. The appearance window uses it for its size sliders (scale 0 to 10, levels 1 to 10). `ValueChanged` follows each step of the
  drag; `OnValueCommit` is raised only once on release, with the final value (seeking
  a position in a media), and without it no `change` handler is set.
- `LyraColorPicker` accepts exclusively the hexadecimal format `#RRGGBB` without generating inline style.
- `LyraUpload` validates number, size and MIME types before calling the application delegate; `Id` is set on the file field. Accessible name of the file field: `Label` (`string?`) when it is given; otherwise the `aria-label` passed to the component, set on the file field and no longer on the root; otherwise, with an `Id`, the label that points to that `Id` (`LyraFormField` `For` or `LyraLabel` `For`, to be provided); without an `Id`, as no label can target it, the text it shows ("Browse" in `Display="Field"`, the drop prompt for the zone). In `ReadOnly`, where no file field is drawn, the focusable group that lists the files takes this name: `Label`, otherwise the `aria-label` passed to the component, otherwise "Attached files" (a `<label for>` does not name a group). In `Display="Field"`, the field and the "Browse" button (blue, main action of the field) form a single control: shared border, field never narrower than `min(12rem, 40%)` (the button, long in a long language under a theme with spaced capitals, keeps its whole text and the field gives way rather than the page scrolling sideways).

## Upload

The `MaximumFiles`, `MaximumFileSize` and `AllowedContentTypes` properties filter the interface from metadata supplied by the client. They never constitute a security validation of the received content.

`Accept` sets the `accept` attribute of the file field (`.csv,text/csv`): it filters only the system selection window, the files still being checked by `AllowedContentTypes`. Without it, the attribute is derived from `AllowedContentTypes`, as before. A family is written with a wildcard subtype (`image/*`), as in the `accept` attribute. A window closed without a choice triggers nothing.

The field is a drop zone: the native control covers it, invisible, so that a click opens the picker and a file dropped anywhere on the zone arrives there without script. The zone announces its limits (types, size per file, number) and links them to the field through `aria-describedby`.

Bound through `@bind-Files`, the field holds a list of `LyraUploadFile` (name, size, type): the files that the application already has, then those that the user adds. Each row has its icon, its size and a remove button that raises `OnFileRemove` with the entry, then `FilesChanged` with the list without it. An accepted selection is added to the list with `Multiple`, replaces it otherwise, and only after `Upload` succeeds when this delegate is provided; `MaximumFiles` then counts the whole list. Unbound, the field shows the last selection, without removal.

`ReducedList` (false by default) keeps a long list short: only the three most recent files are shown, and under the list always appear the count, when there are more files a button to show all or collapse, and a button to remove all. `UploadErrorMessage` (`string?`) is the message shown when `Upload` throws; null, the default localized text.

```razor
<LyraUpload Multiple="true" MaximumFiles="5" @bind-Files="attachments" OnFileRemove="DeleteAsync" />

@code {
    private IReadOnlyList<LyraUploadFile> attachments = [new("rapport.pdf", 1_258_291, "application/pdf")];

    private Task DeleteAsync(LyraUploadFile file) => storage.DeleteAsync(file.Name);
}
```

The `Upload` delegate receives a `LyraUploadRequest`. The host opens each file there with `request.OpenReadStream(file)`, checks its real signature, its format, its actually read size and the business rules, and refuses the batch with `request.Reject("message public")`: the field then displays this message as an error, without offering a retry or adding the files to its list. `OpenReadStream` applies the configured limit and the cancellation token; the same request carries `CancellationToken` and `ReportProgress`. The component sends nothing by itself and the validation must be repeated at the server boundary that persists the content.

```razor
<LyraUpload Multiple="true"
            MaximumFiles="5"
            MaximumFileSize="10485760"
            AllowedContentTypes="allowedTypes"
            Upload="UploadAsync" />

@code {
    private readonly string[] allowedTypes = ["image/png", "image/jpeg"];

    private async Task UploadAsync(LyraUploadRequest request)
    {
        if (request.Files.Any(file => file.Size == 0))
        {
            request.Reject("Un fichier est vide.");
            return;
        }

        for (var index = 0; index < request.Files.Count; index++)
        {
            await using var stream = request.OpenReadStream(request.Files[index]);
            await using var destination = File.Create(GetDestinationPath());
            await stream.CopyToAsync(destination, request.CancellationToken);
            request.ReportProgress((index + 1d) / request.Files.Count * 100d);
        }
    }

    private static string GetDestinationPath() =>
        Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
}
```

The example uses a generated temporary name; an application chooses its own durable storage. `IBrowserFile.ContentType` comes from the client and never replaces a server validation of the actual content, notably by file signature. The name supplied by the client must not be used directly as a destination path.
