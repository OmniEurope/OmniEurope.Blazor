namespace OmniEurope.Blazor.Components;

/// <summary>
/// A line of an <see cref="OmniMap"/> the reader pulled (<see cref="OmniMapLine.Draggable"/>), raised by
/// <see cref="OmniMap.OnLineDrag"/> when the drag ends: the host typically inserts a waypoint at <see cref="To"/> after
/// the point <see cref="Segment"/> of the line and draws the new route.
/// </summary>
/// <param name="Line">The line, as the host gave it.</param>
/// <param name="Segment">
/// The index in <see cref="OmniMapLine.Points"/> of the point that starts the stretch the reader grabbed: the stretch runs
/// from <c>Points[Segment]</c> to <c>Points[Segment + 1]</c>.
/// </param>
/// <param name="From">The place on the line where the drag started (the point of that stretch nearest the press).</param>
/// <param name="To">The place where the reader released it.</param>
public sealed record OmniMapLineDrag(OmniMapLine Line, int Segment, OmniGeoPoint From, OmniGeoPoint To);
