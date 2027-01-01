using System.Globalization;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A map of tiles in Web Mercator, drawn by the package itself, with lines (a route, in stretches of their own colour) and
/// markers (real buttons) over it. The reader pans it by dragging (mouse, pen or finger), zooms it with the wheel (around
/// the pointer), a double click, the + and - buttons or the keyboard, and the host can frame everything it drew
/// (<see cref="FitToContent"/>).
/// </summary>
/// <remarks>
/// <para>
/// The tiles are plain 256-pixel images read from <see cref="TileUrl"/>, OpenStreetMap's standard tiles by default; a host
/// under a strict Content Security Policy allows that server in <c>img-src</c>, and must follow its usage policy (for
/// OpenStreetMap: a visible attribution, which the map always shows, and moderate use). The tiles go out with the page's
/// origin as their referrer (<c>strict-origin-when-cross-origin</c>), which OpenStreetMap requires, even under a
/// <c>no-referrer</c> page policy. Only the tiles in view and one ring around them are in the page; a tile that fails to
/// load leaves the surface colour.
/// </para>
/// <para>
/// Nothing is written as a style attribute: the script places the tiles and the markers through custom properties of the
/// CSSOM and writes the paths of the lines as SVG geometry. The view state is bound like any other: <see cref="Center"/> and
/// <see cref="Zoom"/> with <see cref="CenterChanged"/> and <see cref="ZoomChanged"/>, raised when the reader moved the map.
/// Pan and zoom are never animated, so <c>prefers-reduced-motion</c> has nothing to calm. The height is the CSS variable
/// <c>--lyra-map-height</c> (24rem by default), set by a host class.
/// </para>
/// <para>
/// <see cref="Lines"/> and <see cref="Markers"/> are read again when they receive another list: replace the list, do not
/// change it in place. The world does not repeat across the date line: a line or a marker is drawn on its own longitude only.
/// </para>
/// </remarks>
public partial class LyraMap : IMapBridgeHost
{
    /// <summary>The default tile server: OpenStreetMap's standard tiles.</summary>
    public const string DefaultTileUrl = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";

    private const int LowestZoom = 0;
    private const int HighestZoom = 22;
    private const double CasingWidth = 4;
    private const double MaxLineWidth = 40;
    private const double HitWidth = 16;
    private const double Tolerance = 1e-9;

    private readonly string _generatedId = $"lyra-map-{Guid.NewGuid():N}";
    private ElementReference _root;
    private Task<IJSObjectReference?>? _moduleTask;
    private DotNetObjectReference<MapInteropBridge>? _bridge;
    private LyraPackageTooltips? _tooltips;
    private LyraGeoPoint _center;
    private int _zoom;
    private LyraGeoPoint? _seenCenter;
    private int _seenZoom;
    private IReadOnlyList<LyraMapLine>? _seenLines;
    private IReadOnlyList<LyraMapMarker>? _seenMarkers;
    private IReadOnlyList<LyraMapTileLayer>? _seenLayers;
    private IReadOnlyList<LyraMapLine> _sentLines = [];
    private IReadOnlyList<LyraMapMarker> _sentMarkers = [];
    private string? _seenOptions;
    private bool _seenFit;
    private string _tileUrl = DefaultTileUrl;
    private bool _pushOptions;
    private bool _pushContent;
    private bool _pushLayers;
    private bool _pushView;
    private bool _pushFit;
    private bool _attached;
    private bool _disposed;

    /// <summary>
    /// The point at the centre of the view, bound with <see cref="CenterChanged"/>. Brussels (50.8466, 4.3528) by default. A
    /// latitude beyond <see cref="LyraGeoPoint.MaxLatitude"/> is drawn on that limit and a longitude is brought back between
    /// -180 and 180. Overridden by <see cref="FitToContent"/> when the content is framed.
    /// </summary>
    [Parameter]
    public LyraGeoPoint Center { get; set; } = new(50.8466, 4.3528);

    /// <summary>Raised with the new centre after the reader moved the map (drag, wheel, double click, keys, zoom buttons) or the map framed its content.</summary>
    [Parameter]
    public EventCallback<LyraGeoPoint> CenterChanged { get; set; }

    /// <summary>
    /// The zoom level, bound with <see cref="ZoomChanged"/>: 0 shows the whole world in one tile, each level doubles the
    /// scale. 13 by default (a city); kept between <see cref="MinZoom"/> and <see cref="MaxZoom"/>.
    /// </summary>
    [Parameter]
    public int Zoom { get; set; } = 13;

    /// <summary>Raised with the new zoom level after the reader zoomed or the map framed its content.</summary>
    [Parameter]
    public EventCallback<int> ZoomChanged { get; set; }

    /// <summary>The lowest zoom level the reader can reach: 2 by default, brought between 0 and 22.</summary>
    [Parameter]
    public int MinZoom { get; set; } = 2;

    /// <summary>The highest zoom level the reader can reach: 19 by default (OpenStreetMap's last level), brought between 0 and 22.</summary>
    [Parameter]
    public int MaxZoom { get; set; } = 19;

    /// <summary>
    /// Whether the map frames every line and marker, with a margin, at the highest zoom that shows them all (a single point
    /// at zoom 16 at most), instead of <see cref="Center"/> and <see cref="Zoom"/>. Framed again when <see cref="Lines"/> or
    /// <see cref="Markers"/> receive another list; the reader stays free to move it in between. False by default.
    /// </summary>
    [Parameter]
    public bool FitToContent { get; set; }

    /// <summary>The lines drawn over the tiles, the first one at the bottom. Empty by default; never null.</summary>
    [Parameter]
    public IReadOnlyList<LyraMapLine> Lines { get; set; } = [];

    /// <summary>The markers drawn over the lines, the first one at the bottom and first in the tab order. Empty by default; never null.</summary>
    [Parameter]
    public IReadOnlyList<LyraMapMarker> Markers { get; set; } = [];

    /// <summary>Raised with the marker the reader pressed (click, or Enter and Space on its focused button).</summary>
    [Parameter]
    public EventCallback<LyraMapMarker> OnMarkerClick { get; set; }

    /// <summary>
    /// Raised with a <see cref="LyraMapMarker.Draggable"/> marker and its new place when the reader drops it (a drag that
    /// does not move the map) or moves its focused button with an arrow key. A drag is no click: <see cref="OnMarkerClick"/>
    /// is not raised for it.
    /// </summary>
    [Parameter]
    public EventCallback<LyraMapMarkerMove> OnMarkerMoved { get; set; }

    /// <summary>
    /// Raised with the line the reader clicked without dragging (to choose a route among alternatives, for instance). While
    /// it has a handler, every line takes the pointer over a band at least 16 pixels wide, and a click on a line raises
    /// this instead of <see cref="OnMapClick"/>. A pointer gesture only: the lines are not focusable, so the host also offers
    /// another way to choose (a list, buttons).
    /// </summary>
    [Parameter]
    public EventCallback<LyraMapLine> OnLineClick { get; set; }

    /// <summary>
    /// Raised when the reader releases a <see cref="LyraMapLine.Draggable"/> line pulled from one of its stretches: the line,
    /// the stretch, the place on it where the drag started and the place of the release. While the line is pulled the map
    /// stays still and a dashed stretch follows the pointer; it goes at the release, the host then draws the new route.
    /// </summary>
    [Parameter]
    public EventCallback<LyraMapLineDrag> OnLineDrag { get; set; }

    /// <summary>
    /// Layers of tiles drawn over the base tiles and under the lines and markers, the first one at the bottom: live traffic,
    /// a rain radar... A layer that is not <see cref="LyraMapTileLayer.Visible"/> loads nothing. Read again when it receives
    /// another list (replace the list, do not change it in place), without reloading the map. Empty by default; never null.
    /// </summary>
    [Parameter]
    public IReadOnlyList<LyraMapTileLayer> TileLayers { get; set; } = [];

    /// <summary>
    /// Raised with the place under the pointer when the reader clicks the map without dragging it (not on a marker or a
    /// button). Each click of a double click is reported too, before the double click zooms.
    /// </summary>
    [Parameter]
    public EventCallback<LyraGeoPoint> OnMapClick { get; set; }

    /// <summary>
    /// The address template of the tiles: an absolute <c>https://</c> or <c>http://</c> address, or a path rooted in
    /// <c>/</c>, with exactly the placeholders <c>{z}</c>, <c>{x}</c> and <c>{y}</c> (256-pixel Web Mercator tiles).
    /// <see cref="DefaultTileUrl"/> by default. Anything else raises <see cref="ArgumentException"/>.
    /// </summary>
    [Parameter]
    public string TileUrl { get; set; } = DefaultTileUrl;

    /// <summary>
    /// The attribution of the tiles, always shown in the bottom corner of the map. Null, the default, shows the localized
    /// "© OpenStreetMap contributors" as a link to https://www.openstreetmap.org/copyright; a host using another tile server
    /// gives that server's attribution here, shown as text.
    /// </summary>
    [Parameter]
    public string? Attribution { get; set; }

    /// <summary>The accessible name of the map region. Null, the default, is the localized "Map".</summary>
    [Parameter]
    public string? Label { get; set; }

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    private int EffectiveMinZoom => Math.Clamp(MinZoom, LowestZoom, HighestZoom);

    private int EffectiveMaxZoom => Math.Clamp(MaxZoom, LowestZoom, HighestZoom);

    private string BaseId => Id ?? _generatedId;

    private string HelpId => $"{BaseId}-help";

    private string LinesId => $"{BaseId}-lines";

    private string MoveHelpId => $"{BaseId}-move-help";

    private bool HasLineTexts => Lines.Any(line => !string.IsNullOrWhiteSpace(line.Tooltip));

    private bool HasPermanentTexts => Lines.Any(line => !string.IsNullOrWhiteSpace(line.Text));

    private IEnumerable<LyraMapTileLayer> VisibleLayers => TileLayers.Where(layer => layer.Visible);

    private bool LinesClickable => OnLineClick.HasDelegate;

    private bool CanPull(LyraMapLine line) => line.Draggable && OnLineDrag.HasDelegate;

    private bool TakesPointer(LyraMapLine line) => LinesClickable || CanPull(line);

    private string DescribedBy => HasLineTexts ? $"{HelpId} {LinesId}" : HelpId;

    /// <summary>
    /// Checks the parameters, then notes what the script must be told after the render: the tile options, the content, a
    /// new view the host asked for, or a new framing of the content.
    /// </summary>
    /// <exception cref="ArgumentNullException"><see cref="Lines"/> or <see cref="Markers"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// <see cref="TileUrl"/> is not a valid template, <see cref="MinZoom"/> is above <see cref="MaxZoom"/>, a point is not a
    /// pair of numbers, a line has fewer than two points or a width that is not above zero and at most 40, or a marker has
    /// no label.
    /// </exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentNullException.ThrowIfNull(Lines);
        ArgumentNullException.ThrowIfNull(Markers);
        ArgumentNullException.ThrowIfNull(TileLayers);
        if (EffectiveMinZoom > EffectiveMaxZoom)
        {
            throw new ArgumentException($"LyraMap.MinZoom ({MinZoom}) is above LyraMap.MaxZoom ({MaxZoom}).", nameof(MinZoom));
        }

        _tileUrl = MapInput.TileUrl(TileUrl);
        EnsurePoint(Center, nameof(Center));
        ValidateContent();
        MapInput.ValidateLayers(TileLayers);

        var options = $"{_tileUrl}|{EffectiveMinZoom}|{EffectiveMaxZoom}";
        if (_seenCenter is null)
        {
            _center = Center.ToMercatorRange();
            _zoom = ClampZoom(Zoom);
            _pushOptions = _pushContent = _pushView = _pushLayers = true;
            _pushFit = FitToContent;
        }
        else
        {
            NoteChanges(options);
        }

        _seenOptions = options;
        _seenCenter = Center;
        _seenZoom = Zoom;
        _seenLines = Lines;
        _seenMarkers = Markers;
        _seenLayers = TileLayers;
        _seenFit = FitToContent;
    }

    /// <summary>
    /// Attaches the script on the first render and turns the package tooltips on, then tells the script what changed: the
    /// tile options, the lines and markers to place, the view or a framing of the content. Does nothing once disposed, and
    /// ignores a lost circuit.
    /// </summary>
    /// <param name="firstRender">True on the first render.</param>
    /// <returns>A task that completes when the script calls are done.</returns>
    protected override Task OnAfterRenderAsync(bool firstRender) =>
        LyraScriptModule.AfterRenderAsync(() => _disposed, ModuleAsync, ApplyScriptAsync);

    /// <summary>The script step of <see cref="OnAfterRenderAsync"/>: attaches the map and its tooltips once, then sends what changed.</summary>
    private async Task ApplyScriptAsync(IJSObjectReference module)
    {
        if (!_attached)
        {
            _attached = true;
            _bridge = DotNetObjectReference.Create(new MapInteropBridge(this));
            await module.InvokeVoidAsync("attach", _root, _bridge);

            // A map disposed while it attached has already released what it held: it turns no tooltips on.
            if (_disposed)
            {
                return;
            }

            _tooltips = new LyraPackageTooltips(JavaScript);
            await _tooltips.InstallAsync();
        }

        if (_pushOptions || _pushContent || _pushView || _pushFit || _pushLayers)
        {
            // The options always go (three values); the content, the view and the layers only when they changed, else null.
            // The script names a marker or a line by its position in the lists sent last, kept to read its reports.
            if (_pushContent)
            {
                _sentLines = Lines;
                _sentMarkers = Markers;
            }

            var lines = _pushContent ? Lines.Select(Flatten).ToArray() : null;
            var markers = _pushContent ? Markers.Select(marker => new[] { marker.Point.Latitude, marker.Point.Longitude }).ToArray() : null;
            double[]? view = _pushView ? [_center.Latitude, _center.Longitude, _zoom] : null;
            var visible = _pushLayers ? VisibleLayers.ToArray() : null;
            var layerUrls = visible?.Select(layer => layer.TileUrl.Trim()).ToArray();
            var layerOpacities = visible?.Select(layer => layer.Opacity).ToArray();
            var fit = _pushFit;
            _pushOptions = _pushContent = _pushView = _pushFit = _pushLayers = false;
            await module.InvokeVoidAsync("update", _root, _tileUrl, EffectiveMinZoom, EffectiveMaxZoom, lines, markers, view, fit, layerUrls, layerOpacities);
        }
    }

    /// <summary>Zooms in by one level around the centre of the view, as the + button does.</summary>
    /// <returns>A task that completes when the script moved the view; <see cref="ZoomChanged"/> follows.</returns>
    /// <exception cref="ObjectDisposedException">The map has been disposed.</exception>
    public Task ZoomInAsync() => ZoomByAsync(1);

    /// <summary>Zooms out by one level around the centre of the view, as the - button does.</summary>
    /// <returns>A task that completes when the script moved the view; <see cref="ZoomChanged"/> follows.</returns>
    /// <exception cref="ObjectDisposedException">The map has been disposed.</exception>
    public Task ZoomOutAsync() => ZoomByAsync(-1);

    /// <summary>Detaches the script (its listeners and tiles go with it) and releases the script, the tooltips and the .NET reference.</summary>
    /// <returns>A task that completes when the script is released.</returns>
    public async ValueTask DisposeAsync()
    {
        // Several releases in turn: the limit is that of the whole disposal, not of each of them.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
        GC.SuppressFinalize(this);
    }

    private async Task DisposeScriptsAsync()
    {
        _disposed = true;
        await LyraScriptModule.DetachAndReleaseAsync(_moduleTask, _root);

        if (_tooltips is not null)
        {
            await _tooltips.DisposeAsync();
        }

        _bridge?.Dispose();
    }

    // The view the script moved to, whoever moved it: kept, then told to the host when it changed.
    internal Task HandleViewChangedAsync(double latitude, double longitude, int zoom) => InvokeAsync(async () =>
    {
        if (_disposed)
        {
            return;
        }

        var center = new LyraGeoPoint(latitude, longitude);
        var centerMoved = !Same(center, _center);
        var zoomMoved = zoom != _zoom;
        _center = center;
        _zoom = zoom;
        if (!centerMoved && !zoomMoved)
        {
            return;
        }

        StateHasChanged();
        if (centerMoved)
        {
            await CenterChanged.InvokeAsync(center);
        }

        if (zoomMoved)
        {
            await ZoomChanged.InvokeAsync(zoom);
        }
    });

    // A click on the map that was not a drag, at the place under the pointer.
    internal Task HandleMapClickAsync(double latitude, double longitude)
        => _disposed ? Task.CompletedTask : InvokeAsync(() => OnMapClick.InvokeAsync(new LyraGeoPoint(latitude, longitude)));

    // A draggable marker dropped or moved by a key, named by its place in the list sent last; an index the host has since
    // taken away is dropped.
    internal Task HandleMarkerMovedAsync(int index, double latitude, double longitude)
        => _disposed || (uint)index >= (uint)_sentMarkers.Count
            ? Task.CompletedTask
            : InvokeAsync(() => OnMarkerMoved.InvokeAsync(new LyraMapMarkerMove(_sentMarkers[index], new LyraGeoPoint(latitude, longitude))));

    // A line clicked without a drag, named by its place in the list sent last.
    internal Task HandleLineClickAsync(int index)
        => _disposed || (uint)index >= (uint)_sentLines.Count
            ? Task.CompletedTask
            : InvokeAsync(() => OnLineClick.InvokeAsync(_sentLines[index]));

    // A draggable line pulled from a place of its stretch "segment" to the release; a stretch the line does not have is dropped.
    internal Task HandleLineDragAsync(int index, int segment, double fromLatitude, double fromLongitude, double toLatitude, double toLongitude)
    {
        if (_disposed || (uint)index >= (uint)_sentLines.Count || (uint)segment >= (uint)(_sentLines[index].Points.Count - 1))
        {
            return Task.CompletedTask;
        }

        var drag = new LyraMapLineDrag(_sentLines[index], segment, new LyraGeoPoint(fromLatitude, fromLongitude), new LyraGeoPoint(toLatitude, toLongitude));
        return InvokeAsync(() => OnLineDrag.InvokeAsync(drag));
    }

    Task IMapBridgeHost.HandleViewChangedAsync(double latitude, double longitude, int zoom) => HandleViewChangedAsync(latitude, longitude, zoom);

    Task IMapBridgeHost.HandleMapClickAsync(double latitude, double longitude) => HandleMapClickAsync(latitude, longitude);

    Task IMapBridgeHost.HandleMarkerMovedAsync(int index, double latitude, double longitude) => HandleMarkerMovedAsync(index, latitude, longitude);

    Task IMapBridgeHost.HandleLineClickAsync(int index) => HandleLineClickAsync(index);

    Task IMapBridgeHost.HandleLineDragAsync(int index, int segment, double fromLatitude, double fromLongitude, double toLatitude, double toLongitude)
        => HandleLineDragAsync(index, segment, fromLatitude, fromLongitude, toLatitude, toLongitude);

    // A length for an SVG attribute, written with a dot whatever the culture.
    internal static string Pixels(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    internal static LyraIconName IconOf(LyraMapMarker marker) => marker.Icon ?? marker.Kind switch
    {
        LyraMapMarkerKind.Start => LyraIconName.Play,
        LyraMapMarkerKind.Waypoint => LyraIconName.Circle,
        LyraMapMarkerKind.End => LyraIconName.Flag,
        _ => LyraIconName.MapPin
    };

    private static string LineClass(LyraMapLine line)
        => CssClassBuilder.Combine(["lyra-map__line", $"lyra-map__line--{line.Tone.ToString().ToLowerInvariant()}", line.Class]);

    private static string MarkerClass(LyraMapMarker marker)
        => $"lyra-map__marker lyra-map__marker--{marker.Kind.ToString().ToLowerInvariant()}";

    private static string? ColorOf(LyraMapLine line) => MapInput.IsColor(line.Color) ? line.Color!.Trim() : null;

    private static double[] Flatten(LyraMapLine line)
    {
        var values = new double[line.Points.Count * 2];
        for (var index = 0; index < line.Points.Count; index++)
        {
            values[index * 2] = line.Points[index].Latitude;
            values[index * 2 + 1] = line.Points[index].Longitude;
        }

        return values;
    }

    private static bool Same(LyraGeoPoint first, LyraGeoPoint second)
        => Math.Abs(first.Latitude - second.Latitude) < Tolerance && Math.Abs(first.Longitude - second.Longitude) < Tolerance;

    private static void EnsurePoint(LyraGeoPoint point, string what)
    {
        if (!point.IsFinite)
        {
            throw new ArgumentException($"LyraMap: {what} must have a numeric latitude and longitude, not ({point.Latitude}, {point.Longitude}).", what);
        }
    }

    // After the first set: what the host changed since the last one, and what the script must be told for it.
    private void NoteChanges(string options)
    {
        if (options != _seenOptions)
        {
            _pushOptions = true;
            var clamped = ClampZoom(_zoom);
            _pushView |= clamped != _zoom;
            _zoom = clamped;
        }

        if (!Same(Center, _seenCenter!.Value) || Zoom != _seenZoom)
        {
            var center = Center.ToMercatorRange();
            var zoom = ClampZoom(Zoom);
            if (!Same(center, _center) || zoom != _zoom)
            {
                _center = center;
                _zoom = zoom;
                _pushView = true;
            }
        }

        _pushLayers |= !ReferenceEquals(TileLayers, _seenLayers);
        if (!ReferenceEquals(Lines, _seenLines) || !ReferenceEquals(Markers, _seenMarkers))
        {
            _pushContent = true;
            _pushFit |= FitToContent;
        }

        _pushFit |= FitToContent && !_seenFit;
    }

    private void ValidateContent()
    {
        for (var index = 0; index < Lines.Count; index++)
        {
            var line = Lines[index] ?? throw new ArgumentException($"LyraMap: line {index} is null.", nameof(Lines));
            if (line.Points is null || line.Points.Count < 2)
            {
                throw new ArgumentException($"LyraMap: line {index} must have two points at least.", nameof(Lines));
            }

            if (!double.IsFinite(line.Width) || line.Width <= 0 || line.Width > MaxLineWidth)
            {
                throw new ArgumentException($"LyraMap: the width of line {index} must be above zero and at most {MaxLineWidth}, not {line.Width}.", nameof(Lines));
            }

            foreach (var point in line.Points)
            {
                EnsurePoint(point, $"{nameof(Lines)}[{index}]");
            }
        }

        for (var index = 0; index < Markers.Count; index++)
        {
            var marker = Markers[index] ?? throw new ArgumentException($"LyraMap: marker {index} is null.", nameof(Markers));
            if (string.IsNullOrWhiteSpace(marker.Label))
            {
                throw new ArgumentException($"LyraMap: marker {index} must have a label, its accessible name.", nameof(Markers));
            }

            EnsurePoint(marker.Point, $"{nameof(Markers)}[{index}]");
        }
    }

    private int ClampZoom(int zoom) => Math.Clamp(zoom, EffectiveMinZoom, EffectiveMaxZoom);

    private async Task ZoomByAsync(int delta)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var module = await ModuleAsync();
        ObjectDisposedException.ThrowIf(module is null, this);
        // A lost circuit ends the call here: the circuit is gone: there is no view left to zoom.
        _ = await ScriptCall.RunAsync(async () =>
        {
            await module!.InvokeVoidAsync("zoomBy", _root, delta);
        });
    }

    private Task<IJSObjectReference?> ModuleAsync()
        => _moduleTask ??= LyraScriptModule.ImportAsync(JavaScript, LyraModules.Map, () => _disposed);
}
