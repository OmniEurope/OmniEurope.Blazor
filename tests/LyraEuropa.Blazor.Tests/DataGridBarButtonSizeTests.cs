using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraDataGrid{TItem}.BarButtonSize"/>: unset, the buttons of the bars (export, column chooser)
/// stay compact; set, they are buttons of that size, like the other buttons of the page.
/// </summary>
public sealed class DataGridBarButtonSizeTests : LyraBunitContext
{
    public sealed record Row(string Name, int Amount);

    private static readonly IReadOnlyList<Row> Rows = [new("a", 1), new("b", 2)];

    private static readonly RenderFragment Columns = builder =>
    {
        builder.OpenComponent<LyraDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, nameof(LyraDataGridColumn<Row>.Property), nameof(Row.Name));
        builder.CloseComponent();
        builder.OpenComponent<LyraDataGridColumn<Row>>(2);
        builder.AddComponentParameter(3, nameof(LyraDataGridColumn<Row>.Property), nameof(Row.Amount));
        builder.CloseComponent();
    };

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid(LyraControlSize? size) =>
        Render<LyraDataGrid<Row>>(parameters => parameters
            .Add(component => component.Items, Rows)
            .Add(component => component.ShowHeaderBar, true)
            .Add(component => component.AllowColumnHide, true)
            .Add(component => component.BarButtonSize, size)
            .Add(component => component.Columns, Columns));

    [Fact]
    public void Unset_KeepsTheBarButtonsCompact()
    {
        var grid = RenderGrid(null);

        var buttons = grid.FindAll(".lyra-data-grid__export-button, .lyra-data-grid__chooser-toggle");
        Assert.NotEmpty(grid.FindAll(".lyra-data-grid__export-button"));
        Assert.Single(grid.FindAll(".lyra-data-grid__chooser-toggle"));
        Assert.All(buttons, button =>
        {
            Assert.Contains("lyra-data-grid__bar-button--compact", button.ClassList);
            Assert.Contains("lyra-button--small", button.ClassList);
            // Without their text (ShowExportButtonText false), the export buttons and the column chooser
            // are icon-only squares: their icon is the button's Icon, not its content.
            Assert.Contains("lyra-button--icon", button.ClassList);
        });
    }

    [Theory]
    [InlineData(LyraControlSize.Small, "lyra-button--small")]
    [InlineData(LyraControlSize.Medium, "lyra-button--medium")]
    [InlineData(LyraControlSize.Large, "lyra-button--large")]
    public void Set_GivesTheBarButtonsThatSize_WithoutTheCompactReduction(LyraControlSize size, string sizeClass)
    {
        var grid = RenderGrid(size);

        var buttons = grid.FindAll(".lyra-data-grid__export-button, .lyra-data-grid__chooser-toggle");
        Assert.True(buttons.Count > 1);
        Assert.All(buttons, button =>
        {
            Assert.DoesNotContain("lyra-data-grid__bar-button--compact", button.ClassList);
            Assert.Contains(sizeClass, button.ClassList);
        });
    }
}
