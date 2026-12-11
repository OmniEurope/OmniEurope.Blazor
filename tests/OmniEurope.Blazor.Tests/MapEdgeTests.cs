using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The paths of <see cref="OmniMap"/> the main map tests do not reach: a longitude west of the date line, the key of a line
/// or a marker, a render after the disposal, a lost circuit at each script call, a change of the tile options, a null entry
/// in a list, and the bridge the script calls. Each test reads what the path does (markup, event, call to the script).
/// </summary>
public sealed class MapEdgeTests : MapTestContext
{
    private static OmniMapLine Line(double width = 5, string? tooltip = null, object? key = null)
        => new() { Points = [new(50.8466, 4.3528), new(50.8355, 4.3330)], Width = width, Tooltip = tooltip, Key = key };

    private static OmniMapMarker Marker(string label, object? key = null)
        => new() { Point = Brussels, Label = label, Key = key };

    private IReadOnlyList<object?> LastUpdate() => MapModule.Invocations["update"][^1].Arguments;

    [Theory]
    [InlineData(-190, 170)]
    [InlineData(-540, -180)]
    [InlineData(190, -170)]
    [InlineData(-180, -180)]
    [InlineData(180, 180)]
    [InlineData(0, 0)]
    public void ALongitude_IsBroughtBackBetweenMinus180And180_OnBothSides(double longitude, double expected)
    {
        var point = new OmniGeoPoint(10, longitude).ToMercatorRange();

        Assert.Equal(expected, point.Longitude, 9);
        Assert.Equal(10, point.Latitude);
    }

    [Fact]
    public void ACentreWestOfTheDateLine_IsGivenToTheScriptBroughtBackEast()
    {
        RenderMap(parameters => parameters.Add(m => m.Center, new OmniGeoPoint(-89, -190)));

        var view = (double[])LastUpdate()[6]!;
        Assert.Equal(-OmniGeoPoint.MaxLatitude, view[0]);
        Assert.Equal(170, view[1], 9);
    }

    [Fact]
    public void ALineOrMarkerKey_IsAccepted_AndTheListReplacedInAnotherOrderIsDrawnAndWiredInThatOrder()
    {
        var first = Marker("A", "a");
        var second = Marker("B", "b");
        var wide = Line(width: 9, tooltip: "Large", key: "wide");
        var thin = Line(width: 3, key: "thin");
        var pressed = new List<OmniMapMarker>();
        var map = RenderMap(parameters => parameters
            .Add(m => m.Markers, [first, second])
            .Add(m => m.Lines, [wide, thin])
            .Add(m => m.OnMarkerClick, marker => pressed.Add(marker)));
        Assert.Equal(["Large", null], map.FindAll("g[data-omni-map-line]").Select(group => group.GetAttribute("data-omni-tip")));

        map.Render(parameters => parameters.Add(m => m.Markers, [second, first]).Add(m => m.Lines, [thin, wide]));

        var buttons = map.FindAll("button.omni-map__marker");
        Assert.Equal(["B", "A"], buttons.Select(button => button.GetAttribute("aria-label")));
        var groups = map.FindAll("g[data-omni-map-line]");
        Assert.Equal([null, "Large"], groups.Select(group => group.GetAttribute("data-omni-tip")));
        Assert.Equal(["3", "9"], groups.Select(group => group.QuerySelector("path.omni-map__stroke")!.GetAttribute("stroke-width")));
        buttons[0].Click();
        Assert.Same(second, Assert.Single(pressed));
    }

    [Fact]
    public void ALineWithATooltipOfOnlySpaces_HasNoTip_AndNoLineDescription()
    {
        var map = RenderMap(parameters => parameters.Add(m => m.Id, "route").Add(m => m.Lines, [Line(tooltip: "   ")]));

        Assert.False(map.Find("g[data-omni-map-line]").HasAttribute("data-omni-tip"));
        Assert.Equal("route-help", map.Find("div.omni-map").GetAttribute("aria-describedby"));
    }

    [Fact]
    public async Task AMapDisposed_IgnoresALaterRender_AndTellsTheScriptNothing()
    {
        var map = RenderMap(parameters => parameters.Add(m => m.Markers, [Marker("A")]));
        await map.Instance.DisposeAsync();

        map.Render(parameters => parameters.Add(m => m.Markers, [Marker("A"), Marker("B")]));

        Assert.Single(MapModule.Invocations["attach"]);
        Assert.Single(MapModule.Invocations["update"]);
        Assert.Equal(2, map.FindAll("button.omni-map__marker").Count);
    }

    [Fact]
    public void ALostCircuit_WhileAttaching_IsIgnored_AndTheMapStaysRendered()
    {
        MapModule.SetupVoid("attach", _ => true).SetException(new JSDisconnectedException("circuit perdu"));

        var map = RenderMap(parameters => parameters.Add(m => m.Markers, [Marker("Gare")]));

        Assert.Single(MapModule.Invocations["attach"]);
        Assert.Empty(MapModule.Invocations["update"]);
        Assert.Single(map.FindAll("button.omni-map__marker"));
    }

    [Fact]
    public async Task ALostCircuit_WhileDetaching_IsIgnored_AndTheMapIsDisposed()
    {
        var map = RenderMap();
        MapModule.SetupVoid("detach", _ => true).SetException(new JSDisconnectedException("circuit perdu"));

        await map.Instance.DisposeAsync();

        Assert.Single(MapModule.Invocations["detach"]);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => map.Instance.ZoomInAsync());
    }

    [Fact]
    public async Task ALostCircuit_WhileZooming_IsIgnored()
    {
        var map = RenderMap();
        MapModule.SetupVoid("zoomBy", _ => true).SetException(new JSDisconnectedException("circuit perdu"));

        await map.Instance.ZoomInAsync();
        await map.Instance.ZoomOutAsync();

        Assert.Equal([1, -1], MapModule.Invocations["zoomBy"].Select(call => (int)call.Arguments[1]!));
    }

    [Fact]
    public void ANewMaximumZoomBelowTheView_ClampsItAndMovesTheScriptsView()
    {
        var map = RenderMap();

        map.Render(parameters => parameters.Add(m => m.MaxZoom, 10));

        Assert.Equal(2, MapModule.Invocations["update"].Count);
        Assert.Equal(OmniMap.DefaultTileUrl, LastUpdate()[1]);
        Assert.Equal(2, LastUpdate()[2]);
        Assert.Equal(10, LastUpdate()[3]);
        Assert.Null(LastUpdate()[4]);
        Assert.Null(LastUpdate()[5]);
        Assert.Equal([50.8466, 4.3528, 10d], (double[])LastUpdate()[6]!);
        Assert.True(map.FindAll(".omni-map__controls button")[0].HasAttribute("disabled"));
    }

    [Fact]
    public void ANewTileUrl_IsGivenToTheScript_WithoutMovingTheView()
    {
        var map = RenderMap();

        map.Render(parameters => parameters.Add(m => m.TileUrl, "/tiles/{z}/{x}/{y}.png"));

        Assert.Equal(2, MapModule.Invocations["update"].Count);
        Assert.Equal("/tiles/{z}/{x}/{y}.png", LastUpdate()[1]);
        Assert.Null(LastUpdate()[4]);
        Assert.Null(LastUpdate()[6]);
        Assert.False(map.FindAll(".omni-map__controls button")[0].HasAttribute("disabled"));
    }

    [Fact]
    public void ANullLineOrMarker_OrALineWithoutPoints_IsRefused_NamingItsPosition()
    {
        var line = Assert.Throws<ArgumentException>(() => RenderMap(parameters => parameters.Add(m => m.Lines, [Line(), null!])));
        var marker = Assert.Throws<ArgumentException>(() => RenderMap(parameters => parameters.Add(m => m.Markers, [Marker("A"), null!])));
        var points = Assert.Throws<ArgumentException>(() => RenderMap(parameters => parameters.Add(m => m.Lines, [new OmniMapLine { Points = null! }])));

        Assert.Contains("line 1 is null", line.Message, StringComparison.Ordinal);
        Assert.Equal("Lines", line.ParamName);
        Assert.Contains("marker 1 is null", marker.Message, StringComparison.Ordinal);
        Assert.Equal("Markers", marker.ParamName);
        Assert.Contains("line 0 must have two points at least", points.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheBridgeGivenToTheScript_ForwardsTheViewAndTheClick_ToTheHost()
    {
        var centres = new List<OmniGeoPoint>();
        var zooms = new List<int>();
        var clicks = new List<OmniGeoPoint>();
        var map = RenderMap(parameters => parameters
            .Add(m => m.CenterChanged, centre => centres.Add(centre))
            .Add(m => m.ZoomChanged, zoom => zooms.Add(zoom))
            .Add(m => m.OnMapClick, point => clicks.Add(point)));
        var bridge = ((DotNetObjectReference<MapInteropBridge>)MapModule.Invocations["attach"][0].Arguments[1]!).Value;

        await map.InvokeAsync(() => bridge.OnViewChanged(51, 5, 16));
        await map.InvokeAsync(() => bridge.OnMapClick(50.1, 4.2));

        Assert.Equal([new OmniGeoPoint(51, 5)], centres);
        Assert.Equal([16], zooms);
        Assert.Equal([new OmniGeoPoint(50.1, 4.2)], clicks);
    }

    [Fact]
    public void TheBridge_ForwardsEveryReportToItsHost_WithTheValuesItReceives_AndReturnsTheHostTask()
    {
        var host = new RecordingBridgeHost();
        var bridge = new MapInteropBridge(host);

        Assert.Same(host.Done, bridge.OnViewChanged(1.5, 2.5, 7));
        Assert.Same(host.Done, bridge.OnMapClick(3.5, 4.5));
        Assert.Same(host.Done, bridge.OnMarkerMoved(2, 5.5, 6.5));
        Assert.Same(host.Done, bridge.OnLineClick(1));
        Assert.Same(host.Done, bridge.OnLineDrag(0, 3, 7.5, 8.5, 9.5, 10.5));

        Assert.Equal(["view 1.5 2.5 7", "click 3.5 4.5", "marker 2 5.5 6.5", "line 1", "pull 0 3 7.5 8.5 9.5 10.5"], host.Calls);
    }

    private sealed class RecordingBridgeHost : IMapBridgeHost
    {
        public Task Done { get; } = Task.CompletedTask;

        public List<string> Calls { get; } = [];

        public Task HandleViewChangedAsync(double latitude, double longitude, int zoom) => Record($"view {latitude} {longitude} {zoom}");

        public Task HandleMapClickAsync(double latitude, double longitude) => Record($"click {latitude} {longitude}");

        public Task HandleMarkerMovedAsync(int index, double latitude, double longitude) => Record($"marker {index} {latitude} {longitude}");

        public Task HandleLineClickAsync(int index) => Record($"line {index}");

        public Task HandleLineDragAsync(int index, int segment, double fromLatitude, double fromLongitude, double toLatitude, double toLongitude)
            => Record($"pull {index} {segment} {fromLatitude} {fromLongitude} {toLatitude} {toLongitude}");

        private Task Record(FormattableString call)
        {
            Calls.Add(FormattableString.Invariant(call));
            return Done;
        }
    }
}
