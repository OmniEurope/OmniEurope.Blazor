using System.Collections;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The values a list filter offers are read from the rows once, not at each render of the grid, and read
/// again as soon as the rows, or what a column reads in them, may have changed.
/// </summary>
public sealed class DataGridFilterValuesCacheTests : LyraBunitContext
{
    private sealed class Row(string name, string city)
    {
        public string Name { get; } = name;

        public string City { get; set; } = city;
    }

    private static List<Row> Rows() => [new("a", "Lyon"), new("b", "Gand"), new("c", "Lyon")];

    private static void CityFilterColumns(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
    {
        DataGridTestSetup.PropertyColumn<Row>(builder, 0, nameof(Row.Name), "Nom");
        DataGridTestSetup.PropertyColumn<Row>(
            builder,
            3,
            nameof(Row.City),
            "Ville",
            (nameof(LyraDataGridColumn<Row>.FilterType), LyraDataGridColumnFilterType.Select));
    }

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid(IReadOnlyList<Row> rows, RenderFragment? columns = null) =>
        this.RenderDataGrid(rows, columns ?? CityFilterColumns, parameters => Filtering(parameters));

    // The filter row draws each list with the grid, which is where the values were read at every render.
    private static ComponentParameterCollectionBuilder<LyraDataGrid<Row>> Filtering(ComponentParameterCollectionBuilder<LyraDataGrid<Row>> parameters) =>
        parameters.Add(grid => grid.Filterable, true).Add(grid => grid.FilterPlacement, LyraDataGridFilterPlacement.Row);

    private static string[] Offered(IRenderedComponent<LyraDataGrid<Row>> grid) =>
        [.. grid.FindAll("select[id$='-filter-City'] option").Select(option => option.GetAttribute("value")!).Where(value => value.Length > 0)];

    // A render of the grid's own, as a row selection or an opened group asks for: no new parameters.
    private static Task RenderAgain(IRenderedComponent<LyraDataGrid<Row>> grid) => grid.InvokeAsync(grid.Instance.ExpandAllGroupsAsync);

    [Fact]
    public async Task RendersOfTheGrid_DoNotReadTheRowsForTheFilterValuesAgain()
    {
        var rows = new CountingList(Rows());
        var grid = RenderGrid(rows);
        Assert.Equal(["Gand", "Lyon"], Offered(grid));
        var renders = grid.RenderCount;
        var read = rows.Enumerations;

        await RenderAgain(grid);
        await RenderAgain(grid);

        Assert.Equal(renders + 2, grid.RenderCount);
        Assert.Equal(read, rows.Enumerations);
        Assert.Equal(["Gand", "Lyon"], Offered(grid));
    }

    [Fact]
    public void TypingInAnotherFilter_ReadsTheRowsForTheProjectionAlone()
    {
        var rows = new CountingList(Rows());
        var grid = RenderGrid(rows);
        var read = rows.Enumerations;

        grid.Find("input[id$='-filter-Name']").Input("a");

        Assert.Equal(read + 1, rows.Enumerations);
        Assert.Equal(["Gand", "Lyon"], Offered(grid));
    }

    [Fact]
    public void RenderOfTheHost_WithTheRowsChangedInPlace_OffersTheNewValues()
    {
        var rows = Rows();
        var grid = RenderGrid(rows);

        rows[0].City = "Bari";
        grid.Render(parameters => parameters.Add(component => component.Items, rows));

        Assert.Equal(["Bari", "Gand", "Lyon"], Offered(grid));
    }

    [Fact]
    public void NewList_OffersItsValues()
    {
        var grid = RenderGrid(Rows());

        grid.Render(parameters => parameters.Add(component => component.Items, [new Row("d", "Rome")]));

        Assert.Equal(["Rome"], Offered(grid));
    }

    [Fact]
    public async Task RowAddedToTheSameList_IsOfferedByTheNextRender()
    {
        var rows = Rows();
        var grid = RenderGrid(rows);

        rows.Add(new Row("d", "Rome"));
        await RenderAgain(grid);

        Assert.Equal(["Gand", "Lyon", "Rome"], Offered(grid));
    }

    [Fact]
    public async Task SavedRowEdit_IsOffered()
    {
        var rows = Rows();
        var grid = RenderGrid(rows);

        await grid.InvokeAsync(() => grid.Instance.EditRowAsync(rows[1]));
        rows[1].City = "Bruges";
        await grid.InvokeAsync(() => grid.Instance.UpdateRowAsync(rows[1]));

        Assert.Equal(["Bruges", "Lyon"], Offered(grid));
    }

    [Fact]
    public async Task CancelledRowEdit_IsOfferedAsTheHostRestoredIt()
    {
        var rows = Rows();
        var grid = this.RenderDataGrid(rows, CityFilterColumns, parameters => Filtering(parameters)
            .Add(component => component.OnRowEditCancel, row => row.City = "Gand"));

        await grid.InvokeAsync(() => grid.Instance.EditRowAsync(rows[1]));
        rows[1].City = "Bruges";
        await RenderAgain(grid);
        await grid.InvokeAsync(() => grid.Instance.CancelEditAsync(rows[1]));

        Assert.Equal(["Gand", "Lyon"], Offered(grid));
    }

    [Fact]
    public void ValueReadingAVariableOfTheHost_IsReadWithTheAccessorOfItsLastRender()
    {
        // The accessor captures the suffix, as a column declared in a loop captures its own: the render that
        // the new parameters bring draws the filter before the column has handed over its new accessor.
        var rows = Rows();
        RenderFragment Columns(string suffix) => builder => DataGridTestSetup.ValueColumn<Row>(
            builder,
            0,
            "City",
            row => row.City + suffix,
            (nameof(LyraDataGridColumn<Row>.FilterType), LyraDataGridColumnFilterType.Select));
        var grid = RenderGrid(rows, Columns("-1"));
        Assert.Equal(["Gand-1", "Lyon-1"], Offered(grid));

        grid.Render(parameters => parameters.Add(component => component.Columns, Columns("-2")));

        Assert.Equal(["Gand-2", "Lyon-2"], Offered(grid));
    }

    // A column declared in a loop brings a new accessor at every render of the grid: the rows are read once more
    // with it, then no longer, however often the reader has the grid drawn again.
    [Fact]
    public void ColumnDeclaredInALoop_DoesNotHaveTheRowsReadAtEveryClickOfTheReader()
    {
        var rows = new CountingList(Rows());
        RenderFragment columns = builder =>
        {
            foreach (var suffix in (string[])["!"])
            {
                DataGridTestSetup.ValueColumn<Row>(
                    builder,
                    0,
                    "City",
                    row => row.City + suffix,
                    (nameof(LyraDataGridColumn<Row>.FilterType), LyraDataGridColumnFilterType.Select));
            }
        };
        var grid = this.RenderDataGrid(rows, columns, parameters => Filtering(parameters)
            .Add(component => component.SelectionMode, LyraDataGridSelectionMode.Multiple));
        void SelectRow(int index) => grid.FindAll("tbody input[type=checkbox]")[index].Change(true);
        SelectRow(0);
        var renders = grid.RenderCount;
        var read = rows.Enumerations;

        SelectRow(1);
        SelectRow(2);

        Assert.True(grid.RenderCount >= renders + 2);
        Assert.Equal(read, rows.Enumerations);
        Assert.All(grid.FindAll("tbody input[type=checkbox]"), box => Assert.True(box.HasAttribute("checked")));
        Assert.Equal(["Gand!", "Lyon!"], Offered(grid));
    }

    private sealed class CountingList(List<Row> rows) : IReadOnlyList<Row>
    {
        public int Enumerations { get; private set; }

        public int Count => rows.Count;

        public Row this[int index] => rows[index];

        public IEnumerator<Row> GetEnumerator()
        {
            Enumerations++;
            return rows.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
