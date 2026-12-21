# Media: video tile and thumbnail stage (Media family)

The Media family gathers the components of video scenes: a call, a screen share (a video tile, a stage that places several). It depends on no
service: the stream and what carries it stay in the browser, and the application connects its participants to the stage.

| Component | Role |
| --- | --- |
| `LyraMediaTile` | A live video (a `MediaStream` of the application) with its name, its status icons, the host's buttons, full screen and a drawing layer placed exactly over the picture; PNG export of the picture with the strokes. |
| `LyraMediaStage` | Stage of one large main item and at most six thumbnails (beyond that, the strip scrolls), or grid of items of the same size: the main item is changed by a click or from the keyboard, without recreating the items that play a stream. |

## LyraMediaStage

`LyraMediaStage<TItem>` places items; it draws nothing of them. What an item contains (a video, an
image, a card) is the rendering of `ItemTemplate`, which fills the 16:9 frame that the stage gives it.

```razor
<LyraMediaStage TItem="Participant"
                Items="Participants"
                KeyOf="participant => participant.Id"
                ItemLabel="participant => participant.Name"
                @bind-MainItem="Main"
                Label="Appel">
    <ItemTemplate Context="participant">
        <ParticipantVideo Participant="participant" />
    </ItemTemplate>
</LyraMediaStage>
```

### Parameters

- `Items` (mandatory): `IReadOnlyList<TItem>`. A null list is read as an empty list. The items keep their
  order in the document and on the keyboard; the main item is not moved in the list, it is only drawn
  large.
- `ItemTemplate` (mandatory): `RenderFragment<TItem>`, rendering of each item, main or thumbnail. Without it, the
  stage refuses to display (`ArgumentNullException`).
- `KeyOf`: stable identity of an item, set as `@key`. By default the item itself. Two items do not share
  the same key.
- `ItemLabel`: name of an item for the button of its thumbnail and for the announcement (the name of a participant). Without it, or
  with an empty text, the item is named by its position ("Item 3").
- `MainItem` and `MainItemChanged`: the main item, bound both ways (`@bind-MainItem`). `null`, or an item
  that is not in `Items` (compared by `KeyOf` when it is set), leaves the first item as main. The choice made
  by a click remains as long as the parent does not give another value: a parent that does not bind the parameter does not
  take it back. The event is raised with the item that became main; it is not raised when the parent changes the
  value, or when the main item disappears from `Items`.
- `Label`: accessible name of the stage (group). A localized text "Media stage" by default.
- `Id`, `Class` and the additional attributes go on the outermost element, as for the other components.
- `Layout`: `LyraMediaStageLayout`, `Spotlight` by default (one large main item and a strip of thumbnails) or
  `Grid` (all items at the same size, see "Grid layout"). Changing the layout changes only
  classes: no item is recreated, and the main item is kept for the return to `Spotlight`.
- `Columns`: `int?`, columns of the grid, from 1 to 6 (outside this range: `ArgumentOutOfRangeException`). `null`,
  the default, chooses according to the number of items: as many columns as items up to three, two for four (two
  by two), three from five to nine, then four, five and six. The rows follow from the number of items. No effect in
  `Spotlight`.

### A flat container, stable keys

All the items are direct children of the same element, in the order of `Items`, each one under its key. The role
(main or thumbnail) is a class, `lyra-media-stage__item--main`, and the place is that of the stylesheet:
changing the main item changes a class, never the structure. The browser moves the existing elements instead
of recreating them: a `<video>` inside keeps playing, without interruption or a new stream. The tests prove it by
the lifetime of the components that the template renders (none is removed or recreated when the main one changes, and an
item follows its key when the host reorders the list) and the browser probe by the identity of the DOM element.

### A thumbnail is chosen with the mouse, by touch and from the keyboard

Each thumbnail carries its own button, `<button type="button">` named "Afficher … en grand" (translated in the
24 languages), which covers the thumbnail below its content. A click on the picture therefore lands on this button, while the
controls that the content draws (a microphone button, a link, a field) keep their own clicks: the content
receives pointer events only on its interactive controls. The button is a sibling of the content and never a
parent or a child of another control: no interactive element contains another. It is in the tab
order (Tab to reach it, Enter or Space to activate it) and shows, on hover and focus, a full frame and
an enlarge icon; on a screen without hover the icon is always visible. The main item has no button: once the choice is made, focus moves to its
element (`tabindex="-1"`, focus frame visible from the keyboard), so that a keyboard user does not lose their place
when the button they just activated leaves the thumbnail.

The change is announced politely (`role="status"`, `aria-live="polite"`): "Grace is now shown large".

### Layout

The layout follows the width of the stage itself (container queries), not that of the window:

- **Wide (40rem and more)**: the main item on the left in 16:9, never taller than `40rem`, and the thumbnails in a
  column on the right, of the height of the main item; the column scrolls vertically when all the thumbnails do not
  fit in it.
- **Narrow (less than 40rem, for example 375 px)**: the main item at the top, the thumbnails in a single row below
  that scrolls sideways.
- A thumbnail keeps its 16:9 frame. The main item is 16:9 at the width that remains to it; capped in height, it
  stays at the same width and its content is centered in it.
- **A single item**: it is the main item, without a thumbnail strip. **No item**: the stage is empty: its
  element and its accessible name are drawn, it shows nothing.

The layout uses neither an edge line nor a `style` attribute: full frames, backdrop, shadow and spacing, and container
lengths only. The placement of the main item (out of flow, against a frame that does not scroll) is what
keeps it in place when the row of thumbnails scrolls.

CSS variables (read with a fallback value, set on the stage or an ancestor):

| Variable | Default | Effect |
|---|---|---|
| `--lyra-media-stage-main-max-height` | `40rem` | Maximum height of the main item. |
| `--lyra-media-stage-thumb-width` | `9rem` when narrow, `14%` of the stage between `8rem` and `12rem` when wide | Width of a thumbnail. |
| `--lyra-media-stage-gap` | the small spacing of the theme (`--lyra-space-sm`) | Space between the items. |

### Grid layout

With `Layout="LyraMediaStageLayout.Grid"`, all the items have the same size and share the stage, each in a
16:9 frame: two side by side (2x1), three (3x1), four in two by two (2x2), five or six in three by two (3x2).
A frame has the width of its column, reduced so that all the rows fit in `--lyra-media-stage-main-max-height`
(`40rem`, the cap of the main item); the frames are then centered. Beyond six rows (more than 36
items, or few columns imposed), the frames keep the width of their column. Nothing scrolls and there is no
thumbnail strip, at any width.

No item is main there and none has an "Afficher en grand" button: the content receives all its clicks, and
its own controls stay in the tab order. `MainItem` stays defined (the value of the parent or the last
choice) and becomes the main item again on returning to `Spotlight`. The toggle only adds or removes classes
and the buttons placed beside the contents: a `<video>` keeps playing (probe `mediastage`).

A choice that arrives during the grid (a click sent just before the toggle) changes nothing and raises nothing.

### Limits

- The thumbnails are not reordered according to who is speaking, and the stage never chooses the main item itself:
  that is the parent, through `MainItem`.
- The placement of the thumbnails on the right or below follows the width of the stage; there is no parameter to
  force either one.

## LyraMediaTile

`LyraMediaTile` shows a live video that the application owns (a WebRTC peer, a screen share, a camera):
its name, status icons, the host's buttons, a full screen button, a separate window and, optionally, a drawing layer placed
exactly over the picture. Nothing goes to a server: the stream and the strokes stay in the browser, and the host
carries the strokes from one tile to another itself.

```razor
<LyraMediaTile Stream="peerStream"
               Name="Ada Lovelace"
               Muted="false"
               MicrophoneMuted="peer.MicrophoneMuted"
               Drawing="true"
               @bind-Strokes="strokes"
               StrokeAdded="SendToPeers"
               StrokesRemoved="TellPeersRemoved">
    <ActionsContent>
        <LyraButton Label="Capturer" OnClick="Capture"><Icon><LyraIcon Name="LyraIconName.Image" /></Icon></LyraButton>
    </ActionsContent>
</LyraMediaTile>
```

### The stream belongs to the application

`Stream` is an `IJSObjectReference` to a JavaScript `MediaStream` that the application created in its own module
(`getUserMedia`, `getDisplayMedia`, a peer-to-peer connection, `canvas.captureStream`) and returned to .NET as a reference.
The tile sets it as the `srcObject` of its `<video>`, replaces it when the parameter changes and empties `srcObject` when it
becomes null. **It stops, clones and adds no track**: the stream, its tracks and the reference stay with
the application, which stops and releases them, and the reference must live as long as it is the `Stream` of a tile.
Destroying the tile empties its `srcObject` and releases its module, without touching the stream; several tiles can show the
same stream. A stream that is not a `MediaStream` is refused by the browser (a `JSException`).

Without a stream, the tile is in the "no stream" state: a disc of initials on a surface backdrop, with its name and its
icons. The initials come from `Initials`, otherwise from `Name` (the first letter of the first two words, in uppercase);
without either, the disc shows a person icon.

### Parameters

- `Stream` (`IJSObjectReference?`), `Name` (`string?`, displayed in a badge at the bottom of the video: a translucent
  dark backdrop, readable on any picture) and `Initials` (`string?`).
- `MicrophoneMuted`, `ScreenSharing`, `CameraActive` (`bool`, false by default): status icons at the top left
  (`LyraIconName.MicrophoneSlash`, `Monitor`, `VideoCamera`), each with its localized accessible name.
- `Status` (`string?`) and `StatusTone` (`LyraTone`, `Info` by default): a short state of the stream, written by the application
  in its language ("Connecting…", "Connection failed, retrying"), in the middle of the tile, over the video, the
  initials and the drawing, in a badge filled with the solid color of the tone (that of the `Solid` badges, white ink
  readable at 4.5:1 in every theme, light or dark). The badge is `role="status"` and `aria-live="polite"`: a screen
  reader announces it, and a new text replaces that of the same region, which is read as an update. It lets
  the pointer through to the drawing. `null`, the default value, or an empty text render nothing more than before. For
  the negotiation of a stream that is slow or fails: the tile otherwise stays on the initials or a black video.
- `Muted` (`bool`, **true by default**): the video plays without sound, which lets it start on its own (the autoplay
  policy of browsers) and avoids the echo of one's own stream. A host sets it to false for the stream of a remote peer;
  the browser may then wait for the first press or key to play the sound (the tile then restarts it).
  The video is `autoplay` and `playsinline`.
- `Fit` (`LyraMediaFit`): `Contain` (by default) shows the whole picture with bars where the proportions differ,
  `Cover` fills the tile and cuts the rest (the `object-fit` of the video).
- `ShowFullscreen` (`bool`, true by default): the full screen button of the action bar. The whole tile goes
  full screen (layer, badges and bar with it); the icon and name of the button follow the real state of the browser
  (`fullscreenchange`), including an exit through Escape. `ToggleFullscreenAsync()` does the same from code, whether the button
  is shown or not; if the browser refuses (no user gesture, no support) nothing changes.
  This parameter is called `ShowFullscreen` and not `AllowFullscreen`, because the convention for display toggles is
  `Show` + element ([public-api-conventions.md](public-api-conventions.md)).
- `ShowPopOut` (`bool`, false by default): the "Open in a new window" button of the action bar, just
  before the full screen button (see "Separate window" below). It is enough to display the bar, even without
  `ShowFullscreen` or `ActionsContent`, and it is disabled as long as there is no `Stream`.
- `PopOutChanged` (`EventCallback<bool>`) and `PopOutBlocked` (`EventCallback`): the opening and closing of the
  separate window, and its refusal by the browser; `PoppedOut` (`bool`, read-only) gives its real state.
  Exception to the event convention (`On` + subject + verb, [public-api-conventions.md](public-api-conventions.md)):
  `PopOutBlocked` keeps the name requested by a consuming application for the separate window (owner decision of
  2026-12-01).
- `ActionsContent` (`RenderFragment?`): the host's buttons (capture, record, stop), in the action bar at
  the top right of the video, before the separate window and full screen buttons. A `Ghost` button there is white on the dark backdrop of the bar.
- `Label` (`string?`): accessible name of the tile (a group). By default "Video of {Name}", or "Video" without a name.
- `Id`, `Class` and the additional attributes go on the outermost element, as for the other components.

### The drawing layer

`Drawing` (false by default) places a `LyraInkCanvas` **exactly over the picture that the video shows**: in `Contain` over
the picture alone (the black bars are excluded), in `Cover` over the whole picture, which overflows the tile and which the tile
cuts. The tile script computes this rectangle from `videoWidth` by `videoHeight` and from the box of the element,
at `loadedmetadata`, at `resize` (the track changes size) and through a `ResizeObserver`, and sets it through custom
properties written in the CSSOM, never through a `style` attribute (strict CSP). The 0 to 1 coordinates of a stroke are
therefore those of the video picture: they are the same at all tile sizes, and a stroke sent to a smaller, square
or full screen tile lands at the same place on the picture. As long as there is no picture (no stream, or
no size yet), the layer has no size.

The parameters are those of the drawing area: `Strokes` and `StrokesChanged` (the value), `StrokeAdded`, `StrokesRemoved`
(what the user does on this tile, never what the host gives through `Strokes`), `DrawingTool` (`LyraInkTool`) and
`DrawingToolChanged`, `StrokeColor` (a bright red `#ff3b30` by default, readable on most videos: the theme
color of the area alone would be dark on a picture) and `StrokeWidth` (2 by default). See "Shared drawing" of
[editor-components.md](editor-components.md) for the transport of strokes: the tile does none, the host sends
each `StrokeAdded` to the other tiles (with the same `Id`) and removes by `Id` what `StrokesRemoved` announces.

`ShowDrawingToolbar` (true by default) shows the drawing toolbar (pencil, eraser, color, thickness, Undo, Clear)
**above the video** and not over the picture, so that it never covers it. It is a toolbar of the tile, with the
texts of the drawing area; the canvas itself has no toolbar of its own. Without it, the host drives the drawing through
`DrawingTool` and its own buttons.

`DrawingReadOnly` (false by default) keeps the strokes visible without accepting any: they are drawn exactly as in
editing (same place on the picture, present in the export), but neither the pointer nor the keyboard draws, erases,
undoes or clears, so neither `StrokeAdded`, nor `StrokesChanged`, nor `StrokesRemoved` is raised. The drawing toolbar
is absent and the layer lets the pointer through to the tile: in a `LyraMediaStage`, a click on a thumbnail
still chooses it as main. It is the mode of a room where writing is enabled by a host button while
showing the strokes of others when it is off.

The frame of the canvas is transparent over the video (`--lyra-ink-background: transparent`) and without border: a frame that
had a border would crop the canvas and shift all the strokes.

### Zoom and pan

`Zoomable` (false by default) allows enlarging the picture to read the detail of a shared screen, then moving around in it.
Nothing changes as long as it is false.

- `Zoom` (`double`, 1 by default, 1 = 100%) and `ZoomChanged` (`EventCallback<double>`): the level, bindable through
  `@bind-Zoom`. It is kept between 1 and `MaxZoom`, to the hundredth. The tile commands replace it and raise
  `ZoomChanged`, until the host gives another value to `Zoom`.
- `MaxZoom` (`double`, 4 by default): the highest level; a value below 1 or that is not a finite number throws
  `ArgumentOutOfRangeException`.
- `ShowZoom` (`bool`, true by default): the Zoom out, Reset to 100% and Zoom in buttons of the action bar,
  before the separate window and full screen buttons, disabled at the bounds. Without them, the wheel, the keys and
  pinching always work.

The commands: Ctrl and the wheel (or the touchpad pinch, which the browser transmits that way) zoom around the
pointer; `+` (or `=`), `-` and `0` zoom in, zoom out and return to 100% when focus is in the tile (it then becomes
focusable) or on the main item of a `LyraMediaStage` that contains it, never in an input field. A
button or a key multiplies or divides the level by 1.25. An enlarged picture is moved by dragging it with the
mouse or a finger, and two fingers pinch and move it; it never leaves an empty edge (on an axis where it
stays smaller than the tile, it stays centered). Over an editable drawing layer, dragging with the primary
button draws: panning is then done with the middle button, or with two fingers. At 100%, a finger drag
always scrolls the page.

The level is displayed for a moment at the bottom of the tile, in a `role="status"` badge announced politely, with a localized
text ("Zoom 200 %"). The script sets the same CSS transformation on the video and on the drawing layer, through
custom properties of the CSSOM (`--lyra-media-zoom-x`, `-y` and `-scale`, strict CSP): a stroke stays on the same
point of the picture, its 0 to 1 coordinates do not depend on the zoom (a stroke drawn at 200% is found at the same place at
100% and on the other tiles), and the PNG export of the layer does not depend on it either. The zoom belongs to this browser:
it is sent to nobody. It works in `Contain` and in `Cover`, in full screen, and the separate window shows the same
part of the picture and accepts the same commands. Setting `Zoomable` back to false brings the picture back to 100%.

### Separate window

A conference room puts a participant's screen share on a second screen while the room stays open:
`PopOutAsync()` (or the `ShowPopOut` button) opens a separate browser window (`window.open` as a `popup`,
same origin) that shows **the same `MediaStream` object** as the tile: no clone, no new connection, no track
stopped. The window is built by the script with the DOM APIs (no markup, no inline script, styles through
the CSSOM, compatible with the strict CSP): black backdrop, a single `<video>` `autoplay`, `playsinline`, in `contain` over
the whole window. It takes the `lang` and `dir` of the page, the `Name` of the tile as title (its accessible name
without a name), kept up to date when it changes, and as size about 960 px wide at the proportions of the video (16:9 while
they are unknown), within nine tenths of the screen. **It is always muted**: the sound stays with the tile, two
players of the same stream would echo. A new non-null `Stream` is set there too.

`PopOutAsync()` returns `true` when a window is open afterwards (an already open window comes back to the foreground),
`false` when the browser refused it (pop-up blocker, often without a user gesture): nothing opens and
`PopOutBlocked` is raised, from the button as from code, so that the host asks to allow the windows of the
site. Without a `Stream` it throws `InvalidOperationException`, after destruction `ObjectDisposedException`.
`ClosePopOutAsync()` closes the open window and does nothing otherwise.

The window closes when the user closes it (seen through its `pagehide`, and through a check of `closed` every second
just in case), through `ClosePopOutAsync()` or the button, when `Stream` becomes null, when the page is left (`pagehide`)
and when the tile is destroyed. `PopOutChanged` is raised with `true` on opening and `false` on each closing,
except that of the destruction (the component is no longer there). A closing by the user during a loss of
the connection is reported when the connection returns (the wait is abandoned if the tile is destroyed or if a new window
opens); a window closed but not yet seen by the check is reported by `PopOutAsync()` when the browser
refuses the new window. The label of the button follows the state: "Open
in a new window", then "Close the window"; its icon is `LyraIconName.OpenExternal`.

### Export

`ExportPngAsync(CancellationToken)` and `ExportDataUrlAsync(CancellationToken)` return the current video picture **at its
native resolution** (`videoWidth` by `videoHeight`, brought down to 8192 at most on the long side while keeping the proportions)
with the strokes on top at the same relative positions and at the same proportional thickness as
`LyraInkCanvas.ExportPngAsync` (the same drawing engine, `wwwroot/shared/ink-render.js`, in the browser). A stroke without
a color of its own is black. The image contains neither the name badge, nor the icons, nor the bar. With `Drawing` off, the
strokes are not drawn. Without a `Stream`, or as long as the video has not decoded its first picture, the export throws
`InvalidOperationException`; after the destruction of the tile, `ObjectDisposedException`.

### Look

A 16:9 tile with rounded corners, on a dark backdrop, whose badges (name, icons, bar) are solid boxes with a
translucent dark backdrop: no edge line, neither a one-sided border nor an inner shadow. It moves nothing, so
`prefers-reduced-motion` has nothing to calm down, and it fits in 375 px. The badges let the pointer through to the drawing, except the buttons.

CSS variables (read with a fallback value, set on the tile or an ancestor):

| Variable | Default | Effect |
|---|---|---|
| `--lyra-media-tile-aspect` | `16 / 9` | Proportions of the tile stage (`4 / 3`, `1`). |
| `--lyra-media-tile-background` | `#0b0d12` | Backdrop behind the video (the bars of `Contain`). |

### Limits

- The tile creates no stream and manages no connection: neither `getUserMedia`, nor WebRTC, nor signalling. The
  showcase demo makes its stream in a small module of its own (`canvas.captureStream`), and offers the camera as an option.
- No subtitles: the video is a live stream. It is hidden from screen readers (`aria-hidden`), the tile is
  named by its `Label` and its status icons have a text.
- The sound of an unmuted stream may wait for a user gesture (browser policy).
- The separate window shows only the video: no name, no icons, no drawing, no sound. It depends on browser
  pop-up windows; a MAUI Hybrid application (WebView) may not open any, `PopOutBlocked` says so.
- The static deployment of the showcase answers `Permissions-Policy: camera=()`: the camera is refused there, the demo's "Use my camera" button
  says so instead of failing silently.
