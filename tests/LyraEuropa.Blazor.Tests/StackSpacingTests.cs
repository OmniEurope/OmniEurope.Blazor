using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The request of a client application of 2026-10-26: in an LyraStack, a heading stood 8px farther from the
/// next block than the gap, a paragraph of LyraText 14px (the browser's margin) and a tab panel 16px from its
/// strip, where every other block stands at the gap (12px). The gaps measured in a browser are the scripts
/// probe's (requests); here, the markup the stylesheet rules name and the rules themselves.
/// </summary>
public sealed class StackSpacingTests : LyraBunitContext
{
    [Fact]
    public void AHeadingAndAParagraph_AreDirectChildrenOfTheStack()
    {
        var stack = Render<LyraStack>(parameters => parameters
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraHeading>(0);
                builder.AddComponentParameter(1, nameof(LyraHeading.Level), LyraHeadingLevel.H5);
                builder.AddComponentParameter(2, nameof(LyraHeading.ChildContent), (RenderFragment)(inner => inner.AddContent(0, "Services")));
                builder.CloseComponent();
                builder.OpenComponent<LyraText>(3);
                builder.AddComponentParameter(4, nameof(LyraText.Element), LyraTextElement.Paragraph);
                builder.AddComponentParameter(5, nameof(LyraText.ChildContent), (RenderFragment)(inner => inner.AddContent(0, "Ports")));
                builder.CloseComponent();
            })));

        Assert.Equal("H5", stack.Find(".lyra-stack > .lyra-heading").TagName);
        Assert.Equal("P", stack.Find(".lyra-stack > .lyra-text").TagName);
    }

    [Fact]
    public void AStackOrARow_SpacesTheHeadingsAndParagraphsByItsGapAlone()
    {
        var styles = StylesheetSource.Read();

        Assert.Contains(":is(.lyra-stack, .lyra-row) > :is(.lyra-heading, .lyra-heading-row, .lyra-text) { margin-block: 0; }", styles, StringComparison.Ordinal);
    }

    [Fact]
    public void ATabPanel_StandsFromItsStripByThePageGap_AndAddsNothingBelow()
    {
        var styles = StylesheetSource.Read();

        Assert.Matches(@"\.lyra-tabs__panel \{[^}]*padding: var\(--lyra-space-md\) 0 0;", styles);
        Assert.Contains(".lyra-stack--gap-md { gap: var(--lyra-space-md); }", styles, StringComparison.Ordinal);
    }
}
