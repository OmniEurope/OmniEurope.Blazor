using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Row = LyraEuropa.Blazor.Tests.DataGridExportTestHost.Row;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Where the export buttons of the grid go when the application writes no side: at the bottom right (the end of the
/// footer bar), once, without an empty bar above the rows. A side the application writes is kept. The grid is
/// rendered without the test host, which always passes sides of its own: only the grid's defaults decide here.
/// </summary>
public sealed class DataGridExportPlacementTests : LyraBunitContext
{
    private static readonly Row[] Rows =
    [
        DataGridExportTestHost.Delta,
        DataGridExportTestHost.Alpha
    ];

    private static readonly RenderFragment HostContent = content => content.AddContent(0, "3 dossiers");

    private IRenderedComponent<LyraDataGrid<Row>> Grid(Action<ComponentParameterCollectionBuilder<LyraDataGrid<Row>>> parameters) =>
        Render<LyraDataGrid<Row>>(builder =>
        {
            builder.Add(grid => grid.Items, Rows);
            parameters(builder);
        });

    /// <summary>The bars of the frame, as "header" or "footer", in the order of the page.</summary>
    private static string[] Bars(IRenderedComponent<LyraDataGrid<Row>> grid) =>
        grid.FindAll(".lyra-data-grid__bar")
            .Select(bar => bar.ClassList.Contains("lyra-data-grid__bar--header") ? "header" : "footer")
            .ToArray();

    /// <summary>Each group of export buttons, as the bar that carries it and its side of the host's content.</summary>
    private static string[] Exports(IRenderedComponent<LyraDataGrid<Row>> grid) =>
        grid.FindAll(".lyra-data-grid__export")
            .Select(group =>
            {
                var bar = group.ParentElement!;
                var children = bar.Children.ToList();
                var buttons = children.FindIndex(child => child.ClassList.Contains("lyra-data-grid__export"));
                var content = children.FindIndex(child => child.ClassList.Contains("lyra-data-grid__bar-content"));
                var part = bar.ClassList.Contains("lyra-data-grid__bar--header") ? "header" : "footer";
                return $"{part}:{(buttons < content ? "start" : "end")}";
            })
            .ToArray();

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void WithoutASideWritten_TheButtonsAreAtTheBottomRight_Once_AndNoBarStaysEmptyAbove(bool header, bool footer)
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, header)
            .Add(component => component.ShowFooterBar, footer));

        Assert.Equal(["footer"], Bars(grid));
        Assert.Equal(["footer:end"], Exports(grid));
        Assert.NotEmpty(grid.FindAll(".lyra-data-grid__frame > .lyra-data-grid__viewport + .lyra-data-grid__bar--footer"));
    }

    [Fact]
    public void TheContentOfTheHeaderBar_StaysAbove_AndTheButtonsGoDown()
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.HeaderBarContent, HostContent));

        Assert.Equal(["header", "footer"], Bars(grid));
        Assert.Equal("3 dossiers", grid.Find(".lyra-data-grid__bar--header .lyra-data-grid__bar-content").TextContent);
        Assert.Equal(["footer:end"], Exports(grid));
    }

    [Fact]
    public void TheColumnChooser_StaysAbove_AndTheButtonsGoDown()
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.AllowColumnHide, true));

        Assert.Equal(["header", "footer"], Bars(grid));
        Assert.NotEmpty(grid.FindAll(".lyra-data-grid__bar--header .lyra-data-grid__chooser"));
        Assert.Equal(["footer:end"], Exports(grid));
    }

    [Fact]
    public void AColumnChooserAlone_ExportsNothing()
    {
        var grid = Grid(builder => builder.Add(component => component.AllowColumnHide, true));

        Assert.Equal(["header"], Bars(grid));
        Assert.Empty(Exports(grid));
    }

    [Theory]
    [InlineData(LyraDataGridBarExport.Start, "header:start")]
    [InlineData(LyraDataGridBarExport.End, "header:end")]
    public void AHeaderSideWritten_IsKept_AndNotRepeatedBelow(LyraDataGridBarExport side, string place)
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.HeaderBarExport, side)
            .Add(component => component.HeaderBarContent, HostContent)
            .Add(component => component.FooterBarContent, HostContent));

        Assert.Equal([place], Exports(grid));
    }

    [Fact]
    public void BothSidesWritten_GiveBothBarsTheButtons()
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.HeaderBarExport, LyraDataGridBarExport.Start)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.End));

        Assert.Equal(["header:start", "footer:end"], Exports(grid));
    }

    [Fact]
    public void AHeaderWrittenNone_ExportsNothing_AndKeepsItsBar()
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.HeaderBarExport, LyraDataGridBarExport.None));

        Assert.Equal(["header"], Bars(grid));
        Assert.Empty(Exports(grid));
    }

    [Fact]
    public void AHeaderWrittenNone_WithAFooterBar_LeavesTheButtonsBelow()
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.HeaderBarExport, LyraDataGridBarExport.None));

        Assert.Equal(["header", "footer"], Bars(grid));
        Assert.Equal(["footer:end"], Exports(grid));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFooterWrittenNone_LeavesTheButtonsInTheHeader_AtItsRight(bool footer)
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, footer)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.None));

        Assert.Equal(["header:end"], Exports(grid));
    }

    [Fact]
    public void AFooterSideWritten_UnderAHeaderBarAlone_IsTheSideBelow()
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.Start));

        Assert.Equal(["footer"], Bars(grid));
        Assert.Equal(["footer:start"], Exports(grid));
    }

    [Fact]
    public void ASideOfAPreset_IsAWrittenSide()
    {
        Services.AddLyraEuropaPreset(typeof(LyraDataGrid<>), "rows", new Dictionary<string, object?>
        {
            [nameof(LyraDataGrid<Row>.HeaderBarExport)] = LyraDataGridBarExport.Start
        }, isDefault: true);

        var grid = Grid(builder => builder.Add(component => component.ShowHeaderBar, true));

        Assert.Equal(["header:start"], Exports(grid));
    }

    [Fact]
    public void WithNothingToWrite_NoBarIsDrawnForTheExport()
    {
        var grid = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ExportMarkdown, false)
            .Add(component => component.ExportCsv, false)
            .Add(component => component.ExportExcel, false));

        Assert.Empty(grid.FindAll(".lyra-data-grid__frame"));
    }
}
