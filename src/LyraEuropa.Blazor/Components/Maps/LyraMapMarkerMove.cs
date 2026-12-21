namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A marker of an <see cref="LyraMap"/> the reader moved (<see cref="LyraMapMarker.Draggable"/>), raised by
/// <see cref="LyraMap.OnMarkerMoved"/> at the end of a drag or at each arrow key pressed on its focused button.
/// </summary>
/// <param name="Marker">The marker, as the host gave it (its <see cref="LyraMapMarker.Point"/> is still the old place).</param>
/// <param name="Point">The place the reader moved it to.</param>
public sealed record LyraMapMarkerMove(LyraMapMarker Marker, LyraGeoPoint Point);
