using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A <c>DoubleWidth</c> tile spans two columns only where its grid has two or more, which the stylesheet cannot
/// tell when the columns follow the grid's own width (<c>UniformSize</c> or <c>MinColumnWidth</c>): such a grid
/// has the interop script watch its columns while it holds a double tile. The tiles tell their grid through a
/// cascaded scope. A grid with neither option keeps the columns of the window and its CSS rule for the double
/// tile, and loads no script whatever it holds. The wiring is proved here; the script by
/// <c>tests/js/tile-grid.test.mjs</c>; the spans measured in a real browser (see the showcase).
/// </summary>
public sealed class TileGridDoubleWidthTests : LyraBunitContext
{
    private const string Function = TileGridScript.Function;

    [Fact]
    public void AUniformTileGridWithoutADoubleTile_LoadsNoScript()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.UniformSize, true)
            .AddChildContent<LyraNavTile>(tile => tile.Add(component => component.Href, "/a").Add(component => component.Title, "A"))
            .AddChildContent<LyraCard>(card => card.AddChildContent("b")));

        Assert.Empty(grid.FindAll(".lyra-tile--double"));
        Assert.Empty(JSInterop.Invocations);
    }

    [Theory]
    [InlineData("card")]
    [InlineData("selectable")]
    [InlineData("stat")]
    [InlineData("fact")]
    [InlineData("nav")]
    public void ADoubleTile_OfEachKind_HasAUniformGridWatchItsColumns(string kind)
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);

        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.UniformSize, true)
            .AddChildContent(DoubleTile(kind)));

        grid.WaitForCalls(module, 1);
        // No minimum of its own (the token applies), and the columns watched.
        Assert.Null(module.Invocations[Function][0].Arguments[1]);
        Assert.Equal(true, module.Invocations[Function][0].Arguments[2]);
        Assert.Single(grid.FindAll(".lyra-tile--double"));
        Assert.DoesNotContain("style=", grid.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("card")]
    [InlineData("selectable")]
    [InlineData("stat")]
    [InlineData("fact")]
    [InlineData("nav")]
    public void ADoubleTile_OfEachKind_HasAMinColumnWidthGridWatchItsColumns(string kind)
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);

        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.MinColumnWidth, "18rem")
            .AddChildContent(DoubleTile(kind)));

        var firstCall = grid.WaitForCalls(module, 1);
        Assert.Equal("18rem", firstCall[1]);
        Assert.Equal(true, firstCall[2]);
    }

    [Theory]
    [InlineData("card")]
    [InlineData("selectable")]
    [InlineData("stat")]
    [InlineData("fact")]
    [InlineData("nav")]
    public void ADoubleTile_OfEachKind_InADefaultGrid_LoadsNoScript_AndKeepsItsDoubleClass(string kind)
    {
        var grid = Render<LyraTileGrid>(parameters => parameters.AddChildContent(DoubleTile(kind)));

        Assert.Single(grid.FindAll(".lyra-tile--double"));
        Assert.Equal("lyra-tile-grid lyra-tile-grid--columns-4 lyra-tile-grid--gap-md", grid.Find(".lyra-tile-grid").ClassName);
        // A stat tile and a fact tile load scripts of their own (tooltips); the grid script is the one in question.
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Arguments.Contains(LyraModules.Interop));
    }

    [Fact]
    public void ADoubleTile_InAUniformGrid_ImportsTheGridScript_ThePositiveControlOfTheTestAbove()
    {
        Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.UniformSize, true)
            .AddChildContent(DoubleTile("stat")));

        Assert.Contains(JSInterop.Invocations, call => call.Arguments.Contains(LyraModules.Interop));
    }

    [Fact]
    public void ADoubleTile_InADefaultGridOfNaturalHeights_LoadsNoScript()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.EqualHeights, false)
            .AddChildContent(NavTile(doubleWidth: true)));

        Assert.Single(grid.FindAll(".lyra-tile--double"));
        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void ADoubleTileAndAMinColumnWidth_ReachTheScriptTogether_InOneCall()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);

        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.MinColumnWidth, "14rem")
            .AddChildContent<LyraNavTile>(tile => tile.Add(component => component.Href, "/a").Add(component => component.Title, "A").Add(component => component.DoubleWidth, true)));

        var firstCall = grid.WaitForCalls(module, 1);
        Assert.Equal("14rem", firstCall[1]);
        Assert.Equal(true, firstCall[2]);
    }

    [Fact]
    public void AMinColumnWidthGridWithoutADoubleTile_WritesItsMinimum_AndWatchesNothing()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);

        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.MinColumnWidth, "14rem")
            .AddChildContent(NavTile(doubleWidth: false)));

        var firstCall = grid.WaitForCalls(module, 1);
        Assert.Equal("14rem", firstCall[1]);
        Assert.Equal(false, firstCall[2]);
    }

    [Fact]
    public void AUniformGrid_WatchesItsColumnsOnlyWhileADoubleTileIsInIt()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.UniformSize, true)
            .AddChildContent(NavTile(doubleWidth: false)));
        Assert.Empty(JSInterop.Invocations);

        // A tile that turns double: the grid watches.
        grid.Render(parameters => parameters.AddChildContent(NavTile(doubleWidth: true)));
        var firstCall = grid.WaitForCalls(module, 1);
        Assert.Equal(true, firstCall[2]);

        // The same tiles again change nothing for the script.
        grid.Render(parameters => parameters.AddChildContent(NavTile(doubleWidth: true)));
        Assert.Single(module.Invocations[Function]);

        // The last double tile leaves (turns single): the grid stops the watch, once.
        grid.Render(parameters => parameters.AddChildContent(NavTile(doubleWidth: false)));
        var secondCall = grid.WaitForCalls(module, 2);
        Assert.Equal(false, secondCall[2]);
        grid.Render(parameters => parameters.AddChildContent(NavTile(doubleWidth: false)));
        Assert.Equal(2, module.Invocations[Function].Count);

        // A double tile that is removed from the grid stops the watch too.
        grid.Render(parameters => parameters.AddChildContent(NavTile(doubleWidth: true)));
        grid.WaitForCalls(module, 3);
        grid.Render(parameters => parameters.AddChildContent(string.Empty));
        var fourthCall = grid.WaitForCalls(module, 4);
        Assert.Equal(false, fourthCall[2]);
    }

    [Fact]
    public void ATwoDoubleTileGrid_StopsWatchingOnlyWhenTheLastOneLeaves()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.UniformSize, true)
            .AddChildContent(NavTile(doubleWidth: true, count: 2)));
        grid.WaitForCalls(module, 1);

        grid.Render(parameters => parameters.AddChildContent(NavTile(doubleWidth: true, count: 1)));
        Assert.Single(module.Invocations[Function]);

        grid.Render(parameters => parameters.AddChildContent(NavTile(doubleWidth: true, count: 0)));
        var secondCall = grid.WaitForCalls(module, 2);
        Assert.Equal(false, secondCall[2]);
    }

    [Fact]
    public void AGridThatTurnsUniform_WhileHoldingADoubleTile_StartsWatching_AndStopsWhenItTurnsBack()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        var grid = Render<LyraTileGrid>(parameters => parameters.AddChildContent(NavTile(doubleWidth: true)));
        Assert.Empty(JSInterop.Invocations);

        grid.Render(parameters => parameters.Add(component => component.UniformSize, true));
        var firstCall = grid.WaitForCalls(module, 1);
        Assert.Equal(true, firstCall[2]);

        grid.Render(parameters => parameters.Add(component => component.UniformSize, false));
        var secondCall = grid.WaitForCalls(module, 2);
        Assert.Null(secondCall[1]);
        Assert.Equal(false, secondCall[2]);
    }

    [Fact]
    public async Task ATileThatTurnsDoubleAlone_InAComponentOfItsOwn_AsksTheUniformGridToDrawAgain()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.UniformSize, true)
            .AddChildContent<ToggledNavTile>());
        Assert.Empty(JSInterop.Invocations);
        var toggled = grid.FindComponent<ToggledNavTile>().Instance;

        // Only the wrapper redraws: the grid is not re-rendered by anyone, the tile tells it.
        await grid.InvokeAsync(() => toggled.Set(true));
        var firstCall = grid.WaitForCalls(module, 1);
        Assert.Equal(true, firstCall[2]);

        await grid.InvokeAsync(() => toggled.Set(false));
        var secondCall = grid.WaitForCalls(module, 2);
        Assert.Equal(false, secondCall[2]);
    }

    [Fact]
    public async Task ATileThatTurnsDoubleAlone_InADefaultGrid_LoadsNoScript()
    {
        var grid = Render<LyraTileGrid>(parameters => parameters.AddChildContent<ToggledNavTile>());
        var toggled = grid.FindComponent<ToggledNavTile>().Instance;

        await grid.InvokeAsync(() => toggled.Set(true));
        await grid.InvokeAsync(() => toggled.Set(false));
        await grid.InvokeAsync(() => toggled.Set(true));

        // The default grid has nothing to do with a double tile (its stylesheet rule spans it): no script.
        Assert.Empty(JSInterop.Invocations);
        Assert.Single(grid.FindAll(".lyra-tile--double"));
    }

    [Fact]
    public async Task AUniformGridDisposed_ThenItsDoubleTiles_AskNothingMoreOfTheScript()
    {
        var runtime = new ManualJSRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var grid = Render<LyraTileGrid>(parameters => parameters
            .Add(component => component.UniformSize, true)
            .AddChildContent(NavTile(doubleWidth: true)));
        grid.WaitForAssertion(() => Assert.Equal([Function], runtime.Module.Calls));

        await grid.Instance.DisposeAsync();
        var calls = runtime.Module.Calls.Count;
        grid.Render(parameters => parameters.AddChildContent(string.Empty));

        // The release itself stopped the watch (one call); the tile leaving afterwards adds none.
        Assert.Equal(calls, runtime.Module.Calls.Count);
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public async Task AGridDisposedBeforeItWasInitialized_ReleasesNothing()
    {
        // The renderer disposes a component whose first parameters failed before OnInitialized created the scope.
        var grid = new LyraTileGrid();

        var release = grid.DisposeAsync();

        Assert.True(release.IsCompletedSuccessfully);
        await release;
    }

    [Fact]
    public void ADoubleTileOutsideAnyGrid_IsHarmless_AndLoadsNoScript()
    {
        var tile = this.RenderDoubleNavTile();

        Assert.Contains("lyra-tile--double", tile.Find(".lyra-nav-tile").ClassList);
        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void ACardGroupInColumns_WithADoubleCard_StaysAsItWas_AndLoadsNoScript()
    {
        var group = RenderGroup(columns: 3, doubleWidth: true);

        var element = group.Find(".lyra-selectable-card-group");
        Assert.Contains("lyra-tile-grid", element.ClassList);
        Assert.Contains("lyra-tile-grid--columns-3", element.ClassList);
        Assert.DoesNotContain("lyra-tile-grid--uniform", element.ClassName, StringComparison.Ordinal);
        Assert.Contains("lyra-tile--double", group.Find(".lyra-selectable-card").ClassList);
        Assert.Empty(JSInterop.Invocations);
    }

    private readonly string? _bound = null;

    private IRenderedComponent<LyraSelectableCardGroup<string, string?>> RenderGroup(int? columns, bool doubleWidth) =>
        Render<LyraSelectableCardGroup<string, string?>>(parameters => parameters
            .Add(component => component.Columns, columns)
            .Add(component => component.Value, "a")
            .Add(component => component.ValueExpression, () => _bound)
            .AddChildContent<LyraSelectableCard>(card => card
                .Add(component => component.Title, "A")
                .Add(component => component.Choice, "a")
                .Add(component => component.DoubleWidth, doubleWidth)));

    // One tile of each kind, all DoubleWidth, as the direct child of a tile grid.
    private static RenderFragment DoubleTile(string kind) => builder =>
    {
        switch (kind)
        {
            case "card":
                builder.OpenComponent<LyraCard>(0);
                builder.AddComponentParameter(1, nameof(LyraCard.DoubleWidth), true);
                builder.AddComponentParameter(2, nameof(LyraCard.ChildContent), (RenderFragment)(content => content.AddContent(0, "x")));
                break;
            case "selectable":
                builder.OpenComponent<LyraSelectableCard>(0);
                builder.AddComponentParameter(1, nameof(LyraSelectableCard.DoubleWidth), true);
                builder.AddComponentParameter(2, nameof(LyraSelectableCard.Title), "Linux");
                break;
            case "stat":
                builder.OpenComponent<LyraStatTile>(0);
                builder.AddComponentParameter(1, nameof(LyraStatTile.DoubleWidth), true);
                builder.AddComponentParameter(2, nameof(LyraStatTile.Title), "Jetons");
                break;
            case "fact":
                builder.OpenComponent<LyraFactTile>(0);
                builder.AddComponentParameter(1, nameof(LyraFactTile.DoubleWidth), true);
                builder.AddComponentParameter(2, nameof(LyraFactTile.Title), "Source");
                break;
            default:
                builder.OpenComponent<LyraNavTile>(0);
                builder.AddComponentParameter(1, nameof(LyraNavTile.DoubleWidth), true);
                builder.AddComponentParameter(2, nameof(LyraNavTile.Href), "/a");
                builder.AddComponentParameter(3, nameof(LyraNavTile.Title), "A");
                break;
        }

        builder.CloseComponent();
    };

    private static RenderFragment NavTile(bool doubleWidth, int count = 1) => builder =>
    {
        for (var index = 0; index < count; index++)
        {
            builder.OpenComponent<LyraNavTile>(0);
            builder.SetKey(index);
            builder.AddComponentParameter(1, nameof(LyraNavTile.DoubleWidth), doubleWidth);
            builder.AddComponentParameter(2, nameof(LyraNavTile.Href), "/a");
            builder.AddComponentParameter(3, nameof(LyraNavTile.Title), "A");
            builder.CloseComponent();
        }
    };

    /// <summary>A component of its own that holds one nav tile and redraws without its parent grid.</summary>
    private sealed class ToggledNavTile : ComponentBase
    {
        private bool _double;

        internal void Set(bool value)
        {
            _double = value;
            StateHasChanged();
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<LyraNavTile>(0);
            builder.AddComponentParameter(1, nameof(LyraNavTile.DoubleWidth), _double);
            builder.AddComponentParameter(2, nameof(LyraNavTile.Href), "/a");
            builder.AddComponentParameter(3, nameof(LyraNavTile.Title), "A");
            builder.CloseComponent();
        }
    }
}
