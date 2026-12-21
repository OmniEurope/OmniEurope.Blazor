using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The <c>Icon</c> of <see cref="LyraBadge"/> and <see cref="LyraSplitButton"/> is a fragment, like on the
/// other components: the container sizes an icon that has no size of its own through
/// <c>--lyra-icon-size</c>, and a <see cref="LyraIcon.Size"/> (or a class of the consumer) wins.
/// </summary>
public sealed class IconContainerSizingTests : LyraBunitContext
{
    [Fact]
    public void AnIconWithoutSize_ReadsTheContainerSizeAtNoSpecificity()
    {
        var rule = Assert.Single(ShippedLookTests.Rules(), rule => rule.Selector == ":where(.lyra-icon)");
        Assert.Equal("var(--lyra-icon-size, 1.25rem)", ShippedLookTests.Value(rule.Body, "height"));
        Assert.Equal("var(--lyra-icon-size, 1.25rem)", ShippedLookTests.Value(rule.Body, "width"));
    }

    [Theory]
    [InlineData(".lyra-badge", "1em")]
    [InlineData(".lyra-split-button--small > .lyra-split-button__main", "1rem")]
    [InlineData(".lyra-button--small", "1rem")]
    public void Containers_HandTheirIconSizeDown_InsteadOfSizingTheIcon(string container, string size)
    {
        var declared = ShippedLookTests.Rules()
            .Where(rule => rule.Selector == container && rule.Body.Contains("--lyra-icon-size", StringComparison.Ordinal))
            .Select(rule => ShippedLookTests.Value(rule.Body, "--lyra-icon-size"));
        Assert.Equal([size], declared);

        // A rule that sized the icon itself from the container would beat the icon's own Size class.
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.StartsWith(container + " .lyra-icon", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(".lyra-icon--small", "1rem")]
    [InlineData(".lyra-icon--medium", "1.25rem")]
    [InlineData(".lyra-icon--large", "1.5rem")]
    public void AnExplicitSize_IsAFixedLength(string sizeClass, string length)
    {
        var body = ShippedLookTests.Body(sizeClass);
        Assert.Equal(length, ShippedLookTests.Value(body, "height"));
        Assert.Equal(length, ShippedLookTests.Value(body, "width"));
    }

    [Fact]
    public void Icon_WithoutSize_RendersNoSizeClass_AndWithSize_RendersIt()
    {
        var automatic = Render<LyraIcon>(parameters => parameters.Add(component => component.Name, LyraIconName.Check));
        var fixedSize = Render<LyraIcon>(parameters => parameters
            .Add(component => component.Name, LyraIconName.Check)
            .Add(component => component.Size, LyraControlSize.Medium));

        Assert.Equal(["lyra-icon"], automatic.Find("svg").ClassList);
        Assert.Equal(["lyra-icon", "lyra-icon--medium"], fixedSize.Find("svg").ClassList);
    }

    [Fact]
    public void Badge_DrawsItsIconFragmentBeforeTheText()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .AddChildContent("Publié")
            .Add(component => component.Icon, Icon(LyraIconName.Check, size: null)));

        var root = badge.Find(".lyra-badge");
        Assert.Equal("svg", root.FirstElementChild?.LocalName);
        Assert.Equal(["lyra-icon"], root.FirstElementChild!.ClassList);
        Assert.Equal("Publié", root.TextContent.Trim());
        Assert.DoesNotContain("lyra-badge--icon", root.ClassList);
        Assert.Contains("lyra-badge--leading-icon", root.ClassList);
    }

    [Fact]
    public void Badge_WithALeadingIcon_GivesTheGlyphMarginBackOnItsStartPadding()
    {
        // The shipped glyphs are drawn 24/256 inside their box: the start padding takes that much off so
        // the ink sits as far from the start edge as the text ends from the other one (client application acceptance review R-42).
        var body = ShippedLookTests.Body(".lyra-badge--leading-icon");
        Assert.Equal("calc(0.5rem - 0.09375 * var(--lyra-icon-size))", ShippedLookTests.Value(body, "padding-inline-start"));

        var textOnly = Render<LyraBadge>(parameters => parameters.AddChildContent("Annulé"));
        var iconOnly = Render<LyraBadge>(parameters => parameters.Add(component => component.Icon, Icon(LyraIconName.Check, size: null)));
        Assert.DoesNotContain("lyra-badge--leading-icon", textOnly.Find(".lyra-badge").ClassList);
        Assert.DoesNotContain("lyra-badge--leading-icon", iconOnly.Find(".lyra-badge").ClassList);
    }

    [Fact]
    public void Badge_WithOnlyAnIcon_IsTheSquareIconBadge_AndKeepsAnExplicitSize()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Icon, Icon(LyraIconName.Check, LyraControlSize.Large)));

        var root = badge.Find(".lyra-badge");
        Assert.Contains("lyra-badge--icon", root.ClassList);
        Assert.Contains("lyra-icon--large", root.QuerySelector("svg")!.ClassList);
    }

    private static RenderFragment Icon(LyraIconName name, LyraControlSize? size) => builder =>
    {
        builder.OpenComponent<LyraIcon>(0);
        builder.AddComponentParameter(1, nameof(LyraIcon.Name), name);
        if (size is { } value)
        {
            builder.AddComponentParameter(2, nameof(LyraIcon.Size), value);
        }

        builder.CloseComponent();
    };
}
