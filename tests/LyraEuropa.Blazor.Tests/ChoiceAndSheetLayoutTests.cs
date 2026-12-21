namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Layout defects seen in the published showcase: the HTML editor page, whose fixed width widened the
/// column holding it, its status bar, its toolbar separators, and the button-based choices whose wrapped
/// label was centred and whose box started later than the two-state check box.
/// </summary>
public sealed class ChoiceAndSheetLayoutTests
{
    [Fact]
    public void Sheet_CapsItsPageAtFiftyRemInsteadOfFixingItsWidth()
    {
        var body = ShippedLookTests.Body(".lyra-document-editor--sheet .lyra-html-editor__surface");

        Assert.Equal("50rem", ShippedLookTests.Value(body, "max-width"));
        Assert.Equal("calc(100% - 2 * var(--lyra-space-md))", ShippedLookTests.Value(body, "width"));
    }

    [Fact]
    public void StatusBar_KeepsTheCountsTogetherAndSendsTheExportsToTheEnd()
    {
        Assert.Equal("flex-start", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-document-editor__status"), "justify-content"));
        Assert.Equal("auto", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-document-editor__actions"), "margin-inline-start"));
    }

    [Fact]
    public void ToolbarSeparator_IsDrawnInTheGapBeforeItsGroup_AndClippedAtTheStartOfARow()
    {
        var group = ShippedLookTests.Body(".lyra-html-editor__group");
        Assert.Equal("relative", ShippedLookTests.Value(group, "position"));
        Assert.Equal("wrap", ShippedLookTests.Value(group, "flex-wrap"));

        var separator = ShippedLookTests.Body(".lyra-html-editor__separator");
        Assert.Equal("absolute", ShippedLookTests.Value(separator, "position"));
        // Centred in the column gap between groups, four paddings and a rule wide.
        Assert.Equal("calc(-2 * var(--lyra-space-xs) - var(--lyra-border-width))", ShippedLookTests.Value(separator, "inset-inline-start"));

        var toolbar = ShippedLookTests.Body(".lyra-html-editor__toolbar");
        Assert.Equal("calc(var(--lyra-space-xs) * 4 + var(--lyra-border-width))", ShippedLookTests.Value(toolbar, "column-gap"));
        Assert.Equal("hidden", ShippedLookTests.Value(toolbar, "overflow"));
    }

    [Fact]
    public void HtmlEditor_KeepsItsContainerWidth_AndScrollsAWidePreview()
    {
        // A wide table in the source view's preview must not widen the editor (and its toolbar and menu)
        // past its container: the single grid column may shrink to zero, the preview scrolls on its own.
        var editor = ShippedLookTests.Body(".lyra-html-editor, .lyra-code-editor");
        Assert.Equal("minmax(0, 1fr)", ShippedLookTests.Value(editor, "grid-template-columns"));
        Assert.Equal("auto", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-html-editor__preview"), "overflow-x"));
    }

    [Theory]
    [InlineData(".lyra-checkbox-nullable")]
    [InlineData(".lyra-switch")]
    public void ButtonChoices_StartTheirLabelAtTheBox(string selector)
    {
        Assert.Equal("start", ShippedLookTests.Value(ShippedLookTests.Body(selector), "text-align"));
    }

    [Theory]
    [InlineData(".lyra-checkbox-nullable")]
    [InlineData(".lyra-switch")]
    public void ButtonChoices_GiveTheirPaddingBack_SoTheirBoxStartsWithTheTwoStateCheckBox(string selector)
    {
        // The padding keeps the focus ring off the box; a negative inline margin of the same length
        // puts the box where a two-state check box stacked with it starts.
        var body = ShippedLookTests.Body(selector);
        Assert.Equal("var(--lyra-space-xs)", ShippedLookTests.Value(body, "padding"));
        Assert.Equal("calc(-1 * var(--lyra-space-xs))", ShippedLookTests.Value(body, "margin-inline"));
    }
}
