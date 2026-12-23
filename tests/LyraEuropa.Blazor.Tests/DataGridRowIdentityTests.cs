using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The element of a row and the components of its cells belong to the item <see cref="LyraDataGrid{TItem}.KeyOf"/> names:
/// they follow it when rows come in, go or change order, and leave with it.
/// </summary>
public sealed class DataGridRowIdentityTests : LyraBunitContext
{
    public sealed record Row(int Id, string Name);

    /// <summary>A control of a cell with a state of its own: the row it was first drawn for.</summary>
    public sealed class Cell : ComponentBase
    {
        [Parameter]
        public Row Row { get; set; } = default!;

        [Parameter]
        public string Place { get; set; } = "cell";

        public Row? Drawn { get; private set; }

        protected override void OnInitialized() => Drawn = Row;

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, Row.Name);
    }

    private static readonly Row[] Before = [new(1, "alpha"), new(2, "beta"), new(3, "gamma")];

    private static RenderFragment Draw(Row row, string place) => builder =>
    {
        builder.OpenComponent<Cell>(0);
        builder.AddComponentParameter(1, nameof(Cell.Row), row);
        builder.AddComponentParameter(2, nameof(Cell.Place), place);
        builder.CloseComponent();
    };

    private static RenderFragment Columns => builder =>
    {
        builder.OpenComponent<LyraDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, nameof(LyraDataGridColumn<Row>.Key), "Name");
        builder.AddComponentParameter(2, nameof(LyraDataGridColumn<Row>.Value), (Func<Row, object?>)(row => row.Name));
        builder.AddComponentParameter(3, nameof(LyraDataGridColumn<Row>.Template), (RenderFragment<Row>)(row => Draw(row, "cell")));
        builder.CloseComponent();
    };

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid(Func<Row, object>? keyOf, Action<ComponentParameterCollectionBuilder<LyraDataGrid<Row>>>? more = null) =>
        Render<LyraDataGrid<Row>>(parameters =>
        {
            parameters.Add(component => component.Items, Before).Add(component => component.Columns, Columns);
            if (keyOf is not null)
            {
                parameters.Add(component => component.KeyOf, keyOf);
            }

            more?.Invoke(parameters);
        });

    private static Cell[] Cells(IRenderedComponent<LyraDataGrid<Row>> grid, string place = "cell") =>
        [.. grid.FindComponents<Cell>().Select(cell => cell.Instance).Where(cell => cell.Place == place)];

    [Theory]
    [InlineData(LyraDataGridScrollMode.Paged)]
    [InlineData(LyraDataGridScrollMode.Virtual)]
    public void ARow_KeepsItsCells_WhenOthersComeInOrGo(LyraDataGridScrollMode mode)
    {
        var grid = RenderGrid(row => row.Id, parameters => parameters.Add(component => component.ScrollMode, mode));
        grid.WaitForAssertion(() => Assert.Equal(3, Cells(grid).Length));
        var held = Cells(grid).ToDictionary(cell => cell.Row.Id);

        // Another instance of 2, as a reload gives it; 3 is gone; 4 and 5 are new, one on each side; the order changed.
        grid.Render(parameters => parameters.Add(component => component.Items, [new(4, "delta"), new(2, "beta 2"), new(1, "alpha"), new(5, "epsilon")]));

        grid.WaitForAssertion(() => Assert.Equal(["delta", "beta 2", "alpha", "epsilon"], Cells(grid).OrderBy(cell => Array.IndexOf([4, 2, 1, 5], cell.Row.Id)).Select(cell => cell.Row.Name)));
        var cells = Cells(grid);
        Assert.All(cells, cell => Assert.Equal(cell.Row.Id, cell.Drawn!.Id));
        Assert.Same(held[1], cells.Single(cell => cell.Row.Id == 1));
        Assert.Same(held[2], cells.Single(cell => cell.Row.Id == 2));
        Assert.DoesNotContain(held[3], cells);
    }

    [Fact]
    public void ADetailRow_FollowsItsRow()
    {
        var grid = RenderGrid(row => row.Id, parameters => parameters
            .Add(component => component.DetailTemplate, row => Draw(row, "detail"))
            .Add(component => component.ExpandedKeys, [2, 3]));
        var held = Cells(grid, "detail").ToDictionary(cell => cell.Row.Id);

        grid.Render(parameters => parameters.Add(component => component.Items, [new(4, "delta"), new(3, "gamma"), new(1, "alpha"), new(2, "beta")]).Add(component => component.ExpandedKeys, [2, 3, 4]));

        var details = Cells(grid, "detail").ToDictionary(cell => cell.Row.Id);
        Assert.Equal([2, 3, 4], details.Keys.Order());
        Assert.Same(held[2], details[2]);
        Assert.Same(held[3], details[3]);
    }

    // Blazor refuses two siblings of the same key: a host whose keys repeat, or are missing, keeps a grid that draws.
    [Fact]
    public void KeysThatRepeatOrAreMissing_StillDrawEveryRow()
    {
        var grid = RenderGrid(row => row.Id == 3 ? null! : "same");

        grid.Render(parameters => parameters.Add(component => component.Items, [new(5, "epsilon"), new(3, "gamma"), new(2, "beta"), new(1, "alpha")]));

        Assert.Equal(["epsilon", "gamma", "beta", "alpha"], grid.FindAll("tbody tr").Select(row => row.TextContent.Trim()));
    }

    // Nothing tells the rows of such a grid apart: a reload that hands new instances would otherwise draw them all again,
    // and take the focus away from the reader each time.
    [Fact]
    public void WithoutKeyOf_TheRowsKeepTheirPlace()
    {
        var grid = RenderGrid(null);
        var held = Cells(grid);

        grid.Render(parameters => parameters.Add(component => component.Items, [new(1, "alpha 2"), new(2, "beta 2"), new(3, "gamma 2")]));

        Assert.Equal(held, Cells(grid));
    }
}
