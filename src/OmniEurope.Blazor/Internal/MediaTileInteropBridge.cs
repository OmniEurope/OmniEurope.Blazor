namespace OmniEurope.Blazor.Components;

/// <summary>
/// The only .NET object <c>omni-media-tile.js</c> can call: the full-screen state of the tile, told at every change
/// whoever caused it (the button, Escape, the browser), the close of its pop-out window by the user, and the zoom level
/// the user chose with the wheel, the keys or a pinch. Kept apart from the component so that the callable surface is
/// internal rather than public API.
/// </summary>
internal sealed class MediaTileInteropBridge(
    Func<bool, Task> onFullscreenChanged,
    Func<bool, Task> onPopOutChanged,
    Func<double, Task> onZoomChanged)
{
    [JSInvokable]
    public Task OnFullscreenChanged(bool fullscreen) => onFullscreenChanged(fullscreen);

    [JSInvokable]
    public Task OnPopOutChanged(bool open) => onPopOutChanged(open);

    [JSInvokable]
    public Task OnZoomChanged(double level) => onZoomChanged(level);
}
