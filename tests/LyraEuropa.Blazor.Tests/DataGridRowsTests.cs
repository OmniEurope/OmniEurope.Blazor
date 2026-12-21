using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Covers the defects found while reworking the grid for the recette: columns collapsing on a
/// narrow screen, clicks and keys of the control cells leaking to the row, the header checkbox and
/// expand button acting on the rows on screen only, a page left past the end, and the filter
/// editors that stretched the header.
/// </summary>
public sealed class DataGridRowsTests : LyraBunitContext
{
    private const string GridModule = LyraModules.Grid;

    [Fact]
    public void SelectAll_TicksTheSelectableRowsOnScreenThenClearsThem()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.RowRender, args => args.Selectable = args.Item.Id != 1));

        var selectAll = host.Find(".lyra-data-grid__select-all");
        Assert.False(selectAll.HasAttribute("checked"));

        selectAll.Change(true);

        // Row 1 is vetoed by RowRender and row 3 is on the next page: only row 2 is taken.
        Assert.Equal([2], host.Instance.SelectedKeys);
        Assert.True(host.Find(".lyra-data-grid__select-all").HasAttribute("checked"));

        host.Find(".lyra-data-grid__select-all").Change(false);

        Assert.Empty(host.Instance.SelectedKeys);
    }

    [Fact]
    public void SelectAll_SkipsTheRowAnIndexedRowCallbackVetoes()
    {
        // The callback vetoes the second row by its index: the header used to describe every row as
        // index 0 and selected the disabled row with the others (audit RCL-GRID-ROW-INDEX-001).
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.RowRender, args => args.Selectable = args.Index != 1));
        Assert.True(host.FindAll("tbody input.lyra-checkbox")[1].HasAttribute("disabled"));

        host.Find(".lyra-data-grid__select-all").Change(true);

        Assert.Equal([1], host.Instance.SelectedKeys);
        Assert.True(host.Find(".lyra-data-grid__select-all").HasAttribute("checked"));
    }

    [Fact]
    public void ExpandAll_SkipsTheRowAnIndexedRowCallbackVetoes()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.RowRender, args => args.Expandable = args.Index != 1));

        host.Find("thead .lyra-data-grid__expand").Click();

        Assert.Equal([1], host.Instance.ExpandedKeys);
    }

    [Fact]
    public void SelectAll_LeavesTheSelectionOfOtherPagesAlone()
    {
        var host = Render<DataGridRowsTestHost>();
        host.Find(".lyra-pager button[aria-label=\"Page suivante\"]").Click();
        host.Find("tbody input.lyra-checkbox").Change(true);
        Assert.Equal([3], host.Instance.SelectedKeys);

        host.Find(".lyra-pager button[aria-label=\"Page précédente\"]").Click();
        host.Find(".lyra-data-grid__select-all").Change(true);
        host.Find(".lyra-data-grid__select-all").Change(false);

        Assert.Equal([3], host.Instance.SelectedKeys);
    }

    [Fact]
    public void SelectAll_IsOnlyOfferedForMultipleSelection()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.SelectionMode, LyraDataGridSelectionMode.Single));

        Assert.Empty(host.FindAll(".lyra-data-grid__select-all"));
    }

    [Fact]
    public void ControlCells_KeepTheirClicksFromTheRow()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.SelectOnRowClick, true));

        // The tick itself selects; the click that carries it must not reach the row and toggle the
        // selection straight back, which is what happened with a row that selects on click.
        // bUnit bubbles a click the way the browser does and refuses one that no handler hears:
        // the checkbox's own click reaching nothing is the proof the row never sees it.
        var checkbox = host.Find("tbody td[data-lyra-control=\"select\"] input");
        Assert.Throws<MissingEventHandlerException>(() => checkbox.Click());
        checkbox.Change(true);
        host.Find("tbody td[data-lyra-control=\"expand\"] button").Click();
        host.FindAll("tbody td.lyra-data-grid__actions button")[0].Click();

        Assert.Equal(0, host.Instance.RowClicks);
        Assert.Equal([1], host.Instance.SelectedKeys);

        // A click on a data cell still is a row click, and selects the row.
        host.FindAll("tbody tr[data-lyra-row-index]")[1].QuerySelector("td[data-lyra-col=\"city\"]")!.Click();
        Assert.Equal(1, host.Instance.RowClicks);
        Assert.Equal([1, 2], host.Instance.SelectedKeys);
    }

    [Fact]
    public void RowBeingEdited_KeepsItsKeysAndClicksInTheEditor()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.SelectOnRowClick, true));

        host.FindAll("tbody td.lyra-data-grid__actions button")[0].Click();
        var editor = host.Find(".rows-edit");

        // A space typed in the editor, or a click placing the caret, is not a request for the row.
        Assert.Throws<MissingEventHandlerException>(() => editor.KeyDown(" "));
        Assert.Throws<MissingEventHandlerException>(() => editor.Click());

        Assert.Equal(0, host.Instance.RowClicks);
        Assert.Empty(host.Instance.SelectedKeys);
    }

    [Fact]
    public void EditColumn_UsesLabelledIconButtonsInsideARealTableCell()
    {
        var host = Render<DataGridRowsTestHost>();

        var edit = host.Find("tbody td.lyra-data-grid__actions .lyra-data-grid__actions-group button");
        Assert.Equal("Modifier", edit.GetAttribute("aria-label"));
        Assert.Equal("Modifier", edit.GetAttribute("title"));
        Assert.NotNull(edit.QuerySelector("svg.lyra-icon"));

        edit.Click();

        var buttons = host.FindAll("tbody tr[data-lyra-row-index]")[0].QuerySelectorAll(".lyra-data-grid__actions button");
        Assert.Equal(["Enregistrer", "Annuler"], buttons.Select(button => button.GetAttribute("aria-label")));
    }

    [Fact]
    public void ExpandAll_OpensTheRowsOnScreenAndClosesThemAgain()
    {
        var host = Render<DataGridRowsTestHost>();
        host.Find(".lyra-pager button[aria-label=\"Page suivante\"]").Click();
        host.Find("tbody td[data-lyra-control=\"expand\"] button").Click();
        Assert.Equal([3], host.Instance.ExpandedKeys);
        host.Find(".lyra-pager button[aria-label=\"Page précédente\"]").Click();

        // Row 3, open on another page, used to turn the button into a no-op on this one.
        host.Find("thead .lyra-data-grid__expand").Click();
        Assert.Equal([1, 2, 3], host.Instance.ExpandedKeys.Order());
        Assert.Equal(2, host.FindAll(".lyra-data-grid__detail").Count);

        host.Find("thead .lyra-data-grid__expand").Click();
        Assert.Equal([3], host.Instance.ExpandedKeys);
    }

    [Fact]
    public void ExpandAll_WithNoRowOnScreen_StaysClosedAndOpensNothing()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.Items, Array.Empty<DataGridRowsTestHost.Row>()));
        var expandAll = host.Find("thead .lyra-data-grid__expand");
        Assert.Equal("false", expandAll.GetAttribute("aria-expanded"));

        expandAll.Click();

        Assert.Empty(host.Instance.ExpandedKeys);
        Assert.Equal("false", host.Find("thead .lyra-data-grid__expand").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void ExpandAll_IsNotOfferedWhenOnlyOneRowMayBeOpen()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.ExpandMode, LyraDataGridRowMode.Single));

        Assert.Empty(host.FindAll("thead .lyra-data-grid__expand"));
    }

    [Fact]
    public void PagePastTheEnd_IsBroughtBackToTheLastPageAndReported()
    {
        var host = Render<DataGridRowsTestHost>();
        host.Find(".lyra-pager button[aria-label=\"Dernière page\"]").Click();
        Assert.Equal(3, host.Instance.Page);

        host.Render(parameters => parameters.Add(component => component.Items, host.Instance.Items.Take(3).ToArray()));

        Assert.Equal(2, host.Instance.Page);
        Assert.Contains("Page 2 sur 2", host.Find(".lyra-pager").TextContent, StringComparison.Ordinal);
        Assert.Contains("Chloe", host.Find("tbody").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void TableMinimumWidth_AddsDeclaredWidthsFloorsAndControlColumns()
    {
        var module = JSInterop.SetupModule(GridModule);
        var host = Render<DataGridRowsTestHost>();

        var minimum = host.FindComponent<LyraDataGrid<DataGridRowsTestHost.Row>>().Instance.TableMinimumWidth();

        // Name declares 10rem, City nothing (the auto floor), Score only a minimum; then the expand,
        // selection and edit columns.
        Assert.Equal(
            "calc(10rem + var(--lyra-data-grid-column-min-width) + 6rem + var(--lyra-data-grid-control-width) + var(--lyra-data-grid-control-width) + var(--lyra-data-grid-edit-width))",
            minimum);
        var applied = Assert.Single(module.Invocations["applyColumns"]);
        Assert.Equal(minimum, applied.Arguments[2]);
    }

    [Fact]
    public void FrozenColumn_FreezesTheControlColumnsBeforeItAndIsReanchoredAfterEachRender()
    {
        var module = JSInterop.SetupModule(GridModule);
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.FreezeName, true));

        Assert.All(
            host.FindAll("[data-lyra-control]"),
            cell => Assert.Contains("lyra-data-grid__column--frozen", cell.ClassName, StringComparison.Ordinal));
        Assert.Equal("lyra-data-grid__header-row", host.Find("thead tr").ClassName);

        var before = module.Invocations["applyFrozen"].Count;
        host.Find(".lyra-pager button[aria-label=\"Page suivante\"]").Click();

        Assert.True(module.Invocations["applyFrozen"].Count > before, "The new page's cells were not re-anchored.");
    }

    [Fact]
    public void ControlColumns_AreNotFrozenWhileNoColumnIs()
    {
        var host = Render<DataGridRowsTestHost>();

        Assert.All(
            host.FindAll("[data-lyra-control]"),
            cell => Assert.DoesNotContain("lyra-data-grid__column--frozen", cell.ClassName, StringComparison.Ordinal));
    }

    [Fact]
    public void MultiSelectFilter_FoldsIntoOneLineInTheFilterRowAndOpensInTheMenu()
    {
        var inline = Render<DataGridRowsTestHost>();

        var folded = inline.Find("td[data-lyra-col=\"city\"] details.lyra-data-grid__multi");
        Assert.Equal("Filtrer", folded.QuerySelector(".lyra-data-grid__multi-text")!.TextContent);
        folded.QuerySelectorAll(".lyra-multi-select__checkbox")[1].Change(true);

        // Suggestions are ordered: Liege, Mons, Namur.
        Assert.Equal("Mons", inline.Find("td[data-lyra-col=\"city\"] .lyra-data-grid__multi-text").TextContent);
        Assert.Single(inline.FindAll("tbody tr[data-lyra-row-index]"));

        var menu = Render<DataGridRowsTestHost>(parameters => parameters.Add(component => component.ShowHeaderFilterMenu, true));
        Assert.Empty(menu.FindAll(".lyra-data-grid__filters"));
        Assert.Empty(menu.FindAll("details.lyra-data-grid__multi"));
        Assert.Equal(3, menu.FindAll("th[data-lyra-col=\"city\"] .lyra-data-grid__popover-panel .lyra-multi-select__checkbox").Count);
    }

    [Fact]
    public void FilterReset_OnlyShowsWhileTheColumnIsFilteredAndClearsIt()
    {
        var host = Render<DataGridRowsTestHost>();
        Assert.Empty(host.FindAll(".lyra-data-grid__filter-reset"));
        // The inline row no longer repeats a text "clear" button under every filter.
        Assert.Empty(host.FindAll(".lyra-data-grid__filters .lyra-data-grid__filter-clear"));

        host.Find("td[data-lyra-col=\"name\"] .lyra-data-grid__filter").Input("bo");
        Assert.Single(host.FindAll("tbody tr[data-lyra-row-index]"));

        var reset = host.Find("td[data-lyra-col=\"name\"] .lyra-data-grid__filter-reset");
        Assert.Equal("Effacer", reset.GetAttribute("aria-label"));
        reset.Click();

        Assert.Empty(host.FindAll(".lyra-data-grid__filter-reset"));
        Assert.Equal(2, host.FindAll("tbody tr[data-lyra-row-index]").Count);
    }

    [Fact]
    public void AdvancedFilter_EditsInAPopoverAndSummarisesTheAppliedCondition()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.FilterMode, LyraDataGridFilterMode.Advanced));

        var cell = host.Find("td[data-lyra-col=\"name\"]");
        Assert.NotNull(cell.QuerySelector("details[data-lyra-popover] .lyra-data-grid__popover-panel .lyra-data-grid__filter-apply"));
        Assert.Equal("Filtrer", cell.QuerySelector(".lyra-data-grid__advanced-summary")!.TextContent);

        host.Find("td[data-lyra-col=\"name\"] .lyra-data-grid__filter").Input("e");
        // Nothing applies before the apply action, and nothing offers to be cleared either.
        Assert.Equal(2, host.FindAll("tbody tr[data-lyra-row-index]").Count);
        Assert.Empty(host.FindAll("td[data-lyra-col=\"name\"] .lyra-data-grid__filter-reset"));

        host.Find("td[data-lyra-col=\"name\"] .lyra-data-grid__filter-apply").Click();

        Assert.Equal("Contient e", host.Find("td[data-lyra-col=\"name\"] .lyra-data-grid__advanced-summary").TextContent);
        Assert.Equal(["Alice", "Chloe"], host.FindAll("tbody tr[data-lyra-row-index] td[data-lyra-col=\"name\"]").Select(td => td.TextContent));
        Assert.NotNull(host.Find("td[data-lyra-col=\"name\"] .lyra-data-grid__filter-reset"));
    }

    [Fact]
    public void AdvancedFilter_CombinesTwoConditions_AndReadsAnUnknownChoiceAsTheDefault()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.FilterMode, LyraDataGridFilterMode.Advanced)
            .Add(component => component.PageSize, 10));
        const string Cell = "td[data-lyra-col=\"name\"]";
        string[] Names() => [.. host.FindAll("tbody tr[data-lyra-row-index] td[data-lyra-col=\"name\"]").Select(td => td.TextContent)];
        string Summary() => host.Find($"{Cell} .lyra-data-grid__advanced-summary").TextContent;
        void Apply() => host.Find($"{Cell} .lyra-data-grid__filter-apply").Click();

        host.FindAll($"{Cell} .lyra-data-grid__filter")[0].Input("li");
        host.Find($"{Cell} .lyra-data-grid__filter-logical").Change(nameof(LyraDataGridLogicalOperator.Or));
        host.FindAll($"{Cell} .lyra-data-grid__filter-operator")[1].Change(nameof(LyraDataGridFilterOperator.StartsWith));
        host.FindAll($"{Cell} .lyra-data-grid__filter")[1].Input("E");
        // Staged only: the second condition waits for the apply action like the first.
        Assert.Equal(5, Names().Length);
        Apply();

        Assert.Equal("Contient li ou Commence par E", Summary());
        Assert.Equal(["Alice", "Emma"], Names());

        // A choice the editor does not know falls back to the column's defaults: And, and its own second operator.
        host.Find($"{Cell} .lyra-data-grid__filter-logical").Change("bogus");
        host.FindAll($"{Cell} .lyra-data-grid__filter-operator")[1].Change("bogus");
        Apply();

        Assert.Equal("Contient li et Contient E", Summary());
        Assert.Equal(["Alice"], Names());

        // With the first value emptied, the second condition alone filters and alone is summarised.
        host.FindAll($"{Cell} .lyra-data-grid__filter")[0].Input(string.Empty);
        Apply();

        Assert.Equal("Contient E", Summary());
        Assert.Equal(["Alice", "Chloe", "Emma"], Names());
    }

    [Fact]
    public void AdvancedFilter_SummarisesAValuelessCondition_ByItsOperatorAlone()
    {
        var host = Render<DataGridRowsTestHost>(parameters => parameters
            .Add(component => component.FilterMode, LyraDataGridFilterMode.Advanced));
        const string Cell = "td[data-lyra-col=\"name\"]";

        // A valueless operator applies without a value, and the summary names the operator without one.
        host.FindAll($"{Cell} .lyra-data-grid__filter-operator")[0].Change(nameof(LyraDataGridFilterOperator.IsNotEmpty));
        host.Find($"{Cell} .lyra-data-grid__filter-apply").Click();

        Assert.Equal("N'est pas vide", host.Find($"{Cell} .lyra-data-grid__advanced-summary").TextContent);
    }

    [Fact]
    public void Popovers_AreWiredOnlyWhenAFilterOpensSomething()
    {
        var module = JSInterop.SetupModule(GridModule);
        Render<DataGridRowsTestHost>();
        Assert.Single(module.Invocations["attachFilterMenus"]);

        var plain = JSInterop.SetupModule(GridModule);
        Render<LyraDataGrid<int>>(parameters => parameters.Add(component => component.Items, new[] { 1, 2 }));
        Assert.Empty(plain.Invocations["attachFilterMenus"]);
    }

    [Fact]
    public void FilterTemplate_DeclaredInAChildComponentStillRefiltersTheGrid()
    {
        var host = Render<DataGridNestedFilterTestHost>();
        Assert.Equal(3, host.FindAll("tbody tr[data-lyra-row-index]").Count);

        // Suggestions are ordered: Liege, Namur. The callback runs in the columns component, whose
        // own re-render never reached the grid: the tick was taken and nothing was filtered.
        host.FindAll("td[data-lyra-col=\"city\"] .lyra-multi-select__checkbox")[0].Change(true);

        var row = Assert.Single(host.FindAll("tbody tr[data-lyra-row-index]"));
        Assert.Contains("Bob", row.TextContent, StringComparison.Ordinal);
        Assert.Equal("Liege", host.Find("td[data-lyra-col=\"city\"] .lyra-data-grid__multi-text").TextContent);
    }
}
