using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Media;

/// <summary>
/// Two video tiles on the same stream, each with a drawing layer, that exchange their strokes through this page (a tile
/// transports nothing), a demonstration stream made in the module of the page itself (<c>wwwroot/media-tile-demo.js</c>, from
/// an animated canvas) or the camera, and the export of the frame with its strokes as a PNG.
/// </summary>
public sealed partial class MediaTileExample : IAsyncDisposable
{
    private const string DemoModule = "./_content/LyraEuropa.Blazor.Showcase.Examples/media-tile-demo.js";

    private LyraMediaTile? _first;
    private LyraMediaTile? _second;
    private IJSObjectReference? _module;
    private IJSObjectReference? _demo;
    private IJSObjectReference? _camera;
    private bool _useCamera;
    private bool _disposed;

    /// <summary>Shows the stream; off, the tiles are in their no-stream state (initials on a disc).</summary>
    [Parameter]
    public bool HasStream { get; set; } = true;

    /// <summary>How the picture fills each tile: all of it, with bands, or the whole tile, cut off.</summary>
    [Parameter]
    public LyraMediaFit Fit { get; set; }

    /// <summary>The video plays without sound; a remote peer's stream is not muted.</summary>
    [Parameter]
    public bool Muted { get; set; } = true;

    /// <summary>Shows the pop-out button on the first tile: its stream in a window of its own, for a second screen.</summary>
    [Parameter]
    public bool ShowPopOut { get; set; } = true;

    /// <summary>Shows the full-screen button in the action bar of each tile.</summary>
    /// <summary>Lets the first tile zoom and be dragged.</summary>
    [Parameter]
    public bool Zoomable { get; set; } = true;

    /// <summary>Shows the zoom buttons of the first tile while it zooms.</summary>
    [Parameter]
    public bool ShowZoom { get; set; } = true;

    [Parameter]
    public bool ShowFullscreen { get; set; } = true;

    /// <summary>Shows the muted-microphone icon.</summary>
    [Parameter]
    public bool MicrophoneMuted { get; set; }

    /// <summary>Shows the screen-sharing icon.</summary>
    [Parameter]
    public bool ScreenSharing { get; set; }

    /// <summary>Shows the camera icon.</summary>
    [Parameter]
    public bool CameraActive { get; set; }

    /// <summary>The state of the stream shown in the middle of each tile (LyraMediaTile.Status); null shows none.</summary>
    [Parameter]
    public string? Status { get; set; }

    /// <summary>The colour of the state of the stream.</summary>
    [Parameter]
    public LyraTone StatusTone { get; set; } = LyraTone.Info;

    /// <summary>Shows the drawing layer over the picture of each tile.</summary>
    [Parameter]
    public bool Drawing { get; set; } = true;

    /// <summary>Shows the drawing toolbar above each tile.</summary>
    [Parameter]
    public bool ShowDrawingToolbar { get; set; } = true;

    /// <summary>Shows the strokes of each tile without letting the pointer draw or erase.</summary>
    [Parameter]
    public bool DrawingReadOnly { get; set; }

    /// <summary>What the pointer does on the drawing layers: draw or erase whole strokes.</summary>
    [Parameter]
    public LyraInkTool Tool { get; set; }

    /// <summary>Raised when a toolbar chooses the pen or the eraser.</summary>
    [Parameter]
    public EventCallback<LyraInkTool> ToolChanged { get; set; }

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    private ILogger<MediaTileExample> Logger { get; set; } = default!;

    private IReadOnlyList<LyraInkStroke> StrokesA { get; set; } = [];

    private IReadOnlyList<LyraInkStroke> StrokesB { get; set; } = [];

    private string? Exported { get; set; }

    // The state of the first tile's window, from PopOutChanged and PopOutBlocked: open, closed or blocked.
    private string PopOutState { get; set; } = "closed";

    // The zoom level of the first tile, bound to it: 1 is 100 %.
    private double ZoomLevel { get; set; } = 1;

    private int ExportKilobytes { get; set; }

    // The name of the first tile, which titles its pop-out window; the rename button swaps it.
    private string FirstName { get; set; } = "Ada Lovelace";

    private string Message { get; set; } = "The demo stream is an animated canvas captured by captureStream(30): no permission needed.";

    private IJSObjectReference? CurrentStream => HasStream ? (_useCamera ? _camera : _demo) : null;

    /// <summary>Makes the demonstration stream once, in the browser, as an application would make its own.</summary>
    /// <param name="firstRender">True on the first render.</param>
    /// <returns>A task that completes when the stream is made and shown.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        _module = await JavaScript.InvokeAsync<IJSObjectReference>("import", DemoModule);
        _demo = await _module.InvokeAsync<IJSObjectReference>("createDemoStream", 640, 480, "Demo stream");
        if (_disposed)
        {
            await ReleaseAsync(_demo);
            return;
        }

        StateHasChanged();
    }

    /// <summary>Stops the streams this page made (the tiles never stop a stream) and releases its module.</summary>
    /// <returns>A task that completes when everything is released.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        try
        {
            await ReleaseAsync(_demo);
            await ReleaseAsync(_camera);
            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException exception)
        {
            // Blazor Server only: the circuit is gone, and the browser page with the streams it held.
            LogStreamsGoneWithCircuit(Logger, exception);
        }
    }

    private void RenameFirst() => FirstName = FirstName == "Ada Lovelace" ? "Ada Byron" : "Ada Lovelace";

    private void PopOutChanged(bool open) => PopOutState = open ? "open" : "closed";

    private void PopOutBlocked()
    {
        PopOutState = "blocked";
        Message = "The browser blocked the window: allow popups for this site, then try again.";
    }

    private void DrawnOnFirst(LyraInkStroke stroke) => StrokesB = [.. StrokesB, stroke];

    private void DrawnOnSecond(LyraInkStroke stroke) => StrokesA = [.. StrokesA, stroke];

    private void RemovedOnFirst(IReadOnlyList<LyraInkStroke> removed) => StrokesB = Without(StrokesB, removed);

    private void RemovedOnSecond(IReadOnlyList<LyraInkStroke> removed) => StrokesA = Without(StrokesA, removed);

    private static IReadOnlyList<LyraInkStroke> Without(IReadOnlyList<LyraInkStroke> strokes, IReadOnlyList<LyraInkStroke> removed)
    {
        var ids = removed.Select(stroke => stroke.Id).ToHashSet();
        return [.. strokes.Where(stroke => !ids.Contains(stroke.Id))];
    }

    private async Task UseCameraAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            var camera = await _module.InvokeAsync<IJSObjectReference>("useCamera");
            var previous = _camera;
            _camera = camera;
            _useCamera = true;

            // A second click opens a new camera stream: the former one is stopped, or the camera would stay on.
            await ReleaseAsync(previous);
            Message = "The camera is on: both tiles show it. Nothing is sent anywhere.";
        }
        catch (JSException exception)
        {
            Message = $"The camera cannot be used here ({FirstLine(exception.Message)}); the demo stream stays.";
        }
    }

    private async Task UseDemoAsync()
    {
        _useCamera = false;
        Message = "The demo stream is back.";
        await ReleaseAsync(_camera);
        _camera = null;
    }

    private Task FullscreenAsync() => _first is null ? Task.CompletedTask : _first.ToggleFullscreenAsync();

    private async Task ExportAsync()
    {
        if (_first is null)
        {
            return;
        }

        try
        {
            var png = await _first.ExportPngAsync();
            Exported = "data:image/png;base64," + Convert.ToBase64String(png);
            ExportKilobytes = Math.Max(1, png.Length / 1024);
            Message = "Exported.";
        }
        catch (InvalidOperationException exception)
        {
            Message = exception.Message;
        }
    }

    /// <summary>Stops the tracks of a stream this page made, then releases the browser object that held it.</summary>
    private async Task ReleaseAsync(IJSObjectReference? stream)
    {
        if (stream is null)
        {
            return;
        }

        if (_module is not null)
        {
            await _module.InvokeVoidAsync("stopStream", stream);
        }

        await stream.DisposeAsync();
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "The circuit closed before the demo streams were stopped: they went with the browser page.")]
    private static partial void LogStreamsGoneWithCircuit(ILogger logger, Exception exception);

    private static string FirstLine(string text) => text.Split('\n', 2)[0].Trim();
}
