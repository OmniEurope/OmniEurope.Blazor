using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The interactive sizing gate and its explicit, logged failure fallback.</summary>
public sealed class DataGridSizingReadinessTests : LyraBunitContext
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ContentTable_WaitsForSizingOnlyInAnInteractiveRenderer(bool interactive)
    {
        SetRendererInfo(new RendererInfo(interactive ? "Server" : "Static", interactive));
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, [1, 2])
            .Add(component => component.ColumnSizing, LyraDataGridColumnSizing.Content));

        Assert.Equal("content", grid.Find("table").GetAttribute("data-lyra-sizing"));
        Assert.Equal(interactive, grid.Find("table").HasAttribute("data-lyra-sizing-pending"));
    }

    [Fact]
    public void SizingFailure_ShowsTheStaticTable_LogsTheError_AndDoesNotLoop()
    {
        var error = new JSException("sizing unavailable");
        var logger = new RecordingLogger<LyraDataGrid<int>>();
        Services.AddSingleton<ILogger<LyraDataGrid<int>>>(logger);
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        module.SetupVoid("attachContentFit", _ => true).SetException(error);

        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, [1, 2])
            .Add(component => component.ColumnSizing, LyraDataGridColumnSizing.Content));

        grid.WaitForAssertion(() => Assert.True(grid.Find("table").HasAttribute("data-lyra-sizing-failed")));
        Assert.False(grid.Find("table").HasAttribute("data-lyra-sizing"));
        Assert.False(grid.Find("table").HasAttribute("data-lyra-sizing-pending"));
        Assert.Equal(2, grid.FindAll("tbody tr[data-lyra-row-index]").Count);
        Assert.Same(error, Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Error).Exception);
        grid.Render();
        Assert.Single(module.Invocations["attachContentFit"]);
        Assert.Single(logger.Entries, entry => entry.Level == LogLevel.Error);
    }

    [Fact]
    public void DefaultSizing_StillSurfacesScriptErrors()
    {
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        module.SetupVoid("attachContentFit", _ => true).SetException(new JSException("script unavailable"));

        Assert.Throws<JSException>(() => Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, [1])));
    }

    [Fact]
    public void SizingFailure_WithoutALogger_StillShowsItsStaticTable()
    {
        Services.AddSingleton<ILogger<LyraDataGrid<int>>>(_ => null!);
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        module.SetupVoid("attachContentFit", _ => true).SetException(new JSException("sizing unavailable"));

        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, [1])
            .Add(component => component.ColumnSizing, LyraDataGridColumnSizing.Content));

        grid.WaitForAssertion(() => Assert.True(grid.Find("table").HasAttribute("data-lyra-sizing-failed")));
        Assert.Single(grid.FindAll("tbody tr[data-lyra-row-index]"));
    }

    [Fact]
    public void ContentSizing_StillSurfacesDisconnectedCircuits()
    {
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        module.SetupVoid("attachContentFit", _ => true).SetException(new JSDisconnectedException("circuit closed"));

        Assert.Throws<JSDisconnectedException>(() => Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, [1])
            .Add(component => component.ColumnSizing, LyraDataGridColumnSizing.Content)));
    }

    [Fact]
    public void ContentSizing_StillSurfacesErrorsAfterItsObserverAttached()
    {
        var module = JSInterop.SetupModule(LyraModules.Grid);
        module.Mode = JSRuntimeMode.Loose;
        module.SetupVoid("setContentTexts", _ => true).SetException(new JSException("texts unavailable"));

        Assert.Throws<JSException>(() => Render<DataGridColumnSizingTestHost>(parameters => parameters
            .Add(component => component.GridAttributes, new Dictionary<string, object>
            {
                ["ColumnSizing"] = LyraDataGridColumnSizing.Content
            })));
        Assert.Single(module.Invocations["attachContentFit"]);
    }
}
