using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;
using Row = LyraEuropa.Blazor.Tests.DataGridExportTestHost.Row;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The header and footer bars of the grid: inside the table's frame, each shown or not, carrying the
/// export buttons at its start or its end, the formats switched one by one, icon buttons named "Export
/// as ...", and the host's content beside them. Without a bar the grid renders as before.
/// </summary>
public sealed class DataGridBarsTests : LyraBunitContext
{
    private static readonly Row[] Rows =
    [
        DataGridExportTestHost.Delta,
        DataGridExportTestHost.Alpha
    ];

    private IRenderedComponent<DataGridExportTestHost> Grid(Action<ComponentParameterCollectionBuilder<DataGridExportTestHost>> parameters) =>
        Render<DataGridExportTestHost>(builder =>
        {
            builder.Add(component => component.Items, Rows);
            parameters(builder);
        });

    private static IReadOnlyList<string?> Labels(AngleSharp.Dom.IElement scope) =>
        scope.QuerySelectorAll(".lyra-data-grid__export-button").Select(button => button.GetAttribute("aria-label")).ToArray();

    [Fact]
    public void WithoutBars_TheTableIsNotFramed_AndNothingIsExported()
    {
        var host = Grid(_ => { });

        Assert.Empty(host.FindAll(".lyra-data-grid__frame"));
        Assert.Empty(host.FindAll(".lyra-data-grid__bar"));
        Assert.Contains(host.Find(".lyra-data-grid").Children, child => child.ClassList.Contains("lyra-data-grid__viewport"));
    }

    [Fact]
    public void BothBars_ShareTheFrame_AroundTheRows()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.HeaderBarExport, LyraDataGridBarExport.None)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.None));

        var frame = host.Find(".lyra-data-grid__frame");
        Assert.Equal(["lyra-data-grid__bar--header", "lyra-data-grid__viewport", "lyra-data-grid__bar--footer"],
            frame.Children.Select(child => child.ClassList.First(name => name is "lyra-data-grid__bar--header" or "lyra-data-grid__viewport" or "lyra-data-grid__bar--footer")));
        // A bar whose export is None carries no button.
        Assert.Empty(host.FindAll(".lyra-data-grid__export"));
    }

    [Fact]
    public void AShownBar_CarriesTheButtons_AtItsStart_ByDefault()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.HeaderBarContent, (RenderFragment)(content => content.AddContent(0, "en-tête"))));

        foreach (var bar in host.FindAll(".lyra-data-grid__bar"))
        {
            Assert.Equal(["Exporter en Markdown", "Exporter en CSV", "Exporter en Excel"], Labels(bar));
            Assert.True(bar.Children[0].ClassList.Contains("lyra-data-grid__export"));
        }

        Assert.Equal(2, host.FindAll(".lyra-data-grid__bar").Count);
    }

    [Fact]
    public void TheGridItself_PutsTheButtons_AtTheStartOfAShownBar_ByDefault()
    {
        // Rendered without the test host, which always passes a value of its own: only the grid's default
        // decides here.
        var grid = Render<LyraDataGrid<Row>>(builder => builder
            .Add(component => component.Items, Rows)
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, true));

        Assert.Equal(LyraDataGridBarExport.Start, grid.Instance.HeaderBarExport);
        Assert.Equal(LyraDataGridBarExport.Start, grid.Instance.FooterBarExport);
        foreach (var bar in grid.FindAll(".lyra-data-grid__bar"))
        {
            Assert.NotEmpty(Labels(bar));
            Assert.True(bar.Children[0].ClassList.Contains("lyra-data-grid__export"));
        }

        Assert.Equal(2, grid.FindAll(".lyra-data-grid__bar").Count);
    }


    [Fact]
    public void EveryFormat_IsOnByDefault_EachAnIconButton()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.Start));

        var footer = host.Find(".lyra-data-grid__bar--footer");
        // PDF needs a renderer of the host: no button here, as before.
        Assert.Equal(["Exporter en Markdown", "Exporter en CSV", "Exporter en Excel"], Labels(footer));
        foreach (var button in footer.QuerySelectorAll(".lyra-data-grid__export-button"))
        {
            Assert.Equal(button.GetAttribute("aria-label"), button.GetAttribute("title"));
            Assert.Equal(string.Empty, button.TextContent.Trim());
            Assert.NotNull(button.QuerySelector(".lyra-icon"));
        }

        Assert.DoesNotContain("Tout exporter", host.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGridItself_ShowsIconsAlone_ByDefault()
    {
        // Rendered without the test host, so only the grid's default decides.
        var grid = Render<LyraDataGrid<Row>>(builder => builder
            .Add(component => component.Items, Rows)
            .Add(component => component.ShowFooterBar, true));

        Assert.False(grid.Instance.ShowExportButtonText);
        Assert.All(grid.FindAll(".lyra-data-grid__export-button"), button => Assert.Equal(string.Empty, button.TextContent.Trim()));
    }

    [Fact]
    public void ShowExportButtonText_WritesTheFormatBesideTheIcon_AndKeepsTheNameAndTitle()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.ShowExportButtonText, true));

        var buttons = host.Find(".lyra-data-grid__bar--footer").QuerySelectorAll(".lyra-data-grid__export-button");
        Assert.Equal(["Markdown", "CSV", "Excel"], buttons.Select(button => button.TextContent.Trim()));
        Assert.Equal(["Exporter en Markdown", "Exporter en CSV", "Exporter en Excel"], buttons.Select(button => button.GetAttribute("aria-label")));
        foreach (var button in buttons)
        {
            Assert.Equal(button.GetAttribute("aria-label"), button.GetAttribute("title"));
            // WCAG 2.5.3: the accessible name contains the visible text.
            Assert.Contains(button.TextContent.Trim(), button.GetAttribute("aria-label"), StringComparison.Ordinal);
            Assert.NotNull(button.QuerySelector(".lyra-icon"));
        }
    }

    [Fact]
    public void TheFormats_AreSwitchedOneByOne()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.End)
            .Add(component => component.ExportCsv, false)
            .Add(component => component.ExportExcel, false)
            .Add(component => component.ExportPdf, false));

        Assert.Equal(["Exporter en Markdown"], Labels(host.Find(".lyra-data-grid__bar--footer")));
    }

    [Fact]
    public void NoFormatLeft_LeavesTheBar_WithoutButtons()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.End)
            .Add(component => component.ExportMarkdown, false)
            .Add(component => component.ExportCsv, false)
            .Add(component => component.ExportExcel, false));

        Assert.NotNull(host.Find(".lyra-data-grid__bar--footer"));
        Assert.Empty(host.FindAll(".lyra-data-grid__export"));
    }

    [Theory]
    [InlineData(LyraDataGridBarExport.Start, true)]
    [InlineData(LyraDataGridBarExport.End, false)]
    public void TheButtons_SitAtTheChosenSide_OfTheHostContent(LyraDataGridBarExport side, bool first)
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.HeaderBarExport, side)
            .Add(component => component.HeaderBarContent, (RenderFragment)(content => content.AddMarkupContent(0, "<span class=\"host-note\">3 dossiers</span>"))));

        var children = host.Find(".lyra-data-grid__bar--header").Children.ToList();
        var buttons = children.FindIndex(child => child.ClassList.Contains("lyra-data-grid__export"));
        var content = children.FindIndex(child => child.ClassList.Contains("lyra-data-grid__bar-content"));
        Assert.Equal(first, buttons < content);
        Assert.Equal("3 dossiers", children[content].QuerySelector(".host-note")!.TextContent);
    }

    [Fact]
    public void AHeaderBarForTheHostAlone_HasNoButton_AndNoFooter()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.HeaderBarExport, LyraDataGridBarExport.None)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.End)
            .Add(component => component.HeaderBarContent, (RenderFragment)(content => content.AddContent(0, "en-tête"))));

        Assert.Equal("en-tête", host.Find(".lyra-data-grid__bar--header .lyra-data-grid__bar-content").TextContent);
        Assert.Empty(host.FindAll(".lyra-data-grid__export"));
        Assert.Empty(host.FindAll(".lyra-data-grid__bar--footer"));
    }

    [Fact]
    public void AHiddenBar_CarriesNothing_EvenWhenAskedToExport()
    {
        var host = Grid(builder => builder
            .Add(component => component.HeaderBarExport, LyraDataGridBarExport.Start)
            .Add(component => component.FooterBarContent, (RenderFragment)(content => content.AddContent(0, "pied"))));

        Assert.Empty(host.FindAll(".lyra-data-grid__bar"));
        Assert.DoesNotContain("pied", host.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void EachBar_CarriesItsOwnButtons()
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.ShowFooterBar, true)
            .Add(component => component.HeaderBarExport, LyraDataGridBarExport.End)
            .Add(component => component.FooterBarExport, LyraDataGridBarExport.None));

        Assert.Single(host.Find(".lyra-data-grid__bar--header").QuerySelectorAll(".lyra-data-grid__export"));
        Assert.Empty(host.Find(".lyra-data-grid__bar--footer").QuerySelectorAll(".lyra-data-grid__export"));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TheExportBars_AreShownInTheFrame_WhereTheyAreAsked(bool header, bool footer)
    {
        var host = Grid(builder => builder
            .Add(component => component.ShowHeaderBar, header)
            .Add(component => component.ShowFooterBar, footer)
            .Add(component => component.ExportExcel, false)
            .Add(component => component.ExportPdf, false));

        Assert.Equal(header, host.FindAll(".lyra-data-grid__frame > .lyra-data-grid__bar--header").Count == 1);
        Assert.Equal(footer, host.FindAll(".lyra-data-grid__frame > .lyra-data-grid__bar--footer").Count == 1);
        // The four switches keep a fixed order; the buttons sit at the start.
        foreach (var bar in host.FindAll(".lyra-data-grid__bar"))
        {
            Assert.Equal(["Exporter en Markdown", "Exporter en CSV"], Labels(bar));
            Assert.True(bar.Children[0].ClassList.Contains("lyra-data-grid__export"));
        }
    }
}
