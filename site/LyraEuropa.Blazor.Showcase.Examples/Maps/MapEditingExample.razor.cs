using System.Globalization;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Maps;

/// <summary>
/// A trip edited on the map: draggable stops, a route pulled to add a stop, an alternative clicked to choose it, and a
/// layer of rail lines over the base tiles.
/// </summary>
public partial class MapEditingExample
{
    private const string RailTiles = "https://tiles.openrailwaymap.org/standard/{z}/{x}/{y}.png";

    // The detour of the other route: it passes by the Parc de Bruxelles between the first two stops.
    private static readonly LyraGeoPoint Park = new(50.8430, 4.3640);

    private static readonly LyraGeoPoint Brussels = new(50.8480, 4.3560);

    private readonly List<LyraGeoPoint> _points = [new(50.8355, 4.3330), new(50.8466, 4.3528), new(50.8603, 4.3610)];

    private bool _rails;

    private bool _strongRails;

    private IReadOnlyList<LyraGeoPoint> Points => _points;

    private bool Detour { get; set; }

    private string Last { get; set; } = "none yet";

    private IReadOnlyList<LyraMapLine> Routes { get; set; } = [];

    private IReadOnlyList<LyraMapMarker> Stops { get; set; } = [];

    private IReadOnlyList<LyraMapTileLayer> Layers { get; set; } = [];

    private bool Rails
    {
        get => _rails;
        set
        {
            _rails = value;
            RebuildLayers();
        }
    }

    private bool StrongRails
    {
        get => _strongRails;
        set
        {
            _strongRails = value;
            RebuildLayers();
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Rails = false;
        Redraw();
    }

    private void RebuildLayers()
        => Layers =
        [
            new()
            {
                TileUrl = RailTiles,
                Opacity = _strongRails ? 1 : 0.7,
                Visible = _rails,
                Attribution = "Rail lines © OpenRailwayMap (CC-BY-SA)"
            }
        ];

    private void MoveStop(LyraMapMarkerMove move)
    {
        var index = Stops.ToList().IndexOf(move.Marker);
        if (index >= 0)
        {
            _points[index] = move.Point;
            Last = $"{move.Marker.Label} moved to {Describe(move.Point)}";
            Redraw();
        }
    }

    private void Choose(LyraMapLine line)
    {
        // The chosen route is the accent line; the other one, clicked, becomes the choice.
        if (line.Tone == LyraTone.Neutral)
        {
            Detour = !Detour;
            Last = Detour ? "chose the route through the park" : "chose the direct route";
            Redraw();
        }
    }

    private void AddStop(LyraMapLineDrag drag)
    {
        // The chosen route runs through the stops, with the park after the first one on the detour: the stretch tells
        // which stops the new one goes between.
        var after = Detour && drag.Segment >= 1 ? drag.Segment - 1 : drag.Segment;
        _points.Insert(after + 1, drag.To);
        Last = $"stop added at {Describe(drag.To)}";
        Redraw();
    }

    private void Redraw()
    {
        IReadOnlyList<LyraGeoPoint> direct = [.. _points];
        IReadOnlyList<LyraGeoPoint> detour = [_points[0], Park, .. _points.Skip(1)];
        var chosen = Detour ? detour : direct;
        var other = Detour ? direct : detour;
        Routes =
        [
            new() { Points = other, Tone = LyraTone.Neutral, Width = 4, Tooltip = "Other route: click to choose it", Key = "other" },
            new() { Points = chosen, Tone = LyraTone.Accent, Width = 6, Draggable = true, Tooltip = "Chosen route: pull it to add a stop", Key = "chosen" }
        ];
        Stops = [.. _points.Select((point, index) => new LyraMapMarker
        {
            Point = point,
            Label = index == 0 ? "Start" : index == _points.Count - 1 ? "End" : $"Stop {index}",
            Kind = index == 0 ? LyraMapMarkerKind.Start : index == _points.Count - 1 ? LyraMapMarkerKind.End : LyraMapMarkerKind.Waypoint,
            Draggable = true,
            Key = index
        })];
    }

    private static string Describe(LyraGeoPoint point)
        => string.Create(CultureInfo.InvariantCulture, $"{point.Latitude:0.0000}, {point.Longitude:0.0000}");
}
