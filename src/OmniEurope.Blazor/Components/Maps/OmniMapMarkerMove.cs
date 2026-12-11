namespace OmniEurope.Blazor.Components;

/// <summary>
/// A marker of an <see cref="OmniMap"/> the reader moved (<see cref="OmniMapMarker.Draggable"/>), raised by
/// <see cref="OmniMap.OnMarkerMoved"/> at the end of a drag or at each arrow key pressed on its focused button.
/// </summary>
/// <param name="Marker">The marker, as the host gave it (its <see cref="OmniMapMarker.Point"/> is still the old place).</param>
/// <param name="Point">The place the reader moved it to.</param>
public sealed record OmniMapMarkerMove(OmniMapMarker Marker, OmniGeoPoint Point);
