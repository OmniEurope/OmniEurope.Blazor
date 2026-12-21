using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A text cell keeps to one line and ends in an ellipsis instead of spilling over the next column;
/// a templated cell stays unclipped so its badges, buttons and edit inputs are not cut.
/// </summary>
public sealed class DataGridCellClipTests : LyraBunitContext
{
    private const string TextCell = "lyra-data-grid__cell--text";

    [Fact]
    public void TextCells_CarryTheClipClass_TemplatedCellsDoNot()
    {
        var text = Render<DataGridLoopColumnsTestHost>(parameters => parameters.Add(component => component.CaptureValue, true));
        var templated = Render<DataGridLoopColumnsTestHost>();

        Assert.All(text.FindAll("tbody td[data-lyra-col]"), cell => Assert.Contains(TextCell, cell.ClassList));
        Assert.All(templated.FindAll("tbody td[data-lyra-col]"), cell => Assert.DoesNotContain(TextCell, cell.ClassList));
    }

    [Fact]
    public void ARowInEdit_UnclipsTheCellsThatShowAnEditInput()
    {
        var grid = Render<DataGridSurfaceTestHost>(parameters => parameters
            .Add(component => component.EditMode, LyraDataGridRowMode.Single));

        grid.FindAll(".lyra-data-grid__actions button")[0].Click();

        var editing = grid.Find(".surface-edit").Closest("td")!;
        Assert.DoesNotContain(TextCell, editing.ClassList);
        // The row's other column has no edit template: it still shows its text, clipped.
        Assert.Contains(TextCell, editing.ParentElement!.QuerySelector("td[data-lyra-col='Total']")!.ClassList);
        // The header and the footer keep their own rules (HeaderWrap).
        Assert.Empty(grid.FindAll($"thead .{TextCell}, tfoot .{TextCell}"));
    }

    [Fact]
    public async Task EveryGrid_TurnsOnTheTooltipOfCutCells_AndTurnsItOffWhenItGoes()
    {
        // The script shows the whole value of a cell only while it is cut (measured in the browser,
        // lyra-tooltip.js); the grid's part is to turn it on once and off when it is disposed.
        var grid = Render<DataGridLoopColumnsTestHost>(parameters => parameters.Add(component => component.CaptureValue, true));

        Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "installPackageTooltips");
        grid.Render();
        Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "installPackageTooltips");

        await DisposeComponentsAsync();
        Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "uninstallPackageTooltips");
    }

    [Fact]
    public void Stylesheet_ClipsTextCellsWithAnEllipsis()
    {
        var body = ShippedLookTests.Body(".lyra-data-grid tbody td.lyra-data-grid__cell--text");

        Assert.Equal("hidden", ShippedLookTests.Value(body, "overflow"));
        Assert.Equal("ellipsis", ShippedLookTests.Value(body, "text-overflow"));
        Assert.Equal("nowrap", ShippedLookTests.Value(body, "white-space"));
    }

    private sealed record TitleRow(string Reference);

    private IRenderedComponent<LyraDataGrid<TitleRow>> RenderNarrowTitle(Action<ComponentParameterCollectionBuilder<LyraDataGrid<TitleRow>>>? configure = null) =>
        Render<LyraDataGrid<TitleRow>>(parameters =>
        {
            parameters.Add(grid => grid.Items, [new TitleRow("A-1")])
                .Add(grid => grid.Columns, (Microsoft.AspNetCore.Components.RenderFragment)(builder =>
                {
                    DataGridTestSetup.PropertyColumn<TitleRow>(builder, 0, nameof(TitleRow.Reference), "Responsabilité", (nameof(LyraDataGridColumn<TitleRow>.Width), "4rem"));
                }));
            configure?.Invoke(parameters);
        });

    [Fact]
    public void ANarrowDeclaredWidth_DoesNotTurnTheTitleIntoATruncatedOne_UnlessAskedTo()
    {
        // The browser half (the title's scrollWidth never exceeds its clientWidth) is the boards probe; here the
        // inputs that decide it: the declared width is only the preferred one (fitted by the script, which
        // reads data-lyra-width), and truncation is opt-in on the grid or on the column.
        var wrapped = RenderNarrowTitle();

        Assert.DoesNotContain("lyra-data-grid--header-truncate", wrapped.Find(".lyra-data-grid").ClassList);
        var col = wrapped.Find("col[data-lyra-col='Reference']");
        Assert.Equal("4rem", col.GetAttribute("data-lyra-width"));
        Assert.Null(col.GetAttribute("data-lyra-truncate"));

        var truncated = RenderNarrowTitle(parameters => parameters.Add(grid => grid.HeaderWrap, LyraDataGridHeaderWrap.Truncate));
        Assert.Contains("lyra-data-grid--header-truncate", truncated.Find(".lyra-data-grid").ClassList);
    }

    [Fact]
    public void Stylesheet_ClipsNoTemplatedCellAndLetsResponsiveCardsWrap()
    {
        // Only the text-cell class clips: no rule hides the overflow of every body cell, which would
        // cut the focus rings, badges and popups of templated cells.
        Assert.DoesNotContain(
            ShippedLookTests.Rules(),
            rule => rule.Selector.StartsWith(".lyra-data-grid", StringComparison.Ordinal)
                && rule.Selector.EndsWith("tbody td", StringComparison.Ordinal)
                && rule.Body.Contains("overflow", StringComparison.Ordinal));

        var card = ShippedLookTests.Body(".lyra-data-grid--responsive .lyra-data-grid__table td.lyra-data-grid__cell--text");
        Assert.Equal("normal", ShippedLookTests.Value(card, "white-space"));
        Assert.Equal("anywhere", ShippedLookTests.Value(card, "overflow-wrap"));
    }
}
