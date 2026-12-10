using System.Globalization;

namespace OmniEurope.Blazor.Components;

/// <summary>
/// A live video tile: shows a <c>MediaStream</c> the application owns (a WebRTC peer, a screen share, a camera), with the
/// name of its owner, status icons, host actions, a full-screen button, and an optional drawing layer laid exactly over
/// the picture. Nothing leaves the browser: the stream and the strokes stay there, and the host transports the strokes
/// itself.
/// </summary>
/// <remarks>
/// <para>
/// The stream is a reference to a JavaScript <c>MediaStream</c> the application made in its own module (for instance
/// returned from a function of that module as an <see cref="IJSObjectReference"/>). The tile sets it as the
/// <c>srcObject</c> of its video and nothing else: it never stops, clones or adds a track, and it releases only its own
/// handle (disposing the tile clears <c>srcObject</c>). The stream, its tracks and the reference stay the application's to
/// stop and dispose, and the reference must stay alive while it is the <see cref="Stream"/> of a tile. Without a stream
/// the tile shows a disc with the initials of its owner, still with its name and status icons.
/// </para>
/// <para>
/// The video is <c>autoplay</c> and <c>playsinline</c> and silent by default (<see cref="Muted"/>), which lets it start
/// without a user gesture and keeps one's own stream from echoing; a host sets <see cref="Muted"/> to false for the stream
/// of a remote peer (the browser may then wait for the first press or key before it plays the sound).
/// </para>
/// <para>
/// The drawing layer (<see cref="Drawing"/>) is an <see cref="OmniInkCanvas"/> the tile's script places over the picture
/// the video really shows, from the size of the video and the element: in <see cref="OmniMediaFit.Contain"/> the picture
/// without the bands beside it, in <see cref="OmniMediaFit.Cover"/> the whole picture, cut off by the tile. A stroke
/// coordinate is 0 to 1 of that picture, so a stroke means the same on every tile size and a host can send it to a tile
/// of another size. The canvas events are passed on (<see cref="StrokesChanged"/>, <see cref="StrokeAdded"/>,
/// <see cref="StrokesRemoved"/>) and the strokes a host gives (<see cref="Strokes"/>) are drawn without raising them, as for
/// the canvas. The drawing toolbar is above the picture, not over it. <see cref="DrawingReadOnly"/> shows the strokes
/// without accepting any: no toolbar, no stroke, and the pointer passes through the layer to the tile.
/// </para>
/// </remarks>
public partial class OmniMediaTile
{
    private const string ModulePath = OmniModules.MediaTile;
    private const string DefaultStrokeColor = "#ff3b30";
    private const string DefaultPickerColor = "#000000";

    private ElementReference _root;
    private OmniInkCanvas? _ink;
    private Task<IJSObjectReference?>? _moduleTask;
    private DotNetObjectReference<MediaTileInteropBridge>? _bridge;
    private IJSObjectReference? _appliedStream;
    private bool? _appliedMuted;
    private string? _appliedLayout;
    private IReadOnlyList<OmniInkStroke>? _seenStrokes;
    private IReadOnlyList<OmniInkStroke> _current = [];
    private OmniInkTool? _chosenTool;
    private OmniInkTool _seenTool;
    private string? _chosenColor;
    private string? _seenColor;
    private double? _chosenWidth;
    private double _seenWidth = double.NaN;
    private bool _fullscreen;
    private bool _poppedOut;
    private string? _appliedTitle;
    private double _zoom = MediaTileZoom.Minimum;
    private double _seenZoom = double.NaN;
    private string? _appliedZoom;
    private bool _attached;
    private bool _disposed;

    /// <summary>
    /// A reference to the JavaScript <c>MediaStream</c> to show, made by the application (in its own module) and kept by it:
    /// the tile sets it as the <c>srcObject</c> of its video, replaces it when this parameter changes and clears it when it
    /// becomes null, which shows the no-stream state (the initials on a disc). The tile never stops the tracks. Null by
    /// default.
    /// </summary>
    [Parameter]
    public IJSObjectReference? Stream { get; set; }

    /// <summary>
    /// The name of the stream's owner, in a label over the bottom of the video (on a translucent chip, so it reads on any
    /// video). It also gives the default <see cref="Label"/> and, without <see cref="Initials"/>, the initials of the
    /// no-stream state. Null, the default, shows no name.
    /// </summary>
    [Parameter]
    public string? Name { get; set; }

    /// <summary>
    /// The letters on the disc of the no-stream state. Null, the default, takes the first letter of each of the first two
    /// words of <see cref="Name"/>, in upper case; with neither, the disc shows a person icon.
    /// </summary>
    [Parameter]
    public string? Initials { get; set; }

    /// <summary>Whether to show the muted-microphone icon (its owner is muted). False by default.</summary>
    [Parameter]
    public bool MicrophoneMuted { get; set; }

    /// <summary>Whether to show the screen-sharing icon (the stream is a shared screen). False by default.</summary>
    [Parameter]
    public bool ScreenSharing { get; set; }

    /// <summary>Whether to show the camera icon (the stream is a camera that is filming). False by default.</summary>
    [Parameter]
    public bool CameraActive { get; set; }

    /// <summary>
    /// A short state of the stream, written by the application in its own language ("Connecting…", "Connection failed,
    /// retrying"), shown in the middle of the tile over the video or the initials, on a chip filled with the colour of
    /// <see cref="StatusTone"/>, and announced politely to screen readers (<c>role="status"</c>). The chip lets the pointer
    /// through to the drawing. Null, the default, or a blank text shows nothing.
    /// </summary>
    [Parameter]
    public string? Status { get; set; }

    /// <summary>The colour of the <see cref="Status"/> chip; <see cref="OmniTone.Info"/> by default.</summary>
    [Parameter]
    public OmniTone StatusTone { get; set; } = OmniTone.Info;

    private bool HasStatus => !string.IsNullOrWhiteSpace(Status);

    private string StatusClass => Css("omni-media-tile__notice-text", $"omni-media-tile__notice-text--{StatusTone.ToString().ToLowerInvariant()}");

    /// <summary>
    /// Whether the video plays without sound. True by default: playback starts without a user gesture and one's own
    /// stream never echoes. A host sets it to false for a remote peer's stream.
    /// </summary>
    [Parameter]
    public bool Muted { get; set; } = true;

    /// <summary>
    /// How the picture fills the tile: <see cref="OmniMediaFit.Contain"/>, the default, shows all of it with bands where
    /// its ratio differs; <see cref="OmniMediaFit.Cover"/> fills the tile and cuts off the rest.
    /// </summary>
    [Parameter]
    public OmniMediaFit Fit { get; set; }

    /// <summary>
    /// Whether the full-screen button is shown in the action bar. True by default. <see cref="ToggleFullscreenAsync"/>
    /// works whatever this says.
    /// </summary>
    [Parameter]
    public bool ShowFullscreen { get; set; } = true;

    /// <summary>
    /// Whether the pop-out button is shown in the action bar, before the full-screen button: it opens the tile's stream in
    /// a window of its own (see <see cref="PopOutAsync"/>), then closes that window. False by default. With it on, the
    /// action bar is shown even without <see cref="ShowFullscreen"/> and <see cref="ActionsContent"/>. The button is
    /// disabled while there is no <see cref="Stream"/>. <see cref="PopOutAsync"/> and <see cref="ClosePopOutAsync"/> work
    /// whatever this says.
    /// </summary>
    [Parameter]
    public bool ShowPopOut { get; set; }

    /// <summary>
    /// Raised with true when the pop-out window opens and with false when it closes, whoever closed it: the user closing
    /// the window, the button, <see cref="ClosePopOutAsync"/>, or <see cref="Stream"/> becoming null. Not raised when the
    /// tile is disposed (the window closes with it).
    /// </summary>
    [Parameter]
    public EventCallback<bool> PopOutChanged { get; set; }

    /// <summary>
    /// Raised when the browser refused to open the pop-out window (a popup blocker), from the button and from
    /// <see cref="PopOutAsync"/>, so the host can ask the user to allow popups for the site; nothing opened.
    /// </summary>
    [Parameter]
    public EventCallback PopOutBlocked { get; set; }

    /// <summary>
    /// Whether the pop-out window of the tile is open now (see <see cref="PopOutAsync"/>): the real state, which turns
    /// false whoever closed the window, and once the tile is disposed.
    /// </summary>
    public bool PoppedOut => _poppedOut;

    /// <summary>
    /// The host's buttons (capture, record, stop...), in the action bar over the top of the video, before the full-screen
    /// button. Null, the default, shows only the full-screen button.
    /// </summary>
    [Parameter]
    public RenderFragment? ActionsContent { get; set; }

    /// <summary>The accessible name of the tile. Null, the default, is the localized "Video of {name}" (or "Video" without a name).</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// Whether the drawing layer is shown and accepts strokes. Off by default. The layer is as large as the video picture
    /// and has no size while there is no stream or the picture has no size yet. With it off the strokes are neither shown
    /// nor part of an export.
    /// </summary>
    [Parameter]
    public bool Drawing { get; set; }

    /// <summary>
    /// The strokes of the drawing layer, the value of its <see cref="OmniInkCanvas"/> (see <see cref="OmniInkCanvas.Value"/>):
    /// coordinates 0 to 1 of the video picture. Empty by default; never null.
    /// </summary>
    [Parameter]
    public IReadOnlyList<OmniInkStroke> Strokes { get; set; } = [];

    /// <summary>Raised with the new list of strokes after the user draws, erases, undoes or clears (see <see cref="OmniInkCanvas.ValueChanged"/>).</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<OmniInkStroke>> StrokesChanged { get; set; }

    /// <summary>Raised with each stroke the user draws on this tile, never for <see cref="Strokes"/> the host gives (see <see cref="OmniInkCanvas.StrokeAdded"/>).</summary>
    [Parameter]
    public EventCallback<OmniInkStroke> StrokeAdded { get; set; }

    /// <summary>Raised with the strokes this tile removed (eraser, undo, clear), never for <see cref="Strokes"/> the host gives (see <see cref="OmniInkCanvas.StrokesRemoved"/>).</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<OmniInkStroke>> StrokesRemoved { get; set; }

    /// <summary>What the pointer does on the drawing layer: draw (<see cref="OmniInkTool.Pen"/>, the default) or erase whole strokes. The toolbar overrides it, raising <see cref="DrawingToolChanged"/>, until this parameter changes.</summary>
    [Parameter]
    public OmniInkTool DrawingTool { get; set; }

    /// <summary>Raised with the tool the user chose on the drawing toolbar.</summary>
    [Parameter]
    public EventCallback<OmniInkTool> DrawingToolChanged { get; set; }

    /// <summary>
    /// The colour of the next strokes, as a CSS colour. A bright red (<c>#ff3b30</c>) by default, which reads on most
    /// video. The toolbar colour field overrides it until this parameter changes.
    /// </summary>
    [Parameter]
    public string StrokeColor { get; set; } = DefaultStrokeColor;

    /// <summary>
    /// The width of the next strokes in CSS pixels at <see cref="OmniInkStroke.ReferenceWidth"/> (see <see cref="OmniInkCanvas.StrokeWidth"/>);
    /// above zero, 2 by default. The toolbar width slider overrides it until this parameter changes.
    /// </summary>
    [Parameter]
    public double StrokeWidth { get; set; } = 2;

    /// <summary>
    /// Whether the drawing toolbar (pen, eraser, colour, width, Undo, Clear) is shown while <see cref="Drawing"/> is on.
    /// True by default. It is a bar above the video, so it never covers the picture.
    /// </summary>
    [Parameter]
    public bool ShowDrawingToolbar { get; set; } = true;

    /// <summary>
    /// Whether the drawing layer only shows the strokes while <see cref="Drawing"/> is on: they are drawn exactly as in
    /// editing (same place on the picture, same export), but the pointer and the keyboard neither draw, erase, undo nor
    /// clear, so <see cref="StrokeAdded"/>, <see cref="StrokesChanged"/> and <see cref="StrokesRemoved"/> are never raised;
    /// the drawing toolbar is not shown, and the pointer passes through the layer to the tile (a click still selects it in
    /// an <see cref="OmniMediaStage{TItem}"/>). Off by default.
    /// </summary>
    [Parameter]
    public bool DrawingReadOnly { get; set; }

    /// <summary>
    /// Whether the picture can be zoomed and dragged, to read the details of a shared screen. Off by default. With it on,
    /// Ctrl and the wheel (or a trackpad pinch) zoom around the pointer; <c>+</c>, <c>-</c> and <c>0</c> zoom in, out and
    /// back to 100 % while the focus is in the tile (which then takes the focus itself) or on the main item of an
    /// <see cref="OmniMediaStage{TItem}"/> that holds it; the action bar holds zoom out, 100 % and zoom in
    /// (<see cref="ShowZoom"/>). A zoomed picture is dragged with the pointer, never leaving an empty edge (over an
    /// editable drawing layer, whose drag draws, with the middle button), and pinched and dragged with two fingers; at
    /// 100 % a swipe still scrolls the page. The level is shown for a moment and announced politely. The drawing layer
    /// follows the picture, so a stroke stays on the same point of it and its coordinates do not change; an export never
    /// depends on the zoom. The zoom stays in this browser, works in full screen and with either <see cref="Fit"/>, and
    /// the pop-out window shows the same part of the picture and takes the same commands. Off, the picture is back to
    /// 100 %.
    /// </summary>
    [Parameter]
    public bool Zoomable { get; set; }

    /// <summary>
    /// The zoom level, 1 for 100 %, kept between 1 and <see cref="MaxZoom"/> to the hundredth; 1 by default. It applies
    /// while <see cref="Zoomable"/> is on. The commands of the tile override it, raising <see cref="ZoomChanged"/>, until this
    /// parameter changes (bind it with <c>@bind-Zoom</c>).
    /// </summary>
    [Parameter]
    public double Zoom { get; set; } = MediaTileZoom.Minimum;

    /// <summary>Raised with the new level (1 for 100 %) after the user zoomed with the wheel, a key, a pinch or a button.</summary>
    [Parameter]
    public EventCallback<double> ZoomChanged { get; set; }

    /// <summary>The highest zoom level, 4 (400 %) by default; at least 1.</summary>
    [Parameter]
    public double MaxZoom { get; set; } = 4;

    /// <summary>
    /// Whether the zoom out, 100 % and zoom in buttons are shown in the action bar while <see cref="Zoomable"/> is on,
    /// before the pop-out and full-screen buttons. True by default; the wheel, the keys and the pinch work whatever this says.
    /// </summary>
    [Parameter]
    public bool ShowZoom { get; set; } = true;

    private bool ShowZoomButtons => Zoomable && ShowZoom;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    private string EffectiveLabel => !string.IsNullOrWhiteSpace(Label)
        ? Label
        : string.IsNullOrWhiteSpace(Name) ? Localize("MediaTileLabelUnnamed") : Localize("MediaTileLabel", Name);

    private string PopOutTitle => string.IsNullOrWhiteSpace(Name) ? EffectiveLabel : Name.Trim();

    private string PopOutButtonLabel => Localize(_poppedOut ? "MediaTileClosePopOut" : "MediaTilePopOut");

    private string AvatarText => !string.IsNullOrWhiteSpace(Initials) ? Initials.Trim() : InitialsOf(Name);

    private OmniInkTool CurrentTool => _chosenTool ?? DrawingTool;

    private string PenColor => _chosenColor ?? StrokeColor;

    private string PickerColor => IsHexColor(PenColor) ? PenColor : DefaultPickerColor;

    private double PenWidth => _chosenWidth ?? StrokeWidth;

    /// <summary>
    /// Refuses a missing <see cref="Strokes"/> and a <see cref="StrokeWidth"/> that is not above zero, takes a list of strokes
    /// the host gives that differs from the one the tile holds, drops the toolbar's tool, colour and width choices when the
    /// matching parameter changes, takes a new <see cref="Zoom"/> and keeps the level within <see cref="MaxZoom"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><see cref="Strokes"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="StrokeWidth"/> is not a finite number above zero, or <see cref="MaxZoom"/> is not a finite number of at least 1.
    /// </exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentNullException.ThrowIfNull(Strokes);
        if (!double.IsFinite(StrokeWidth) || StrokeWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(StrokeWidth), StrokeWidth, $"{nameof(StrokeWidth)} must be a number above zero.");
        }

        if (!double.IsFinite(MaxZoom) || MaxZoom < MediaTileZoom.Minimum)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxZoom), MaxZoom, $"{nameof(MaxZoom)} must be a number of at least 1.");
        }

        if (!Zoom.Equals(_seenZoom))
        {
            _seenZoom = Zoom;
            _zoom = Zoom;
        }

        _zoom = MediaTileZoom.Clamp(_zoom, MaxZoom);

        if (!ReferenceEquals(Strokes, _seenStrokes))
        {
            _seenStrokes = Strokes;
            _current = Strokes;
        }

        if (DrawingTool != _seenTool)
        {
            _seenTool = DrawingTool;
            _chosenTool = null;
        }

        if (!string.Equals(StrokeColor, _seenColor, StringComparison.Ordinal))
        {
            _seenColor = StrokeColor;
            _chosenColor = null;
        }

        if (StrokeWidth != _seenWidth)
        {
            _seenWidth = StrokeWidth;
            _chosenWidth = null;
        }
    }

    /// <summary>
    /// Attaches the script on the first render, then gives it what changed since the last render: the sound, the stream, the
    /// fit and drawing layer it places the overlay for, and the zoom. Does nothing once disposed, and ignores a lost circuit.
    /// </summary>
    /// <param name="firstRender">True on the first render.</param>
    /// <returns>A task that completes when the script calls are done.</returns>
    protected override Task OnAfterRenderAsync(bool firstRender) =>
        OmniScriptModule.AfterRenderAsync(() => _disposed, ModuleAsync, ApplyScriptAsync);

    /// <summary>The script step of <see cref="OnAfterRenderAsync"/>: attaches the tile once, then sends the sound, stream and overlay that changed.</summary>
    private async Task ApplyScriptAsync(IJSObjectReference module)
    {
        if (!_attached)
        {
            _attached = true;
            _bridge = DotNetObjectReference.Create(new MediaTileInteropBridge(HandleFullscreenAsync, HandlePopOutChangedAsync, HandleZoomChangedAsync));
            await module.InvokeVoidAsync("attach", _root, _bridge);
        }

        if (_appliedMuted != Muted)
        {
            _appliedMuted = Muted;
            await module.InvokeVoidAsync("setMuted", _root, Muted);
        }

        if (!ReferenceEquals(_appliedStream, Stream))
        {
            _appliedStream = Stream;
            await module.InvokeVoidAsync("setStream", _root, Stream);
            if (Stream is null)
            {
                // The script closed the pop-out window with the stream: nothing is left to show.
                await SetPoppedOutAsync(false);
            }
        }

        if (_poppedOut && !string.Equals(_appliedTitle, PopOutTitle, StringComparison.Ordinal))
        {
            _appliedTitle = PopOutTitle;
            await module.InvokeVoidAsync("retitlePopOut", _root, _appliedTitle);
        }

        var layout = $"{Fit}|{Drawing}";
        if (layout != _appliedLayout)
        {
            _appliedLayout = layout;
            await module.InvokeVoidAsync("refresh", _root);
        }

        if (ZoomState != _appliedZoom)
        {
            _appliedZoom = ZoomState;
            await module.InvokeVoidAsync("setZoom", _root, Zoomable, _zoom, MaxZoom);
        }
    }

    // What the script holds of the zoom; a level it told itself is recorded here so it is not sent back.
    private string ZoomState => string.Create(CultureInfo.InvariantCulture, $"{Zoomable}|{_zoom}|{MaxZoom}");

    /// <summary>
    /// Detaches the script, closes the pop-out window (without raising <see cref="PopOutChanged"/>), clears the video's
    /// source (the stream and its tracks stay the application's) and releases the script and its .NET reference.
    /// </summary>
    /// <returns>A task that completes when the script is released.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _poppedOut = false;
        await OmniScriptModule.DetachAndReleaseAsync(_moduleTask, _root);

        _bridge?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Makes the tile full screen, or brings it back. The browser may refuse (no user gesture, no support): the tile then
    /// stays as it is, and its button and label always show the real state. The state follows the browser, so leaving full
    /// screen with Escape is seen too.
    /// </summary>
    /// <returns>A task that completes when the browser has answered.</returns>
    /// <exception cref="ObjectDisposedException">The tile has been disposed.</exception>
    public async Task ToggleFullscreenAsync()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var module = await ModuleAsync();
        ObjectDisposedException.ThrowIf(module is null, this);
        var now = await module!.InvokeAsync<bool>("toggleFullscreen", _root);
        await InvokeAsync(() =>
        {
            if (!_disposed && now != _fullscreen)
            {
                _fullscreen = now;
                StateHasChanged();
            }
        });
    }

    /// <summary>
    /// Shows the tile's stream in a browser window of its own (to put it on a second screen while the page stays open), or
    /// brings that window to the front when it is already open. The window shows the same <c>MediaStream</c> object as
    /// the tile, with no copy and no new connection, fills itself with the picture on black, is titled with
    /// <see cref="Name"/> (the tile's accessible name without one) and is always muted: the sound stays with the tile, as
    /// two players of one stream would echo. A browser may refuse to open it (a popup blocker, often without a user
    /// gesture): nothing opens, the method returns false and <see cref="PopOutBlocked"/> is raised. The window closes when
    /// the user closes it, with <see cref="ClosePopOutAsync"/> or the button, when <see cref="Stream"/> becomes null,
    /// when the page is left and when the tile is disposed; <see cref="PopOutChanged"/> reports each opening and each
    /// close but the one of the disposal.
    /// </summary>
    /// <returns>
    /// True when a window is open afterwards; false when the browser refused it, or when the tile has not been rendered
    /// with its stream yet (then <see cref="PopOutBlocked"/> is not raised).
    /// </returns>
    /// <exception cref="InvalidOperationException">There is no <see cref="Stream"/>: there is nothing to show.</exception>
    /// <exception cref="ObjectDisposedException">The tile has been disposed.</exception>
    public async Task<bool> PopOutAsync()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Stream is null)
        {
            throw new InvalidOperationException($"{nameof(OmniMediaTile)} has no {nameof(Stream)}: there is nothing to show in a window.");
        }

        var module = await ModuleAsync();
        ObjectDisposedException.ThrowIf(module is null, this);
        var title = PopOutTitle;
        var open = await module!.InvokeAsync<bool?>("popOut", _root, title);
        if (open == true)
        {
            _appliedTitle = title;
            await SetPoppedOutAsync(true);
            return true;
        }

        if (open == false)
        {
            await InvokeAsync(() => _disposed ? Task.CompletedTask : PopOutBlocked.InvokeAsync());
        }

        return false;
    }

    /// <summary>
    /// Closes the pop-out window opened by <see cref="PopOutAsync"/> and raises <see cref="PopOutChanged"/> with false.
    /// Does nothing when no window is open, nor once the tile is disposed (the window closed with it).
    /// </summary>
    /// <returns>A task that completes when the window is closed.</returns>
    public async Task ClosePopOutAsync()
    {
        if (_disposed || !_poppedOut)
        {
            return;
        }

        // The window is open, so the module that opened it is loaded and held: the tile is not disposed.
        var module = await ModuleAsync();
        await module!.InvokeVoidAsync("closePopOut", _root);
        await SetPoppedOutAsync(false);
    }

    /// <summary>
    /// Draws the current video frame at its native size (<c>videoWidth</c> by <c>videoHeight</c>, scaled down with its ratio
    /// when a side is above 8192), then the strokes over it at the same relative positions and widths scaled like
    /// <see cref="OmniInkCanvas.ExportPngAsync"/> does, and returns the PNG file. The strokes are those of the drawing layer
    /// (none when <see cref="Drawing"/> is off); a stroke without an explicit colour is black. The image holds neither the
    /// name chip nor the icons nor the toolbar. The frame is read in the browser: nothing is sent anywhere.
    /// </summary>
    /// <param name="cancellationToken">Cancels the export, before or while the script draws; no partial image is returned.</param>
    /// <returns>The bytes of a PNG image.</returns>
    /// <exception cref="InvalidOperationException">There is no <see cref="Stream"/>, or its video has no frame yet (the picture is not decoded).</exception>
    /// <exception cref="ObjectDisposedException">The tile has been disposed.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<byte[]> ExportPngAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        if (Stream is null)
        {
            throw new InvalidOperationException($"{nameof(OmniMediaTile)} has no {nameof(Stream)}: there is no video frame to export.");
        }

        // The shared script load is not cancelled with this call: only this caller stops waiting for it.
        var module = await ModuleAsync().WaitAsync(cancellationToken);
        // Null only when the tile was disposed while its script loaded.
        ObjectDisposedException.ThrowIf(module is null, this);
        var (colors, widths, points) = InkStrokeCodec.Pack(Drawing ? _current : []);
        var png = await module!.InvokeAsync<byte[]?>("exportPng", cancellationToken, _root, colors, widths, points);
        return png ?? throw new InvalidOperationException("The video has no frame to export yet: its first picture is not decoded.");
    }

    /// <summary>The PNG of <see cref="ExportPngAsync"/> as a <c>data:image/png;base64,</c> address, for an <c>img</c> source or a download link.</summary>
    /// <param name="cancellationToken">Cancels the export, before or while the script draws; no partial address is returned.</param>
    /// <returns>The data URL of the image.</returns>
    /// <exception cref="InvalidOperationException">There is no <see cref="Stream"/>, or its video has no frame yet.</exception>
    /// <exception cref="ObjectDisposedException">The tile has been disposed.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<string> ExportDataUrlAsync(CancellationToken cancellationToken = default)
        => "data:image/png;base64," + Convert.ToBase64String(await ExportPngAsync(cancellationToken));

    // The full-screen state the script reports at every change, whoever caused it.
    internal Task HandleFullscreenAsync(bool fullscreen) => InvokeAsync(() =>
    {
        if (_disposed || fullscreen == _fullscreen)
        {
            return;
        }

        _fullscreen = fullscreen;
        StateHasChanged();
    });

    // The zoom level the user chose in the script (wheel, keys, pinch), which already shows it.
    internal Task HandleZoomChangedAsync(double level) => InvokeAsync(() =>
    {
        var next = MediaTileZoom.Clamp(level, MaxZoom);
        if (_disposed || !Zoomable || next == _zoom)
        {
            return Task.CompletedTask;
        }

        _zoom = next;
        _appliedZoom = ZoomState;
        StateHasChanged();
        return ZoomChanged.InvokeAsync(next);
    });

    private Task ZoomInAsync() => SetZoomAsync(_zoom * MediaTileZoom.Step);

    private Task ZoomOutAsync() => SetZoomAsync(_zoom / MediaTileZoom.Step);

    private Task ResetZoomAsync() => SetZoomAsync(MediaTileZoom.Minimum);

    // A button: the render that follows gives the script the new level.
    private Task SetZoomAsync(double level)
    {
        var next = MediaTileZoom.Clamp(level, MaxZoom);
        if (next == _zoom)
        {
            return Task.CompletedTask;
        }

        _zoom = next;
        return ZoomChanged.InvokeAsync(next);
    }

    // The pop-out state the script reports when the user closed the window.
    internal Task HandlePopOutChangedAsync(bool open) => SetPoppedOutAsync(open);

    private Task SetPoppedOutAsync(bool open) => InvokeAsync(() =>
    {
        if (_disposed || open == _poppedOut)
        {
            return Task.CompletedTask;
        }

        _poppedOut = open;
        StateHasChanged();
        return PopOutChanged.InvokeAsync(open);
    });

    private async Task TogglePopOutAsync()
    {
        if (_poppedOut)
        {
            await ClosePopOutAsync();
        }
        else
        {
            await PopOutAsync();
        }
    }

    // The first letter of each of the first two words, upper case; empty without a word. A letter is a whole text
    // element, so an accent or an emoji is never cut in two.
    internal static string InitialsOf(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var letters = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(word => new StringInfo(word).SubstringByTextElements(0, 1));
        return string.Concat(letters).ToUpperInvariant();
    }

    private Task HandleStrokesChanged(IReadOnlyList<OmniInkStroke> strokes)
    {
        _current = strokes;
        return StrokesChanged.InvokeAsync(strokes);
    }

    private Task SelectToolAsync(OmniInkTool tool)
    {
        if (tool == CurrentTool)
        {
            return Task.CompletedTask;
        }

        _chosenTool = tool;
        return DrawingToolChanged.InvokeAsync(tool);
    }

    private void ChooseColor(string? color) => _chosenColor = color;

    private void ChooseWidth(double width) => _chosenWidth = width;

    // The two buttons exist only while Drawing is on, and the same render gives the canvas its reference.
    private Task UndoAsync() => _ink!.UndoAsync();

    private Task ClearAsync() => _ink!.ClearAsync();

    private Task<IJSObjectReference?> ModuleAsync()
        => _moduleTask ??= OmniScriptModule.ImportAsync(JavaScript, ModulePath, () => _disposed);

    private static bool IsHexColor(string? value)
        => value is { Length: 7 } && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);
}
