using System.Globalization;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Maps;

/// <summary>A route through Brussels in three stretches coloured by the rain forecast, with its markers, framed by the map.</summary>
public partial class MapExample
{
    private static readonly LyraGeoPoint Flagey = new(50.8274, 4.3720);
    private static readonly LyraGeoPoint PorteDeNamur = new(50.8385, 4.3622);
    private static readonly LyraGeoPoint GareCentrale = new(50.8452, 4.3571);
    private static readonly LyraGeoPoint GareDuNord = new(50.8603, 4.3610);

    private static readonly IReadOnlyList<LyraMapLine> Route =
    [
        new() { Points = [Flagey, new(50.8300, 4.3680), new(50.8330, 4.3650), PorteDeNamur], Tone = LyraTone.Success, Tooltip = "08:00 to 08:05, dry", Text = "5 min" },
        new() { Points = [PorteDeNamur, new(50.8410, 4.3640), new(50.8443, 4.3638), GareCentrale], Tone = LyraTone.Warning, Tooltip = "08:05 to 08:10, light rain", Text = "5 min" },
        new() { Points = [GareCentrale, new(50.8467, 4.3525), new(50.8484, 4.3497), new(50.8530, 4.3530), GareDuNord], Tone = LyraTone.Danger, Width = 7, Tooltip = "08:10 to 08:15, heavy rain", Text = "7 min" }
    ];

    private static readonly IReadOnlyList<LyraMapMarker> Stops =
    [
        new() { Point = Flagey, Label = "Start: Place Flagey", Kind = LyraMapMarkerKind.Start },
        new() { Point = GareCentrale, Label = "Stop: Gare Centrale", Kind = LyraMapMarkerKind.Waypoint },
        new() { Point = GareDuNord, Label = "End: Gare du Nord", Kind = LyraMapMarkerKind.End },
        new() { Point = new(50.8396, 4.3560), Label = "Bike rental", Kind = LyraMapMarkerKind.Point }
    ];

    /// <summary>Whether the map frames the whole route (true by default) or opens on its bound centre and zoom.</summary>
    [Parameter]
    public bool Fit { get; set; } = true;

    private LyraGeoPoint Center { get; set; } = new(50.8466, 4.3528);

    private int Zoom { get; set; } = 13;

    private LyraGeoPoint? Clicked { get; set; }

    private LyraMapMarker? Pressed { get; set; }

    private void ShowClick(LyraGeoPoint point) => Clicked = point;

    private void ShowMarker(LyraMapMarker marker) => Pressed = marker;

    private static string Describe(LyraGeoPoint point)
        => string.Create(CultureInfo.InvariantCulture, $"{point.Latitude:0.00000}, {point.Longitude:0.00000}");
}
