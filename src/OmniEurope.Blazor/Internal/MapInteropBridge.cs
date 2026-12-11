namespace OmniEurope.Blazor.Components;

/// <summary>
/// The only .NET object <c>omni-map.js</c> can call: the view the reader moved to (after a drag, a wheel turn, a double
/// click, a key or a zoom button), a click on the map that was not a drag, a marker moved, a line clicked or pulled. Kept
/// apart from the component so that the callable surface is internal rather than public API; it forwards to the map
/// through <see cref="IMapBridgeHost"/>.
/// </summary>
internal sealed class MapInteropBridge(IMapBridgeHost host)
{
    [JSInvokable]
    public Task OnViewChanged(double latitude, double longitude, int zoom) => host.HandleViewChangedAsync(latitude, longitude, zoom);

    [JSInvokable]
    public Task OnMapClick(double latitude, double longitude) => host.HandleMapClickAsync(latitude, longitude);

    [JSInvokable]
    public Task OnMarkerMoved(int index, double latitude, double longitude) => host.HandleMarkerMovedAsync(index, latitude, longitude);

    [JSInvokable]
    public Task OnLineClick(int index) => host.HandleLineClickAsync(index);

    [JSInvokable]
    public Task OnLineDrag(int index, int segment, double fromLatitude, double fromLongitude, double toLatitude, double toLongitude)
        => host.HandleLineDragAsync(index, segment, fromLatitude, fromLongitude, toLatitude, toLongitude);
}
