using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A column without a width sizes itself to its content, unless it asks for <c>Truncate</c>. The
/// measuring runs in lyra-grid.js and is proven in a browser (eng/Test-ShowcaseGridAutoFitProbe.mjs);
/// these tests pin what .NET hands the script: which columns the markup marks as content-sized, which
/// as truncated or sized, that the script is asked once and detached at disposal.
/// </summary>
public sealed class DataGridContentFitTests : LyraBunitContext
{
    public sealed record Row(int Id, string Name, string Description);

    private static readonly Row[] Rows = [new(1, "@example-org/web-analytics", "Long description")];

    [Fact]
    public void Truncate_IsOffByDefault()
    {
        var grid = RenderGrid(width: null, truncate: false);

        Assert.False(grid.FindComponent<LyraDataGridColumn<Row>>().Instance.Truncate);
    }

    [Fact]
    public void AColumnWithNeitherAWidthNorTruncate_IsMarkedForNeitherAttribute()
    {
        var grid = RenderGrid(width: null, truncate: false);

        var col = grid.Find("col[data-lyra-col='name']");
        // The script reads exactly these two attributes: both absent means the column sizes to its content.
        Assert.False(col.HasAttribute("data-lyra-width"));
        Assert.False(col.HasAttribute("data-lyra-truncate"));
    }

    [Fact]
    public void ADeclaredWidth_IsInTheMarkup_AndLeavesTheColumnOutOfTheContentFit()
    {
        var grid = RenderGrid(width: "10rem", truncate: false);

        var col = grid.Find("col[data-lyra-col='name']");
        Assert.Equal("10rem", col.GetAttribute("data-lyra-width"));
        Assert.False(col.HasAttribute("data-lyra-truncate"));
    }

    [Fact]
    public void ATruncateColumn_IsMarkedSo_WhateverItsWidth()
    {
        var grid = RenderGrid(width: null, truncate: true);

        Assert.Equal("true", grid.Find("col[data-lyra-col='name']").GetAttribute("data-lyra-truncate"));
        // The other column of the grid is not affected.
        Assert.False(grid.Find("col[data-lyra-col='description']").HasAttribute("data-lyra-truncate"));
    }

    [Fact]
    public void TruncateChangedAfterTheFirstRender_UpdatesTheMarkup()
    {
        var grid = RenderGrid(width: null, truncate: false);
        Assert.False(grid.Find("col[data-lyra-col='name']").HasAttribute("data-lyra-truncate"));

        grid.Render(parameters => parameters.Add(host => host.Truncate, true));

        Assert.Equal("true", grid.Find("col[data-lyra-col='name']").GetAttribute("data-lyra-truncate"));

        grid.Render(parameters => parameters.Add(host => host.Truncate, false));

        Assert.False(grid.Find("col[data-lyra-col='name']").HasAttribute("data-lyra-truncate"));
    }

    [Fact]
    public async Task AWidthChosenByTheReader_TakesTheColumnOutOfTheContentFit()
    {
        var grid = RenderGrid(width: null, truncate: false, allowResize: true);
        Assert.False(grid.Find("col[data-lyra-col='name']").HasAttribute("data-lyra-width"));

        await grid.InvokeAsync(() => grid.Instance.OnColumnResizedAsync("name", 120d));

        Assert.Equal("120px", grid.Find("col[data-lyra-col='name']").GetAttribute("data-lyra-width"));
    }

    [Fact]
    public async Task TheScript_IsAskedOnce_AndDetachedAtDisposal()
    {
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        var grid = RenderGrid(width: null, truncate: false);

        var attach = Assert.Single(module.Invocations["attachContentFit"]);
        Assert.NotNull(attach.Arguments[0]);

        // Later renders (a page, a sort, a filter) are followed by the script itself: no new call.
        grid.Render(parameters => parameters.Add(host => host.Truncate, true));
        grid.Render();
        Assert.Single(module.Invocations["attachContentFit"]);

        await grid.Instance.DisposeGridAsync();

        Assert.Single(module.Invocations["detachContentFit"]);
        Assert.Equal("uninstallPackageTooltips", module.Invocations.Select(call => call.Identifier).Last());
    }

    [Fact]
    public void AGridThatSizesNothing_StillAsksNoLayoutOfTheScript()
    {
        // The content fit is its own call: a plain grid is still not given a height or a column layout.
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;

        RenderGrid(width: null, truncate: false);

        Assert.Empty(module.Invocations["applyLayout"]);
    }

    private IRenderedComponent<Host> RenderGrid(string? width, bool truncate, bool allowResize = false)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<Host>(parameters => parameters
            .Add(host => host.Width, width)
            .Add(host => host.Truncate, truncate)
            .Add(host => host.AllowResize, allowResize));
    }

    public sealed class Host : ComponentBase
    {
        private LyraDataGrid<Row>? _grid;

        [Parameter] public string? Width { get; set; }
        [Parameter] public bool Truncate { get; set; }
        [Parameter] public bool AllowResize { get; set; }

        public Task OnColumnResizedAsync(string key, double width) => _grid!.OnColumnResizedAsync(key, width);

        public Task DisposeGridAsync() => _grid!.DisposeAsync().AsTask();

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            DataGridTestSetup.OpenGrid(builder, Rows, AllowResize);
            builder.AddComponentParameter(3, nameof(LyraDataGrid<Row>.Columns), (RenderFragment)(columns =>
            {
                DataGridTestSetup.PropertyColumn<Row>(columns, 0, nameof(Row.Name), "Nom", (nameof(LyraDataGridColumn<Row>.Key), "name"), (nameof(LyraDataGridColumn<Row>.Width), Width), (nameof(LyraDataGridColumn<Row>.Truncate), Truncate));
                DataGridTestSetup.PropertyColumn<Row>(columns, 10, nameof(Row.Description), "Description", (nameof(LyraDataGridColumn<Row>.Key), "description"));
            }));
            builder.AddComponentReferenceCapture(10, component => _grid = (LyraDataGrid<Row>)component);
            builder.CloseComponent();
        }
    }
}
