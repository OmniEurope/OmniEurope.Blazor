using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What a host can let the reader do on an <see cref="LyraMap"/> beyond panning and zooming: layers of tiles over the base
/// ones, markers moved by drag or keys, lines clicked or pulled. Here the markup each one needs (layer elements,
/// attributions, the flags the script reads, the hit band, the move help), the checks of the layers, what the component
/// tells its module, and the reports of the script turned into the host's events. The gestures themselves are the script's
/// (tests/js/map.test.mjs) and the showcase probe's.
/// </summary>
public sealed class MapInteractionTests : MapTestContext
{
    private const string Traffic = "/tiles/traffic/{z}/{x}/{y}.png";
    private const string Radar = "https://radar.example/{z}/{x}/{y}.png";

    private static readonly LyraMapLine Route = new() { Points = [new(50.8466, 4.3528), new(50.8466, 4.3728), new(50.8566, 4.3728)] };

    private static readonly LyraMapLine Alternative = new() { Points = [new(50.8466, 4.3528), new(50.8566, 4.3728)], Tone = LyraTone.Neutral };

    private IReadOnlyList<object?> LastUpdate() => MapModule.Invocations["update"][^1].Arguments;

    private MapInteropBridge BridgeOf() => ((DotNetObjectReference<MapInteropBridge>)MapModule.Invocations["attach"][0].Arguments[1]!).Value;

    // ----- Tile layers ---------------------------------------------------------------------------------

    [Fact]
    public void VisibleLayers_AreDrawnBetweenTheBaseTilesAndTheLines_AndTheirTemplatesAndOpacitiesGoToTheScript()
    {
        var map = RenderMap(parameters => parameters.Add(m => m.TileLayers,
        [
            new() { TileUrl = Traffic, Opacity = 0.8 },
            new() { TileUrl = "/hidden/{z}/{x}/{y}.png", Visible = false },
            new() { TileUrl = Radar, Opacity = 0.5 }
        ]));

        var layers = map.FindAll("[data-lyra-map-layer]");
        Assert.Equal(2, layers.Count);
        Assert.All(layers, layer => Assert.Equal("true", layer.GetAttribute("aria-hidden")));
        var children = map.Find("div.lyra-map").Children.Select(child => child.ClassName ?? string.Empty).ToList();
        Assert.Equal(["lyra-map__tiles", "lyra-map__layer", "lyra-map__layer", "lyra-map__lines"], children.Take(4));
        var update = LastUpdate();
        Assert.Equal(new[] { Traffic, Radar }, update[8]);
        Assert.Equal(new[] { 0.8, 0.5 }, update[9]);
    }

    [Fact]
    public void KeyedLayers_AreDrawnInTheOrderGiven_AndAReorderIsSentToTheScript()
    {
        LyraMapTileLayer traffic = new() { TileUrl = Traffic, Key = "traffic" };
        LyraMapTileLayer radar = new() { TileUrl = Radar, Key = "radar", Opacity = 0.5 };
        var map = RenderMap(parameters => parameters.Add(m => m.TileLayers, [traffic, radar]));
        Assert.Equal(2, map.FindAll("[data-lyra-map-layer]").Count);

        map.Render(parameters => parameters.Add(m => m.TileLayers, [radar, traffic]));

        Assert.Equal(2, map.FindAll("[data-lyra-map-layer]").Count);
        Assert.Equal(new[] { Radar, Traffic }, LastUpdate()[8]);
        Assert.Equal(new[] { 0.5, 1d }, LastUpdate()[9]);
    }

    [Fact]
    public void TheAttributionOfEachVisibleLayer_FollowsTheBaseOne()
    {
        var map = RenderMap(parameters => parameters.Add(m => m.TileLayers,
        [
            new() { TileUrl = Traffic, Attribution = "© TomTom" },
            new() { TileUrl = Radar, Attribution = "© Radar caché", Visible = false },
            new() { TileUrl = Radar }
        ]));

        var corner = map.Find(".lyra-map__attribution");
        Assert.Single(corner.QuerySelectorAll("a"));
        Assert.Equal(["© TomTom"], corner.QuerySelectorAll(".lyra-map__layer-attribution").Select(span => span.TextContent));
    }

    [Fact]
    public void AnotherListOfLayers_IsSentAgain_TheSameListIsNot()
    {
        IReadOnlyList<LyraMapTileLayer> layers = [new() { TileUrl = Traffic }];
        var map = RenderMap(parameters => parameters.Add(m => m.TileLayers, layers));

        map.Render(parameters => parameters.Add(m => m.TileLayers, layers).Add(m => m.Zoom, 14));
        Assert.Null(LastUpdate()[8]);

        map.Render(parameters => parameters.Add(m => m.TileLayers, [new() { TileUrl = Traffic, Visible = false }]));
        Assert.Equal(Array.Empty<string>(), LastUpdate()[8]);
        Assert.Empty(map.FindAll("[data-lyra-map-layer]"));
    }

    [Theory]
    [InlineData("tiles/{z}/{x}/{y}.png", 1)]
    [InlineData("https://radar.example/{z}/{x}.png", 1)]
    [InlineData(Traffic, -0.1)]
    [InlineData(Traffic, 1.5)]
    [InlineData(Traffic, double.NaN)]
    public void ALayerWithABadTemplateOrOpacity_IsRefused(string template, double opacity)
    {
        var error = Assert.Throws<ArgumentException>(() => RenderMap(parameters => parameters.Add(m => m.TileLayers, [new() { TileUrl = template, Opacity = opacity }])));

        Assert.Contains("tile layer 0", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANullLayerOrList_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => RenderMap(parameters => parameters.Add(m => m.TileLayers, [null!])));
        Assert.Throws<ArgumentNullException>(() => RenderMap(parameters => parameters.Add(m => m.TileLayers, null!)));
    }

    // ----- Movable markers -----------------------------------------------------------------------------

    [Fact]
    public void ADraggableMarker_IsFlaggedForTheScript_AndDescribedByTheMoveHelp()
    {
        var map = RenderMap(parameters => parameters.Add(m => m.Id, "trip").Add(m => m.Markers,
        [
            new() { Point = Brussels, Label = "Étape", Kind = LyraMapMarkerKind.Waypoint, Draggable = true },
            new() { Point = Brussels, Label = "Musée" }
        ]));

        var buttons = map.FindAll("[data-lyra-map-marker]");
        Assert.True(buttons[0].HasAttribute("data-lyra-map-draggable"));
        Assert.Equal("trip-move-help", buttons[0].GetAttribute("aria-describedby"));
        Assert.False(buttons[1].HasAttribute("data-lyra-map-draggable"));
        Assert.Null(buttons[1].GetAttribute("aria-describedby"));
        Assert.Equal("Flèches pour déplacer ce repère, avec Maj par grands pas.", map.Find("#trip-move-help").TextContent);
    }

    [Fact]
    public void WithoutADraggableMarker_ThereIsNoMoveHelp()
    {
        var map = RenderMap(parameters => parameters.Add(m => m.Id, "trip").Add(m => m.Markers, [new() { Point = Brussels, Label = "Musée" }]));

        Assert.Empty(map.FindAll("#trip-move-help"));
    }

    [Fact]
    public async Task AMarkerMovedByTheReader_IsRaisedWithTheMarkerAndItsNewPlace_AnUnknownIndexIsDropped()
    {
        var moves = new List<LyraMapMarkerMove>();
        LyraMapMarker stop = new() { Point = Brussels, Label = "Étape", Draggable = true };
        var map = RenderMap(parameters => parameters
            .Add(m => m.Markers, [new() { Point = Brussels, Label = "Départ" }, stop])
            .Add(m => m.OnMarkerMoved, move => moves.Add(move)));
        var bridge = BridgeOf();

        await map.InvokeAsync(() => bridge.OnMarkerMoved(1, 50.9, 4.4));
        await map.InvokeAsync(() => bridge.OnMarkerMoved(2, 50.9, 4.4));
        await map.InvokeAsync(() => bridge.OnMarkerMoved(-1, 50.9, 4.4));

        Assert.Equal([new LyraMapMarkerMove(stop, new LyraGeoPoint(50.9, 4.4))], moves);
    }

    [Fact]
    public async Task AReportedIndex_NamesAMarkerOfTheListLastSentToTheScript()
    {
        var moves = new List<LyraMapMarkerMove>();
        LyraMapMarker first = new() { Point = Brussels, Label = "A", Draggable = true };
        LyraMapMarker second = new() { Point = Brussels, Label = "B", Draggable = true };
        var map = RenderMap(parameters => parameters.Add(m => m.Markers, [first]).Add(m => m.OnMarkerMoved, move => moves.Add(move)));

        map.Render(parameters => parameters.Add(m => m.Markers, [second]));
        await map.InvokeAsync(() => BridgeOf().OnMarkerMoved(0, 51, 5));

        Assert.Same(second, Assert.Single(moves).Marker);
    }

    // ----- Clickable and draggable lines --------------------------------------------------------------

    [Fact]
    public void Lines_TakeNoPointer_WhileTheHostListensToNone()
    {
        var map = RenderMap(parameters => parameters.Add(m => m.Lines, [Route with { Draggable = true }]));

        var group = map.Find("[data-lyra-map-line]");
        Assert.False(group.HasAttribute("data-lyra-map-line-click"));
        Assert.False(group.HasAttribute("data-lyra-map-line-drag"));
        Assert.Empty(map.FindAll(".lyra-map__hit"));
        Assert.Single(map.FindAll("[data-lyra-map-pull]"));
    }

    [Fact]
    public void WithALineClickHandler_EveryLineIsClickable_OverABandAtLeast16PixelsWide()
    {
        var map = RenderMap(parameters => parameters
            .Add(m => m.Lines, [Route, Alternative with { Width = 20 }])
            .Add(m => m.OnLineClick, (LyraMapLine _) => { }));

        var groups = map.FindAll("[data-lyra-map-line]");
        Assert.All(groups, group => Assert.True(group.HasAttribute("data-lyra-map-line-click")));
        Assert.All(groups, group => Assert.False(group.HasAttribute("data-lyra-map-line-drag")));
        Assert.Equal(["16", "24"], map.FindAll(".lyra-map__hit").Select(path => path.GetAttribute("stroke-width")));
    }

    [Fact]
    public void WithALineDragHandler_OnlyADraggableLineCanBePulled()
    {
        var map = RenderMap(parameters => parameters
            .Add(m => m.Lines, [Route with { Draggable = true }, Alternative])
            .Add(m => m.OnLineDrag, (LyraMapLineDrag _) => { }));

        var groups = map.FindAll("[data-lyra-map-line]");
        Assert.True(groups[0].HasAttribute("data-lyra-map-line-drag"));
        Assert.False(groups[0].HasAttribute("data-lyra-map-line-click"));
        Assert.False(groups[1].HasAttribute("data-lyra-map-line-drag"));
        Assert.Single(map.FindAll(".lyra-map__hit"));
    }

    [Fact]
    public async Task ALineClickedOrPulled_IsRaisedWithTheLine_AndAStretchItDoesNotHaveIsDropped()
    {
        var clicked = new List<LyraMapLine>();
        var pulled = new List<LyraMapLineDrag>();
        var route = Route with { Draggable = true };
        var map = RenderMap(parameters => parameters
            .Add(m => m.Lines, [route, Alternative])
            .Add(m => m.OnLineClick, line => clicked.Add(line))
            .Add(m => m.OnLineDrag, drag => pulled.Add(drag)));
        var bridge = BridgeOf();

        await map.InvokeAsync(() => bridge.OnLineClick(1));
        await map.InvokeAsync(() => bridge.OnLineClick(2));
        await map.InvokeAsync(() => bridge.OnLineDrag(0, 1, 50.85, 4.3728, 50.86, 4.38));
        await map.InvokeAsync(() => bridge.OnLineDrag(0, 2, 50.85, 4.3728, 50.86, 4.38));
        await map.InvokeAsync(() => bridge.OnLineDrag(5, 0, 50.85, 4.3728, 50.86, 4.38));

        Assert.Same(Alternative, Assert.Single(clicked));
        Assert.Equal([new LyraMapLineDrag(route, 1, new LyraGeoPoint(50.85, 4.3728), new LyraGeoPoint(50.86, 4.38))], pulled);
    }

    [Fact]
    public async Task AfterTheDisposal_TheReportsOfTheScriptRaiseNothing()
    {
        var raised = 0;
        var map = RenderMap(parameters => parameters
            .Add(m => m.Lines, [Route with { Draggable = true }])
            .Add(m => m.Markers, [new() { Point = Brussels, Label = "A", Draggable = true }])
            .Add(m => m.OnLineClick, (LyraMapLine _) => raised++)
            .Add(m => m.OnLineDrag, (LyraMapLineDrag _) => raised++)
            .Add(m => m.OnMarkerMoved, (LyraMapMarkerMove _) => raised++));
        var bridge = BridgeOf();
        await map.Instance.DisposeAsync();

        await bridge.OnLineClick(0);
        await bridge.OnLineDrag(0, 0, 1, 2, 3, 4);
        await bridge.OnMarkerMoved(0, 1, 2);

        Assert.Equal(0, raised);
    }
}
