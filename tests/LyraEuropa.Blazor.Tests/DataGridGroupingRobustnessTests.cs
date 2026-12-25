using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Grouping never throws: a group whose column is gone can be removed, and values that have no order of
/// their own, or are of several types, are grouped by their texts.
/// </summary>
public sealed class DataGridGroupingRobustnessTests : LyraBunitContext
{
    private sealed record Row(string Name, object? Value);

    // A business object with a text and no order.
    private sealed class Owner(string name)
    {
        public override string ToString() => name;
    }

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid(
        IReadOnlyList<Row> rows,
        string[] groups,
        Action<ComponentParameterCollectionBuilder<LyraDataGrid<Row>>>? more = null)
    {
        RenderFragment columns = builder =>
        {
            DataGridTestSetup.PropertyColumn<Row>(builder, 0, nameof(Row.Name), "Nom");
            DataGridTestSetup.ValueColumn<Row>(builder, 3, "Value", row => row.Value, (nameof(LyraDataGridColumn<Row>.Title), "Valeur"));
        };

        return this.RenderDataGrid(rows, columns, parameters =>
        {
            parameters.Add(grid => grid.AllowGrouping, true)
                .Add(grid => grid.ShowGroupPanel, true)
                .Add(grid => grid.Groups, [.. groups.Select(key => new LyraDataGridGroup(key))]);
            more?.Invoke(parameters);
        });
    }

    private static IReadOnlyList<string> Headers(IRenderedComponent<LyraDataGrid<Row>> grid) =>
        [.. grid.FindAll("tbody tr.lyra-data-grid__group").Select(row => row.TextContent.Trim())];

    [Fact]
    public void GroupNamingNoColumn_IsRemovedByItsChip_AndReported()
    {
        IReadOnlyList<LyraDataGridGroup>? reported = null;
        var grid = RenderGrid(
            [new("first", "a")],
            ["gone", "Value"],
            parameters => parameters.Add(component => component.GroupsChanged, groups => reported = groups));
        Assert.Equal(2, grid.FindAll(".lyra-data-grid__group-chip").Count);

        grid.FindAll(".lyra-data-grid__group-remove")[0].Click();

        Assert.Equal([new LyraDataGridGroup("Value")], reported);
        Assert.Single(grid.FindAll(".lyra-data-grid__group-chip"));
        Assert.Equal(["Valeur : a (1)"], Headers(grid));
    }

    // A state written on another device removes a group while the host is still being told: the grid has not drawn yet,
    // and the chip of that group is still under the reader's pointer.
    [Fact]
    public async Task AChipPressedBeforeTheGridDrewAStateFromElsewhere_NeitherAddsItsGroupBack_NorReportsTwice()
    {
        var token = Xunit.TestContext.Current.CancellationToken;
        var preferences = new GridPreferenceHarness(Services, withStore: true);
        var reported = new List<IReadOnlyList<LyraDataGridGroup>>();
        var told = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var host = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var grid = RenderGrid(
            [new("first", "a")],
            ["Value"],
            parameters => parameters
                .Add(component => component.StateKey, "orders")
                .Add(component => component.GroupsChanged, groups =>
                {
                    reported.Add(groups);
                    told.TrySetResult();
                    return host.Task;
                }));
        Assert.Equal(["Valeur : a (1)"], Headers(grid));

        preferences.Store!.Put("omni.grid.orders", """{"version":2,"groups":[]}""", DateTimeOffset.UtcNow.AddMinutes(1));
        await preferences.Preferences!.SyncAsync(token);
        await told.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
        var press = grid.Find(".lyra-data-grid__group-remove").ClickAsync(new());
        host.SetResult();
        await press;
        await grid.InvokeAsync(() => grid.Instance.Persistence.WhenAppliedAsync());

        Assert.Empty(Assert.Single(reported));
        Assert.Empty(grid.FindAll(".lyra-data-grid__group-chip"));
        Assert.Empty(Headers(grid));
    }

    [Fact]
    public void Ungrouping_RemovesTheGroupOfItsChip_AndKeepsTheOthers()
    {
        var grid = RenderGrid([new("first", "a")], ["Value", "Name"]);

        grid.FindAll(".lyra-data-grid__group-remove")[0].Click();

        Assert.Equal(["Nom : first (1)"], Headers(grid));
    }

    [Fact]
    public void HeaderToggle_OfAGroupedColumn_UngroupsIt_AndKeepsTheOthers()
    {
        var grid = RenderGrid([new("first", "a")], ["Value", "Name"]);
        const string toggle = "thead th[data-lyra-col='Value'] .lyra-data-grid__group-toggle";
        Assert.Equal("true", grid.Find(toggle).GetAttribute("aria-pressed"));

        grid.Find(toggle).Click();

        Assert.Equal(["Nom : first (1)"], Headers(grid));
        Assert.Equal("false", grid.Find(toggle).GetAttribute("aria-pressed"));
    }

    [Fact]
    public void ValuesWithNoOrder_AreGroupedByTheirTexts()
    {
        var grid = RenderGrid([new("first", new Owner("Zoe")), new("second", new Owner("Ada")), new("third", new Owner("Zoe"))], ["Value"]);

        Assert.Equal(["Valeur : Ada (1)", "Valeur : Zoe (2)"], Headers(grid));
    }

    [Fact]
    public void ValuesOfSeveralTypes_KeepEachGroupInOnePiece()
    {
        // Compared as numbers between themselves and as texts against "5", 9 < 10 < "5" < 9 has no order.
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            var grid = RenderGrid(
                [new("a", 10), new("b", "5"), new("c", 9), new("d", 10), new("e", "x"), new("f", 9), new("g", "5"), new("h", null)],
                ["Value"]);

            Assert.Equal(["Valeur :  (1)", "Valeur : 10 (2)", "Valeur : 5 (2)", "Valeur : 9 (2)", "Valeur : x (1)"], Headers(grid));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void ComparableContainersOfObjectsWithNoOrder_GroupSortAndAggregate()
    {
        // A tuple is IComparable and throws as soon as it has to compare what it holds.
        object first = Tuple.Create(new Owner("Ada"));
        object second = Tuple.Create(new Owner("Zoe"));
        RenderFragment columns = builder => DataGridTestSetup.ValueColumn<Row>(
            builder,
            0,
            "Value",
            row => row.Value,
            (nameof(LyraDataGridColumn<Row>.Title), "Valeur"),
            (nameof(LyraDataGridColumn<Row>.Aggregate), LyraDataGridAggregate.Max));

        var grid = this.RenderDataGrid<Row>([new("first", second), new("second", first)], columns, parameters => parameters
            .Add(component => component.AllowGrouping, true)
            .Add(component => component.Groups, [new LyraDataGridGroup("Value")]));
        Assert.Equal(["Valeur : (Ada) (1)", "Valeur : (Zoe) (1)"], Headers(grid));
        Assert.Equal("(Zoe)", grid.Find("tfoot td").TextContent.Trim());

        grid.Render(parameters => parameters.Add(component => component.Groups, Array.Empty<LyraDataGridGroup>()));
        grid.Find("thead .lyra-data-grid__sort").Click();

        Assert.Equal(["(Ada)", "(Zoe)"], grid.FindAll("tbody td").Select(cell => cell.TextContent.Trim()));
    }
}
