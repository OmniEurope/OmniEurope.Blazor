namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A line of an <see cref="LyraMap"/> the reader pulled (<see cref="LyraMapLine.Draggable"/>), raised by
/// <see cref="LyraMap.OnLineDrag"/> when the drag ends: the host typically inserts a waypoint at <see cref="To"/> after
/// the point <see cref="Segment"/> of the line and draws the new route.
/// </summary>
/// <param name="Line">The line, as the host gave it.</param>
/// <param name="Segment">
/// The index in <see cref="LyraMapLine.Points"/> of the point that starts the stretch the reader grabbed: the stretch runs
/// from <c>Points[Segment]</c> to <c>Points[Segment + 1]</c>.
/// </param>
/// <param name="From">The place on the line where the drag started (the point of that stretch nearest the press).</param>
/// <param name="To">The place where the reader released it.</param>
public sealed record LyraMapLineDrag(LyraMapLine Line, int Segment, LyraGeoPoint From, LyraGeoPoint To);
