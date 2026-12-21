using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class FoundationComponentTests : LyraBunitContext
{
    [Theory]
    [InlineData(nameof(LyraText))]
    [InlineData(nameof(LyraHeading))]
    [InlineData(nameof(LyraIcon))]
    [InlineData(nameof(LyraBadge))]
    [InlineData(nameof(LyraLink))]
    [InlineData(nameof(LyraImage))]
    [InlineData(nameof(LyraSkeleton))]
    [InlineData(nameof(LyraRow))]
    [InlineData(nameof(LyraColumn))]
    [InlineData(nameof(LyraLayout))]
    [InlineData(nameof(LyraMain))]
    [InlineData(nameof(LyraHeader))]
    [InlineData(nameof(LyraFieldset))]
    [InlineData(nameof(LyraProgressBar))]
    public void FoundationComponent_RendersWithoutInlineStyle(string componentName) =>
        AssertMarkupHasNoInlineStyle(RenderFoundation(componentName));

    [Fact]
    public void Text_RendersRequestedParagraphElement()
    {
        var component = Render<LyraText>(parameters => parameters
            .Add(item => item.Element, LyraTextElement.Paragraph)
            .AddChildContent("Paragraph"));

        Assert.Equal("Paragraph", component.Find("p").TextContent);
    }

    [Theory]
    [InlineData(LyraTextElement.Title, "strong", true)]
    [InlineData(LyraTextElement.Caption, "small", true)]
    [InlineData(LyraTextElement.Strong, "strong", false)]
    [InlineData(LyraTextElement.Small, "small", false)]
    public void Text_TitleAndCaption_AreBlocks_SoTheirSpacingUtilitiesApply(LyraTextElement element, string tag, bool block)
    {
        var component = Render<LyraText>(parameters => parameters
            .Add(item => item.Element, element)
            .AddUnmatched("class", "lyra-u-mb-sm")
            .AddChildContent("Dossiers"));

        var text = component.Find(tag);
        Assert.Equal(block, text.ClassList.Contains("lyra-text--block"));
        Assert.Contains("lyra-u-mb-sm", text.ClassList);
        Assert.Contains("display: block", ShippedLookTests.Body(".lyra-text--block"), StringComparison.Ordinal);
    }

    [Fact]
    public void Heading_RendersRequestedLevel()
    {
        var component = Render<LyraHeading>(parameters => parameters
            .Add(item => item.Level, LyraHeadingLevel.H3)
            .AddChildContent("Section"));

        Assert.Equal("Section", component.Find("h3").TextContent);
    }

    [Fact]
    public void Icon_ExposesAccessibleImageSemantics()
    {
        var component = Render<LyraIcon>(parameters => parameters
            .Add(item => item.Name, LyraIconName.Info)
            .Add(item => item.Label, "Information"));

        Assert.Equal("img", component.Find("svg").GetAttribute("role"));
        Assert.Equal("Information", component.Find("svg").GetAttribute("aria-label"));
    }

    [Fact]
    public void Link_NewTabAddsSafeRelationship()
    {
        var component = Render<LyraLink>(parameters => parameters
            .Add(item => item.Href, "https://example.test")
            .Add(item => item.NewTab, true)
            .AddChildContent("External"));

        Assert.Equal("_blank", component.Find("a").GetAttribute("target"));
        Assert.Equal("noopener noreferrer", component.Find("a").GetAttribute("rel"));
    }

    [Fact]
    public void Link_NewTabShowsTheExternalIcon()
    {
        var external = Render<LyraLink>(parameters => parameters
            .Add(item => item.Href, "https://example.test")
            .Add(item => item.NewTab, true)
            .AddChildContent("External"));
        Assert.Single(external.FindAll("a > .lyra-link__external"));
        Assert.Single(external.FindAll("a > .lyra-visually-hidden"));

        var sameTab = Render<LyraLink>(parameters => parameters
            .Add(item => item.Href, "/local")
            .AddChildContent("Local"));
        Assert.Empty(sameTab.FindAll(".lyra-link__external"));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("vbscript:msgbox(1)")]
    public void Link_RejectsActiveUriSchemes(string href)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            Render<LyraLink>(parameters => parameters
                .Add(component => component.Href, href)
                .AddChildContent("Unsafe")));

        Assert.Contains("URI scheme", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/relative")]
    [InlineData("https://example.test/path")]
    [InlineData("mailto:test@example.test")]
    [InlineData("tel:+32000000000")]
    public void Link_AllowsSupportedUris(string href)
    {
        var link = Render<LyraLink>(parameters => parameters
            .Add(component => component.Href, href)
            .AddChildContent("Safe"));

        Assert.Equal(href, link.Find("a").GetAttribute("href"));
    }

    [Fact]
    public void Row_RendersGapAndWrapClasses()
    {
        var component = Render<LyraRow>(parameters => parameters
            .Add(item => item.Gap, LyraSpacing.Large)
            .Add(item => item.Wrap, true)
            .AddChildContent("Row"));

        Assert.Contains("lyra-row--gap-lg", component.Find("div").ClassList);
        Assert.Contains("lyra-row--wrap", component.Find("div").ClassList);
    }

    [Theory]
    [InlineData(LyraSpacing.None, "none", null)]
    [InlineData(LyraSpacing.XSmall, "xs", "--lyra-space-xs")]
    [InlineData(LyraSpacing.Small, "sm", "--lyra-space-sm")]
    [InlineData(LyraSpacing.Medium, "md", "--lyra-space-md")]
    [InlineData(LyraSpacing.Large, "lg", "--lyra-space-lg")]
    [InlineData(LyraSpacing.ExtraLarge, "xl", "--lyra-space-xl")]
    public void StackAndRow_GapClass_IsNamedAfterItsSpacingToken(LyraSpacing gap, string suffix, string? token)
    {
        var stylesheet = StylesheetSource.Read();
        var stack = Render<LyraStack>(parameters => parameters.Add(item => item.Gap, gap).AddChildContent("Stack"));
        var row = Render<LyraRow>(parameters => parameters.Add(item => item.Gap, gap).AddChildContent("Row"));

        foreach (var (element, block) in new[] { (stack.Find("div"), "lyra-stack"), (row.Find("div"), "lyra-row") })
        {
            var modifier = $"{block}--gap-{suffix}";
            Assert.Contains(modifier, element.ClassList);
            var rule = Regex.Match(stylesheet, $@"\.{Regex.Escape(modifier)}\s*\{{([^}}]*)\}}");
            Assert.True(rule.Success, $".{modifier} has no rule in the stylesheet.");
            if (token is not null)
            {
                Assert.Contains($"var({token})", rule.Groups[1].Value, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void Column_RendersResponsiveSpans()
    {
        var component = Render<LyraColumn>(parameters => parameters
            .Add(item => item.Span, 12)
            .Add(item => item.MediumSpan, 6)
            .AddChildContent("Column"));

        Assert.Contains("lyra-column--span-12", component.Find("div").ClassList);
        Assert.Contains("lyra-column--md-6", component.Find("div").ClassList);
    }

    [Fact]
    public void Main_IsProgrammaticallyFocusable()
    {
        var component = Render<LyraMain>(parameters => parameters
            .Add(item => item.Id, "content")
            .AddChildContent("Main"));

        Assert.Equal("-1", component.Find("main").GetAttribute("tabindex"));
    }

    [Fact]
    public void Main_ByDefault_RendersTheLandmarkAloneWithTheFullContentWidth()
    {
        var component = Render<LyraMain>(parameters => parameters.AddChildContent("Main"));

        var main = component.Find("main");
        Assert.Equal("lyra-main", main.ClassName);
        Assert.Empty(component.FindAll(".lyra-main-scroll"));
    }

    [Theory]
    [InlineData(LyraLayoutWidth.Wide, "lyra-main--wide")]
    [InlineData(LyraLayoutWidth.Content, "lyra-main--content")]
    public void Main_ContentWidth_CentresTheContentOnly(LyraLayoutWidth width, string expected)
    {
        var component = Render<LyraMain>(parameters => parameters
            .Add(item => item.ContentWidth, width)
            .AddChildContent("Main"));

        Assert.Contains(expected, component.Find("main").ClassList);
    }

    [Fact]
    public void Main_Scrollable_WrapsTheLandmarkInAFrameAndKeepsItsAttributesOnTheLandmark()
    {
        var component = Render<LyraMain>(parameters => parameters
            .Add(item => item.Id, "content")
            .Add(item => item.Scrollable, true)
            .Add(item => item.ContentWidth, LyraLayoutWidth.Content)
            .Add(item => item.Class, "host-page")
            .AddChildContent("<p>Texte</p>"));

        var frame = component.Find("div.lyra-main-scroll");
        var main = frame.QuerySelector(":scope > main")!;
        Assert.Equal("content", main.Id);
        Assert.Equal("-1", main.GetAttribute("tabindex"));
        Assert.Equal(["lyra-main", "lyra-main--scrollable", "lyra-main--content", "host-page"], main.ClassList);
        Assert.NotNull(main.QuerySelector("p"));
        Assert.False(frame.HasAttribute("id"));
    }

    [Fact]
    public void Header_RendersStickyClass()
    {
        var component = Render<LyraHeader>(parameters => parameters
            .Add(item => item.Sticky, true)
            .AddChildContent("Header"));

        Assert.Contains("lyra-header--sticky", component.Find("header").ClassList);
    }

    [Fact]
    public void Skeleton_ExposesLoadingStatusAndLineCount()
    {
        var component = Render<LyraSkeleton>(parameters => parameters
            .Add(item => item.LineCount, 3)
            .Add(item => item.Label, "Loading content"));

        Assert.Equal("status", component.Find("div").GetAttribute("role"));
        Assert.Equal(3, component.FindAll(".lyra-skeleton__item").Count);
    }

    [Fact]
    public void Fieldset_RendersLegend()
    {
        var component = Render<LyraFieldset>(parameters => parameters
            .Add(item => item.Legend, Content("Contact"))
            .AddChildContent("Fields"));

        Assert.Equal("Contact", component.Find("legend").TextContent);
    }

    [Fact]
    public void Fieldset_FoldsAwayWhenCollapsible()
    {
        var component = Render<LyraFieldset>(parameters => parameters
            .Add(item => item.Legend, Content("Advanced"))
            .Add(item => item.Collapsible, true)
            .Add(item => item.Expanded, false)
            .AddChildContent("Fields"));

        // The native disclosure, not a legend: the group has to be openable by keyboard with no
        // script, which is what summary inside details gives.
        Assert.Empty(component.FindAll("legend"));
        Assert.Equal("Advanced", component.Find("summary").TextContent);
        Assert.False(component.Find("details").HasAttribute("open"));

        var open = Render<LyraFieldset>(parameters => parameters
            .Add(item => item.Legend, Content("Advanced"))
            .Add(item => item.Collapsible, true)
            .AddChildContent("Fields"));
        Assert.True(open.Find("details").HasAttribute("open"));
    }

    [Fact]
    public void LinearProgress_ExposesValueAndBucketClass()
    {
        var component = Render<LyraProgressBar>(parameters => parameters
            .Add(item => item.Value, 42d)
            .Add(item => item.Label, "Upload")
            .Add(item => item.ShowValue, true));

        Assert.Equal("42", component.Find("[role=progressbar]").GetAttribute("aria-valuenow"));
        Assert.Contains("lyra-progress__indicator--40", component.Find(".lyra-progress__indicator").ClassList);
    }

    [Fact]
    public void CircularProgress_RendersDashArray()
    {
        var component = Render<LyraProgressBar>(parameters => parameters
            .Add(item => item.Value, 75d)
            .Add(item => item.Label, "Completion")
            .Add(item => item.Shape, LyraProgressShape.Circular));

        Assert.Equal("75 100", component.Find(".lyra-progress__circle-value").GetAttribute("stroke-dasharray"));
    }

    [Fact]
    public void Column_RejectsSpanAboveTwelve() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraColumn>(parameters => parameters
            .Add(component => component.Span, 13)
            .AddChildContent("Invalid")));

    [Fact]
    public void Progress_RejectsANonPositiveMaximum() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraProgressBar>(parameters => parameters
            .Add(component => component.Maximum, 0d)));

    private string RenderFoundation(string componentName) =>
        RenderFoundationContent(componentName)
        ?? RenderFoundationLayout(componentName)
        ?? throw new ArgumentOutOfRangeException(nameof(componentName), componentName, null);

    // The text, media and status foundations, or null for a name this family does not render.
    private string? RenderFoundationContent(string componentName) => componentName switch
    {
        nameof(LyraText) => Render<LyraText>(parameters => parameters.AddChildContent("Text")).Markup,
        nameof(LyraHeading) => Render<LyraHeading>(parameters => parameters.AddChildContent("Heading")).Markup,
        nameof(LyraIcon) => Render<LyraIcon>().Markup,
        nameof(LyraBadge) => Render<LyraBadge>(parameters => parameters.AddChildContent("Badge")).Markup,
        nameof(LyraLink) => Render<LyraLink>(parameters => parameters.Add(item => item.Href, "/target").AddChildContent("Link")).Markup,
        nameof(LyraImage) => Render<LyraImage>(parameters => parameters.Add(item => item.Source, "/image.png").Add(item => item.Alt, "Description")).Markup,
        nameof(LyraSkeleton) => Render<LyraSkeleton>().Markup,
        nameof(LyraProgressBar) => Render<LyraProgressBar>().Markup,
        _ => null
    };

    // The layout and grouping foundations, or null for a name this family does not render.
    private string? RenderFoundationLayout(string componentName) => componentName switch
    {
        nameof(LyraRow) => Render<LyraRow>(parameters => parameters.AddChildContent("Row")).Markup,
        nameof(LyraColumn) => Render<LyraColumn>(parameters => parameters.AddChildContent("Column")).Markup,
        nameof(LyraLayout) => Render<LyraLayout>(parameters => parameters.AddChildContent("Layout")).Markup,
        nameof(LyraMain) => Render<LyraMain>(parameters => parameters.AddChildContent("Main")).Markup,
        nameof(LyraHeader) => Render<LyraHeader>(parameters => parameters.AddChildContent("Header")).Markup,
        nameof(LyraFieldset) => Render<LyraFieldset>(parameters => parameters.Add(item => item.Legend, Content("Legend")).AddChildContent("Fields")).Markup,
        _ => null
    };

    private static RenderFragment Content(string value) => builder => builder.AddContent(0, value);

    private static void AssertMarkupHasNoInlineStyle(string markup) =>
        Assert.False(markup.Contains("style=", StringComparison.OrdinalIgnoreCase), markup);
}
