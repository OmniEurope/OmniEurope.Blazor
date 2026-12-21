# Maps: tiled map, paths and markers (Maps family)

The Maps family shows places and routes on a world map. The engine is that of the library
(owner decision of 2026-11-19): no third-party map library is used or copied. The map lays
image tiles of 256 pixels in Web Mercator, like OpenStreetMap, and draws the paths in SVG and the
markers as real buttons on top.

| Component | Role |
| --- | --- |
| `LyraMap` | Tiled map that is moved and zoomed by mouse, finger and keyboard, with colored paths, clickable markers and the data attribution always visible. |

## LyraMap

```razor
<LyraMap @bind-Center="Center"
         @bind-Zoom="Zoom"
         FitToContent="true"
         Lines="Lines"
         Markers="Markers"
         OnMarkerClick="Open"
         OnMapClick="Pick"
         Label="Trajet du jour" />

@code {
    private LyraGeoPoint Center { get; set; } = new(50.8466, 4.3528);
    private int Zoom { get; set; } = 13;

    private readonly IReadOnlyList<LyraMapLine> Lines =
    [
        new() { Points = [new(50.8270, 4.3720), new(50.8450, 4.3570)], Tone = LyraTone.Success, Tooltip = "08:00 to 08:05, dry", Text = "5 min" },
        new() { Points = [new(50.8450, 4.3570), new(50.8600, 4.3610)], Tone = LyraTone.Danger, Width = 7, Tooltip = "08:05 to 08:10, heavy rain", Text = "5 min" },
    ];

    private readonly IReadOnlyList<LyraMapMarker> Markers =
    [
        new() { Point = new(50.8270, 4.3720), Label = "Start: place Flagey", Kind = LyraMapMarkerKind.Start },
        new() { Point = new(50.8600, 4.3610), Label = "Arrival: gare du Nord", Kind = LyraMapMarkerKind.End },
    ];
}
```

### Parameters

| Parameter | Default | Role |
| --- | --- | --- |
| `Center` | Brussels (50.8466, 4.3528) | Center of the view, two-way bound with `CenterChanged`: the map reports it after a move or zoom by the user. |
| `Zoom` | `13` | Whole zoom level, two-way bound with `ZoomChanged`, bounded by `MinZoom` and `MaxZoom`. |
| `MinZoom`, `MaxZoom` | `2`, `19` | Zoom bounds, brought back between 0 and 22; `MinZoom` above `MaxZoom` is refused. |
| `FitToContent` | `false` | Frames the view on all paths and markers: at first render, then every time the `Lines` or `Markers` list is replaced (another list, not the same list modified) and when the option changes to `true`. |
| `Lines` | empty | The paths (`LyraMapLine`). |
| `Markers` | empty | The markers (`LyraMapMarker`). |
| `OnMarkerClick` | none | A marker clicked, or activated with Enter or Space (they are real buttons). |
| `OnMapClick` | none | The place under the pointer when the map is clicked without dragging it; a drag, a click on a marker, on a listened path (`OnLineClick`), on the zoom buttons or on the attribution raises none. |
| `OnMarkerMoved` | none | A `Draggable` marker dropped after a drag (the map does not move during this drag) or moved by an arrow key on its focused button: `LyraMapMarkerMove` (the marker as the host gave it, and its new place). The drag is not a click: `OnMarkerClick` is not raised. |
| `OnLineClick` | none | The path clicked without dragging (to choose a route among alternatives). As long as it has a handler, each path takes the pointer over a band of at least 16 pixels. |
| `OnLineDrag` | none | A `Draggable` path pulled then released: `LyraMapLineDrag` (the path, `Segment`, the index of the point that opens the grabbed section, `From`, the point of the path where the drag started, `To`, the release point). During the drag, the map stays still and a dashed section follows the pointer. |
| `TileLayers` | empty | Tile layers (`LyraMapTileLayer`) laid on the base map and under the paths and markers, the first at the bottom: traffic, rain radar... Read again when the list is replaced, without reloading the map. |
| `TileUrl` | `LyraMap.DefaultTileUrl` (the OpenStreetMap tiles) | Tile address template with exactly `{z}`, `{x}` and `{y}`, starting with `https://`, `http://` or a single `/`; any other template is refused with an `ArgumentException`. |
| `Attribution` | the translated OpenStreetMap attribution, linked to its copyright page | Tile attribution text, always displayed in the bottom corner of the map. A tile server other than that of OpenStreetMap gives its own attribution here. |
| `Label` | translated "Map" | Accessible name of the map region. |

`ZoomInAsync()` and `ZoomOutAsync()` zoom by one level around the center, like the + and - buttons.

`LyraGeoPoint` is a place in decimal degrees (WGS 84): `Latitude`, north positive, and `Longitude`, east positive. Web
Mercator does not show the poles: a latitude is brought back between plus and minus `LyraGeoPoint.MaxLatitude`, a
longitude between -180 and 180.

`LyraMapLine` is a path of at least two `Points`: `Tone` (`LyraTone`, `Accent` by default) gives it its color from the
theme; `Color` replaces it with a literal color (hexadecimal, `rgb()`, `rgba()`, `hsl()` or `hsla()`), written as an
SVG `stroke` attribute, and any other value is ignored; `Width` is the thickness in pixels (`5` by default, above
0 and at most 40); `Tooltip` is displayed on hover by the library tooltip and appears in the accessible description
of the map; `Text` (null by default) is a text always displayed in the middle of the path, measured along the
path (a duration, a distance, a name): a plate framed on all four sides in the theme surface, text and
border colors, readable in light as in dark, which does not take the pointer (the path underneath remains clickable and
draggable); it is real page text, read by a screen reader with the map, unlike `Tooltip` which only appears
on hover; it is called `Text` and not `Label`: in this library `Label` is the accessible name, never a displayed text; `Class` is added to the SVG group of the path; `Draggable` (false by default) lets it be pulled when the map has an
`OnLineDrag` handler; `Key` follows it from one render to the next.

`LyraMapTileLayer` is a tile layer: `TileUrl` (required, checked like the `TileUrl` of the map), `Opacity`
(from 0 to 1, `1` by default), `Attribution` (displayed after that of the base map while the layer is visible), `Visible` (true by
default; a hidden layer loads no tile) and `Key`. An invalid template, an opacity outside 0 to 1 or a null
layer throw an `ArgumentException`. The host allows the server of each layer in `img-src`.

`LyraMapMarker` is a marker: `Point`, `Label` (required, button name and tooltip), `Kind`, `Icon` (replaces
the icon of the kind), `Draggable` (false by default: true, the reader moves it, see `OnMarkerMoved`; it stays where it
was put until the host gives another list) and `Key`. `LyraMapMarkerKind` gives the shape: `Point` (pin, by default), `Start` (start, green
disc), `Waypoint` (stage, small disc), `End` (finish, red disc).

### Gestures and keyboard

- Dragging (mouse, finger or stylus) moves the map; beyond 4 pixels, it is no longer a click.
- The wheel zooms by one level around the pointer; a double click zooms around the clicked point, Shift and double click
  zoom out. The + and - buttons of the top corner zoom around the center, disabled at the bounds.
- The map takes keyboard focus (visible focus ring): the arrows move it by 80 pixels, + and -
  zoom. Tab then walks through the markers; a marker out of view that receives focus is brought back to the center.
- A `Draggable` marker is dragged with the mouse, finger or stylus without moving the map; focused, the arrows
  move it by 10 pixels, 50 with Shift, and its accessible description says so. The click that ends a drag is absorbed.
- A listened path can be clicked; a `Draggable` path is pulled from the section under the pointer. These two gestures are
  pointer only (paths are not focusable): the host also offers another way, for example a list of the
  routes and markers movable by keyboard.
- There is no animation: the reduced motion preference is respected without a setting.

### Rendering and network

- Only the tiles of the view and of a ring around it are in the page; a tile that does not load stays
  hidden and lets the map surface show, without a broken image.
- The tiles are requested with the referrer policy `strict-origin-when-cross-origin`: the OpenStreetMap server
  requires a referrer, even when the page serves `Referrer-Policy: no-referrer`.
- Positions are written through the CSSOM (custom properties), never through a `style` attribute; the host must
  allow the origin of the tiles in `img-src` (see [the CSP contract](contracts/csp-contract.md)).
- The height is set by `--lyra-map-height` (`24rem` by default) on the map or on an ancestor.
- Colors come from the theme tokens, in light as in dark; a path is laid on a border of the surface
  color, to remain readable on the tiles.

### Limits

- The labels of two paths that meet may overlap: the host only puts them on the paths where they
  say something.
- No two-finger zoom; the buttons, wheel and double click zoom.
- Paths and markers do not repeat when going around the world to the east or west; tiles do.
- Each click of a double click also raises `OnMapClick`.
