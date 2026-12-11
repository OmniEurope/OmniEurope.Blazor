namespace OmniEurope.Blazor.Components;

/// <summary>
/// What the <see cref="MapInteropBridge"/> of an <see cref="OmniMap"/> forwards to the component: what the reader did on
/// the map, as <c>omni-map.js</c> reports it. Markers and lines are named by their position in the lists the map last
/// gave the script.
/// </summary>
internal interface IMapBridgeHost
{
    /// <summary>The view the reader moved to (drag, wheel, double click, keys, zoom buttons) or the map framed.</summary>
    Task HandleViewChangedAsync(double latitude, double longitude, int zoom);

    /// <summary>A click on the map that was neither a drag nor on a marker, a line the host listens to, or a control.</summary>
    Task HandleMapClickAsync(double latitude, double longitude);

    /// <summary>A draggable marker the reader dropped or moved with an arrow key, at its new place.</summary>
    Task HandleMarkerMovedAsync(int index, double latitude, double longitude);

    /// <summary>A click on a line, without a drag.</summary>
    Task HandleLineClickAsync(int index);

    /// <summary>A draggable line pulled from a place of one of its stretches to the place it was released.</summary>
    Task HandleLineDragAsync(int index, int segment, double fromLatitude, double fromLongitude, double toLatitude, double toLongitude);
}
