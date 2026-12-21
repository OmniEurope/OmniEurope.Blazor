using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A client application's acceptance review: a badge that is never narrower than it is tall (R-5), a badge
/// told from a button (R-3) and a count that opens what it counts, without an <see cref="LyraButton"/>
/// wrapped around an <see cref="LyraBadge"/> (R-67). The markup, the callback, the refusals and the shipped
/// rules are proved here; the measured sizes, the hover and the focus ring are proved in a real browser.
/// </summary>
public sealed class ClickableBadgeTests : LyraBunitContext
{
    [Fact]
    public void AStaticBadge_StaysASpan_WithoutActionClassOrLabel()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Label, "ignored")
            .AddChildContent("Quota"));

        var root = badge.Find(".lyra-badge");
        Assert.Equal("SPAN", root.TagName);
        Assert.DoesNotContain("lyra-badge--action", root.ClassList);
        Assert.Null(root.GetAttribute("aria-label"));
        Assert.Null(root.GetAttribute("type"));
        Assert.Null(root.GetAttribute("href"));
    }

    [Fact]
    public void ABadge_WithOnClick_IsOneButton_AndClicksTheCallback()
    {
        var clicks = 0;
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Tone, LyraTone.Accent)
            .Add(component => component.OnClick, () => clicks++)
            .AddChildContent("2"));

        var root = badge.Find(".lyra-badge");
        Assert.Equal("BUTTON", root.TagName);
        Assert.Equal("button", root.GetAttribute("type"));
        Assert.Contains("lyra-badge--action", root.ClassList);
        Assert.Contains("lyra-badge--accent", root.ClassList);
        Assert.Null(root.GetAttribute("href"));
        Assert.Null(root.GetAttribute("style"));

        root.Click();
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void ABadge_WithHref_IsOneLink_AndLabelNamesIt()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Href, "/users")
            .Add(component => component.Label, "Used by 2 users")
            .AddChildContent("2"));

        var root = badge.Find(".lyra-badge");
        Assert.Equal("A", root.TagName);
        Assert.Equal("/users", root.GetAttribute("href"));
        Assert.Equal("Used by 2 users", root.GetAttribute("aria-label"));
        Assert.Contains("lyra-badge--action", root.ClassList);
    }

    [Fact]
    public void AClickableBadge_NamedByLabel_OverTheHostsOwnAttribute_AndKeepsTheHostsWhenNone()
    {
        var named = Render<LyraBadge>(parameters => parameters
            .Add(component => component.OnClick, () => { })
            .Add(component => component.Label, "Open the list")
            .AddUnmatched("aria-label", "host")
            .AddChildContent("2"));
        Assert.Equal("Open the list", named.Find(".lyra-badge").GetAttribute("aria-label"));

        var hosted = Render<LyraBadge>(parameters => parameters
            .Add(component => component.OnClick, () => { })
            .AddUnmatched("aria-label", "host")
            .AddChildContent("2"));
        Assert.Equal("host", hosted.Find(".lyra-badge").GetAttribute("aria-label"));
    }

    [Fact]
    public void ABadge_WithoutLabel_IsNamedByItsContent()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.OnClick, () => { })
            .AddChildContent("2"));

        Assert.Null(badge.Find(".lyra-badge").GetAttribute("aria-label"));
    }

    [Fact]
    public void ABadge_WithBothHrefAndOnClick_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => Render<LyraBadge>(parameters => parameters
            .Add(component => component.Href, "/a")
            .Add(component => component.OnClick, () => { })
            .AddChildContent("x")));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,x")]
    [InlineData("/a\nb")]
    [InlineData("//evil.example")]
    public void ABadge_RefusesAnUnsafeHref(string href)
    {
        Assert.Throws<InvalidOperationException>(() => Render<LyraBadge>(parameters => parameters
            .Add(component => component.Href, href)
            .AddChildContent("x")));
    }

    [Fact]
    public void ABlankHref_LeavesTheBadgeASpan()
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Href, " ")
            .AddChildContent("x"));

        Assert.Equal("SPAN", badge.Find(".lyra-badge").TagName);
    }

    [Fact]
    public void ABadge_IsNeverNarrowerThanItIsTall_AndTheWidthStepsComeAfterTheFloor()
    {
        var css = ShippedLookTests.Css;
        var floor = css.IndexOf(".lyra-badge { min-inline-size: max(var(--lyra-badge-height)", StringComparison.Ordinal);
        var step = css.IndexOf(".lyra-badge--width-small { min-inline-size:", StringComparison.Ordinal);
        Assert.True(floor >= 0, "The badge has no width floor tied to its height.");
        Assert.True(step > floor, "A Width step must come after the floor, so that it raises it and never lowers it.");
        Assert.Equal("var(--lyra-badge-height)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-badge"), "min-height"));
        Assert.Equal("var(--lyra-badge-height)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-badge"), "min-width"));
    }

    [Fact]
    public void AClickableBadge_HasAFocusRing_AndAHoverThatIsNotAButtonsFillChange()
    {
        var css = ShippedLookTests.Css;
        Assert.Contains(".lyra-badge--action:focus-visible { box-shadow: var(--lyra-focus-ring);", css, StringComparison.Ordinal);
        var hover = ShippedLookTests.Body(".lyra-badge.lyra-badge--action:hover");
        Assert.Contains("text-decoration: underline", hover, StringComparison.Ordinal);
        Assert.DoesNotContain("transform", hover, StringComparison.Ordinal);
        Assert.DoesNotContain("box-shadow", hover, StringComparison.Ordinal);
    }
}
