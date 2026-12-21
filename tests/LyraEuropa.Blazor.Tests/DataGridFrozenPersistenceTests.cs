using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

using Row = LyraEuropa.Blazor.Tests.OrderRow;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The frozen columns the reader chose, kept with the grid's state (docs/data-components.md): the detachment
/// of the frozen columns (version 4 of the state) and several adjacent columns frozen through the column
/// chooser, both back after a reload, and both undone by the layout reset.
/// </summary>
public sealed class DataGridFrozenPersistenceTests : LyraBunitContext
{
    private const string Toggle = ".lyra-data-grid__frozen-toggle";

    private static readonly IReadOnlyList<Row> Rows = [new("a", 1, "Lyon"), new("b", 2, "Gand")];

    private static readonly RenderFragment Columns = DataGridTestSetup.NameFrozenOrderColumns;

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid() =>
        Render<LyraDataGrid<Row>>(parameters => parameters
            .Add(component => component.Items, Rows)
            .Add(component => component.KeyOf, row => row.Name)
            .Add(component => component.StateKey, "orders")
            .Add(component => component.AllowColumnFreeze, true)
            .Add(component => component.Columns, Columns));

    private static Task ScrollAsync(IRenderedComponent<LyraDataGrid<Row>> grid, bool scrolled) =>
        grid.InvokeAsync(() => grid.Instance.OnHorizontalScrollChangedAsync(scrolled));

    private static bool Detached(IRenderedComponent<LyraDataGrid<Row>> grid) =>
        grid.Find(".lyra-data-grid").ClassList.Contains("lyra-data-grid--frozen-detached");

    private static JsonValueKind SavedDetachment(GridPreferenceHarness preferences) =>
        preferences.Saved("orders")!.Value.TryGetProperty("frozenDetached", out var detached) ? detached.ValueKind : JsonValueKind.Undefined;

    [Fact]
    public async Task TheDetachment_IsSaved_AndComesBackAfterAReload_WithTheControlShownAtTheStart()
    {
        var preferences = new GridPreferenceHarness(Services);
        var grid = RenderGrid();
        await ScrollAsync(grid, true);

        grid.Find(Toggle).Click();

        Assert.Equal(JsonValueKind.True, SavedDetachment(preferences));

        // The next visit: a new grid, at the start of the table, reads the saved state.
        var reloaded = RenderGrid();

        Assert.True(Detached(reloaded));
        var toggle = reloaded.Find(Toggle);
        Assert.False(toggle.HasAttribute("hidden"));
        Assert.Equal("true", toggle.GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task FreezingThemAgain_IsSaved_SoTheNextVisitStartsFrozen()
    {
        var preferences = new GridPreferenceHarness(Services);
        var grid = RenderGrid();
        await ScrollAsync(grid, true);
        grid.Find(Toggle).Click();

        grid.Find(Toggle).Click();

        Assert.False(Detached(grid));
        Assert.Equal(JsonValueKind.Null, SavedDetachment(preferences));
        var reloaded = RenderGrid();
        Assert.False(Detached(reloaded));
        Assert.True(reloaded.Find(Toggle).HasAttribute("hidden"));
    }

    [Fact]
    public void AStateOfVersion3_KeepsTheColumnsFrozen()
    {
        var preferences = new GridPreferenceHarness(Services);
        preferences.Seed("orders", """{"version":3,"columnFrozen":{"City":true}}""");

        var grid = RenderGrid();

        Assert.False(Detached(grid));
        Assert.Equal(["Name", "City"], DataGridTestSetup.FrozenHeaderKeys(grid));
    }

    [Fact]
    public async Task TheLayoutReset_FreezesTheColumnsAgain_AndSavesIt()
    {
        var preferences = new GridPreferenceHarness(Services);
        preferences.Seed("orders", """{"version":4,"frozenDetached":true}""");
        var grid = RenderGrid();
        Assert.True(Detached(grid));

        await grid.InvokeAsync(grid.Instance.ResetLayoutAsync);

        Assert.False(Detached(grid));
        Assert.True(grid.Find(Toggle).HasAttribute("hidden"));
        Assert.Equal(JsonValueKind.Null, SavedDetachment(preferences));
    }

    [Fact]
    public void ADetachmentSaved_WithNoColumnLeftFrozen_DetachesNothing()
    {
        var preferences = new GridPreferenceHarness(Services);
        preferences.Seed("orders", """{"version":4,"columnFrozen":{"Name":false},"frozenDetached":true}""");

        var grid = RenderGrid();

        Assert.Empty(DataGridTestSetup.FrozenHeaderKeys(grid));
        Assert.Empty(grid.FindAll(Toggle));
        Assert.False(Detached(grid));
    }

    [Fact]
    public async Task APressWithNoColumnLeftFrozen_DetachesNothing_AndSavesNothing()
    {
        var preferences = new GridPreferenceHarness(Services);
        preferences.Seed("orders", """{"version":4,"columnFrozen":{"Name":false}}""");
        var grid = RenderGrid();
        await ScrollAsync(grid, true);

        // A press that would still be on its way when the last frozen column was released.
        await grid.InvokeAsync(grid.Instance.FrozenState.ToggleFrozenDetachedAsync);

        Assert.False(Detached(grid));
        Assert.Equal(JsonValueKind.Undefined, SavedDetachment(preferences));
    }

    [Fact]
    public void TwoAdjacentColumnsFrozenByTheReader_AreSaved_AndBothComeBackFrozenAfterAReload()
    {
        var preferences = new GridPreferenceHarness(Services);
        var grid = RenderGrid();
        grid.Find(".lyra-data-grid__chooser-toggle").Click();

        grid.Find(".lyra-data-grid__chooser-freeze[data-lyra-col='City']").Click();

        var frozen = preferences.Saved("orders")!.Value.GetProperty("columnFrozen");
        Assert.True(frozen.GetProperty("City").GetBoolean());
        var reloaded = RenderGrid();
        Assert.Equal(["Name", "City"], DataGridTestSetup.FrozenHeaderKeys(reloaded));
        Assert.Equal(["Name", "City", "Amount"], DataGridTestSetup.HeaderKeys(reloaded));
        Assert.Equal(2, reloaded.FindAll("tbody td[data-lyra-col='City'].lyra-data-grid__column--frozen").Count);
    }
}
