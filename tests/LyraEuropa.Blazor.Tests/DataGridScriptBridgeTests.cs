using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What the grid asks of its script beyond the first render: the wheel scope and the fill mode followed
/// as they change and undone at disposal, the filter popovers closed after a pick, and a virtual grid
/// released on a lost circuit.
/// </summary>
public sealed class DataGridScriptBridgeTests : LyraBunitContext
{
    private sealed record Row(int Id, string City);

    private static readonly Row[] Rows = [new(1, "Namur"), new(2, "Liège")];

    private static RenderFragment Columns(bool comboFilter = false) => builder =>
    {
        builder.OpenComponent<LyraDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, nameof(LyraDataGridColumn<Row>.Property), nameof(Row.City));
        builder.AddComponentParameter(2, nameof(LyraDataGridColumn<Row>.Title), "Ville");
        if (comboFilter)
        {
            builder.AddComponentParameter(3, nameof(LyraDataGridColumn<Row>.Filterable), true);
            builder.AddComponentParameter(4, nameof(LyraDataGridColumn<Row>.FilterType), LyraDataGridColumnFilterType.Combo);
        }

        builder.CloseComponent();
    };

    private static IReadOnlyList<string> Calls(BunitJSModuleInterop module) => [.. module.Invocations.Select(call => call.Identifier)];

    [Fact]
    public async Task WheelScope_IsAttachedPerSelector_DetachedWhenCleared_AndAtDisposal()
    {
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        var grid = this.RenderDataGrid(Rows, Columns(), parameters => parameters
            .Add(component => component.WheelScrollScope, " .page "));

        Assert.Equal(".page", Assert.Single(module.Invocations["attachWheelScope"]).Arguments[1]);
        grid.Render(parameters => parameters.Add(component => component.WheelScrollScope, ".page"));
        Assert.Single(module.Invocations["attachWheelScope"]);

        grid.Render(parameters => parameters.Add(component => component.WheelScrollScope, "  "));
        Assert.Single(module.Invocations["detachWheelScope"]);

        grid.Render(parameters => parameters.Add(component => component.WheelScrollScope, ".autre"));
        await grid.Instance.DisposeAsync();
        Assert.Equal(2, module.Invocations["detachWheelScope"].Count);
    }

    [Fact]
    public async Task FillMode_IsAttached_HandedBack_AndUndoneAtDisposal()
    {
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        var grid = this.RenderDataGrid(Rows, Columns(), parameters => parameters
            .Add(component => component.FillAvailableHeight, true));
        Assert.Single(module.Invocations["attachFill"]);

        grid.Render(parameters => parameters.Add(component => component.FillAvailableHeight, false));
        Assert.Single(module.Invocations["detachFill"]);

        grid.Render(parameters => parameters.Add(component => component.FillAvailableHeight, true));
        await grid.Instance.DisposeAsync();
        Assert.Equal(2, module.Invocations["detachFill"].Count);
        Assert.Equal("uninstallPackageTooltips", Calls(module)[^1]);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void PickInAFilterPopover_ClosesThePopovers_OnlyWhenAsked(bool hide, int closes)
    {
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        var grid = this.RenderDataGrid(Rows, Columns(comboFilter: true), parameters => parameters
            .Add(component => component.FilterPlacement, LyraDataGridFilterPlacement.HeaderMenu)
            .Add(component => component.HideFilterMenuOnSelect, hide));
        Assert.Single(module.Invocations["attachFilterMenus"]);

        grid.Find(".lyra-combo__input").Focus();
        grid.Find(".lyra-combo__option").MouseDown();

        Assert.Equal(closes, module.Invocations["closeFilterMenus"].Count);
    }

    [Fact]
    public async Task VirtualGrid_DetachedOnALostCircuit_IsStillReleased()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["detach"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);
        var grid = this.RenderDataGrid(Rows, Columns(), parameters => parameters
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual));
        Assert.Contains("attach", runtime.Module.Calls);

        await grid.Instance.DisposeAsync();

        Assert.Contains("detach", runtime.Module.Calls);
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public async Task AGridWhoseContentFitScriptFailed_StillUndoesWhatWasAttached_AndReleasesTheModule()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["attachContentFit"] = new JSException("refus");
        Services.AddSingleton<IJSRuntime>(runtime);
        LyraDataGrid<Row>? grid = null;

        var failure = Assert.ThrowsAny<Exception>(() => Render<GridCapture>(parameters => parameters
            .Add(component => component.Captured, instance => grid = instance)));

        Assert.Contains("refus", failure.ToString(), StringComparison.Ordinal);
        Assert.NotNull(grid);
        await grid.DisposeAsync();

        // Only what was attached is undone: the content fit never was.
        Assert.Contains("uninstallPackageTooltips", runtime.Module.Calls);
        Assert.DoesNotContain("detachContentFit", runtime.Module.Calls);
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    private sealed class GridCapture : ComponentBase
    {
        [Parameter] public Action<LyraDataGrid<Row>>? Captured { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<LyraDataGrid<Row>>(0);
            builder.AddComponentParameter(1, nameof(LyraDataGrid<Row>.Items), Rows);
            builder.AddComponentParameter(2, nameof(LyraDataGrid<Row>.Columns), Columns());
            builder.AddComponentReferenceCapture(3, component => Captured?.Invoke((LyraDataGrid<Row>)component));
            builder.CloseComponent();
        }
    }
}
