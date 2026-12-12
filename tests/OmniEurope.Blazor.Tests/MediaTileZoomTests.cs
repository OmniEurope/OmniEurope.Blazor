using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The zoom of <see cref="OmniMediaTile"/> in bUnit: the markup it adds, the level it gives its script (setZoom), the
/// level the script reports through the bridge (wheel, keys, pinch) and the buttons, both raising
/// <see cref="OmniMediaTile.ZoomChanged"/>, the bounds and the validation. The transform, the drag, the pinch and the
/// drawing layer that follows the picture are the script's, covered by tests/js/media-zoom.test.mjs.
/// </summary>
public sealed class MediaTileZoomTests : OmniBunitContext
{
    private readonly BunitJSModuleInterop _module;

    public MediaTileZoomTests() => _module = JSInterop.SetupModule(OmniModules.MediaTile);

    private IRenderedComponent<OmniMediaTile> RenderTile(List<double> changes, Action<ComponentParameterCollectionBuilder<OmniMediaTile>>? configure = null)
        => Render<OmniMediaTile>(parameters =>
        {
            parameters.Add(t => t.Zoomable, true).Add(t => t.ZoomChanged, (double level) => changes.Add(level));
            configure?.Invoke(parameters);
        });

    private MediaTileInteropBridge Bridge
        => ((DotNetObjectReference<MediaTileInteropBridge>)Assert.Single(_module.Invocations["attach"]).Arguments[1]!).Value;

    private object?[] LastSetZoom => _module.Invocations["setZoom"][^1].Arguments.Skip(1).ToArray();

    [Fact]
    public void Off_ByDefault_NoZoomButtonNoLevelNoFocusStop_AndTheScriptIsToldTheZoomIsOff()
    {
        var tile = Render<OmniMediaTile>();

        var root = tile.Find("div.omni-media-tile");
        Assert.False(root.HasAttribute("tabindex"));
        Assert.False(root.HasAttribute("data-omni-media-zoomable"));
        Assert.Empty(tile.FindAll(".omni-media-tile__zoom-in, .omni-media-tile__zoom-out, .omni-media-tile__zoom-reset, .omni-media-tile__zoom-level"));
        Assert.True(tile.Find(".omni-media-tile__stage").HasAttribute("data-omni-media-stage"));
        Assert.Equal([false, 1d, 4d], LastSetZoom);
    }

    [Fact]
    public void Zoomable_MakesTheTileFocusable_ShowsTheThreeButtonsAndAPoliteLevel_AndGivesTheScriptTheLevel()
    {
        var tile = RenderTile([], parameters => parameters.Add(t => t.Zoom, 2).Add(t => t.MaxZoom, 5));

        var root = tile.Find("div.omni-media-tile");
        Assert.Equal("0", root.GetAttribute("tabindex"));
        Assert.True(root.HasAttribute("data-omni-media-zoomable"));
        Assert.Equal("Zoom arrière", tile.Find("button.omni-media-tile__zoom-out").GetAttribute("aria-label"));
        Assert.Equal("Revenir à 100 %", tile.Find("button.omni-media-tile__zoom-reset").GetAttribute("aria-label"));
        Assert.Equal("Zoom avant", tile.Find("button.omni-media-tile__zoom-in").GetAttribute("aria-label"));
        var level = tile.Find(".omni-media-tile__zoom-level");
        Assert.Equal("status", level.GetAttribute("role"));
        Assert.Equal("polite", level.GetAttribute("aria-live"));
        Assert.Equal("Zoom 200 %", level.TextContent);
        Assert.Equal([true, 2d, 5d], LastSetZoom);
    }

    [Fact]
    public void ShowZoomFalse_HidesTheButtons_ButKeepsTheZoomAndItsLevel()
    {
        var tile = RenderTile([], parameters => parameters.Add(t => t.ShowZoom, false));

        Assert.Empty(tile.FindAll(".omni-media-tile__zoom-in"));
        Assert.Single(tile.FindAll(".omni-media-tile__zoom-level"));
        Assert.Equal([true, 1d, 4d], LastSetZoom);
    }

    [Fact]
    public async Task TheButtons_ZoomByAQuarter_BackTo100_RaiseZoomChanged_AndGiveTheScriptTheNewLevel()
    {
        var changes = new List<double>();
        var tile = RenderTile(changes);
        Assert.True(tile.Find("button.omni-media-tile__zoom-out").HasAttribute("disabled"));
        Assert.True(tile.Find("button.omni-media-tile__zoom-reset").HasAttribute("disabled"));

        await tile.Find("button.omni-media-tile__zoom-in").ClickAsync(new());
        await tile.Find("button.omni-media-tile__zoom-in").ClickAsync(new());
        Assert.Equal([true, 1.56, 4d], LastSetZoom);
        await tile.Find("button.omni-media-tile__zoom-out").ClickAsync(new());
        await tile.Find("button.omni-media-tile__zoom-reset").ClickAsync(new());

        Assert.Equal([1.25, 1.56, 1.25, 1], changes);
        Assert.Equal([true, 1d, 4d], LastSetZoom);
        Assert.Equal("Zoom 100 %", tile.Find(".omni-media-tile__zoom-level").TextContent);
    }

    [Fact]
    public async Task AtTheMaximum_ZoomInIsDisabled_AndALevelAboveIsKeptToTheMaximum()
    {
        var changes = new List<double>();
        var tile = RenderTile(changes, parameters => parameters.Add(t => t.Zoom, 9).Add(t => t.MaxZoom, 2));

        Assert.True(tile.Find("button.omni-media-tile__zoom-in").HasAttribute("disabled"));
        Assert.Equal([true, 2d, 2d], LastSetZoom);

        await tile.InvokeAsync(() => Bridge.OnZoomChanged(7));

        Assert.Empty(changes);
    }

    [Fact]
    public async Task ALevelChosenInTheScript_RaisesZoomChanged_ShowsIt_AndIsNotSentBack()
    {
        var changes = new List<double>();
        var tile = RenderTile(changes);
        var sent = _module.Invocations["setZoom"].Count;

        await tile.InvokeAsync(() => Bridge.OnZoomChanged(2.345));

        Assert.Equal([2.35], changes);
        Assert.Equal("Zoom 235 %", tile.Find(".omni-media-tile__zoom-level").TextContent);
        Assert.Equal(sent, _module.Invocations["setZoom"].Count);
        Assert.False(tile.Find("button.omni-media-tile__zoom-reset").HasAttribute("disabled"));
    }

    [Fact]
    public async Task ALevelFromTheScript_IsIgnored_WhenTheZoomIsOff_OrUnchanged()
    {
        var changes = new List<double>();
        var tile = RenderTile(changes, parameters => parameters.Add(t => t.Zoom, 1.5));

        await tile.InvokeAsync(() => Bridge.OnZoomChanged(1.5));
        tile.Render(parameters => parameters.Add(t => t.Zoomable, false));
        await tile.InvokeAsync(() => Bridge.OnZoomChanged(3));

        Assert.Empty(changes);
        Assert.Equal([false, 1.5, 4d], LastSetZoom);
    }

    [Fact]
    public async Task ANewZoomParameter_ReplacesTheUsersLevel_AndTheSameValueGivenAgainDoesNot()
    {
        var changes = new List<double>();
        var tile = RenderTile(changes, parameters => parameters.Add(t => t.Zoom, 1));
        await tile.InvokeAsync(() => Bridge.OnZoomChanged(3));

        tile.Render(parameters => parameters.Add(t => t.Zoom, 1));
        Assert.Equal("Zoom 300 %", tile.Find(".omni-media-tile__zoom-level").TextContent);

        tile.Render(parameters => parameters.Add(t => t.Zoom, 2));
        Assert.Equal("Zoom 200 %", tile.Find(".omni-media-tile__zoom-level").TextContent);
        Assert.Equal([true, 2d, 4d], LastSetZoom);
    }

    [Fact]
    public void TheZoomButtons_AloneStillGetTheirToolbar()
    {
        var tile = RenderTile([], parameters => parameters.Add(t => t.ShowFullscreen, false));

        var toolbar = tile.Find(".omni-media-tile__actions");
        Assert.Equal("toolbar", toolbar.GetAttribute("role"));
        Assert.Equal(
            ["omni-media-tile__zoom-out", "omni-media-tile__zoom-reset", "omni-media-tile__zoom-in"],
            toolbar.QuerySelectorAll("button").Select(button => button.ClassList.First(name => name.StartsWith("omni-media-tile__", StringComparison.Ordinal))));
    }

    [Fact]
    public async Task AClickStillInFlight_OnADisabledZoomButton_ChangesNothing()
    {
        var changes = new List<double>();
        var tile = RenderTile(changes);
        var sent = _module.Invocations["setZoom"].Count;

        // At 100 % zoom out and reset are disabled, and a disabled button takes no click: the level cannot move.
        await tile.Find("button.omni-media-tile__zoom-out").ClickAsync(new());
        await tile.Find("button.omni-media-tile__zoom-reset").ClickAsync(new());

        Assert.Empty(changes);
        Assert.Equal(sent, _module.Invocations["setZoom"].Count);
        Assert.Equal("Zoom 100 %", tile.Find(".omni-media-tile__zoom-level").TextContent);
    }

    [Theory]
    [InlineData(double.NaN, 1)]
    [InlineData(double.PositiveInfinity, 1)]
    [InlineData(0.2, 1)]
    [InlineData(2.345, 2.35)]
    [InlineData(9, 4)]
    public void ALevel_IsKeptWithinTheBounds_AndOneThatIsNotANumberIs100(double level, double expected)
    {
        Assert.Equal(expected, MediaTileZoom.Clamp(level, 4));
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void MaxZoom_BelowOneOrNotANumber_IsRefused(double maximum)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => Render<OmniMediaTile>(parameters => parameters.Add(t => t.MaxZoom, maximum)));

        Assert.Equal(nameof(OmniMediaTile.MaxZoom), error.ParamName);
    }

    [Fact]
    public void TheLevel_IsLocalized()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

            var tile = RenderTile([], parameters => parameters.Add(t => t.Zoom, 1.5));

            Assert.Equal("Zoom 150%", tile.Find(".omni-media-tile__zoom-level").TextContent);
            Assert.Equal("Back to 100%", tile.Find("button.omni-media-tile__zoom-reset").GetAttribute("aria-label"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
