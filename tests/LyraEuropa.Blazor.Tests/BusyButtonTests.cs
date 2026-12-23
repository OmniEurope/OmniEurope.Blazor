using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components.Web;

namespace LyraEuropa.Blazor.Tests;

public sealed class BusyButtonTests : LyraBunitContext
{
    [Fact]
    public void Button_KeepsItsRestingContentAndOnlyGainsTheVeilWhenBusy()
    {
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.Busy, false)
            .AddChildContent("<span class=\"icon\"></span>Save"));
        var resting = button.Find("button");
        var restingContent = resting.InnerHtml;
        Assert.DoesNotContain("lyra-busy", resting.ClassName, StringComparison.Ordinal);
        Assert.False(resting.HasAttribute("aria-busy"));

        button.Render(parameters => parameters.Add(component => component.Busy, true));
        var busy = button.Find("button");

        Assert.Equal(restingContent, busy.InnerHtml);
        Assert.Contains("lyra-busy", busy.ClassName, StringComparison.Ordinal);
        Assert.Equal("true", busy.GetAttribute("aria-busy"));
        Assert.False(busy.HasAttribute("disabled"));
        Assert.Empty(button.FindAll("[class*='busy'] [class*='busy']"));
    }

    [Fact]
    public void TheVeil_OverhangsOnlyTheBorderOfAButton_NeverAContainer()
    {
        // R1-19: past the padding box by one pixel on every side, the veil of a scrolling container is
        // scrollable overflow (both scrollbars on a short scroller, a scrollbar on the page for a box as
        // tall as it). The outset is the border of a button and nothing else.
        var veil = ShippedLookTests.Body(".lyra-busy::after,\n.btn-busy::after");
        Assert.Equal("calc(-1 * var(--lyra-busy-veil-outset, 0px))", ShippedLookTests.Value(veil, "inset"));

        // Only the button selectors set the outset: a bare .lyra-busy (a container) never does.
        var outsetRules = ShippedLookTests.Rules().Where(rule => rule.Body.Contains("--lyra-busy-veil-outset:", StringComparison.Ordinal)).ToArray();
        var rule = Assert.Single(outsetRules);
        Assert.StartsWith(":is(.lyra-button, .lyra-toggle-button, .lyra-split-button__main, .lyra-split-button__toggle).lyra-busy", rule.Selector, StringComparison.Ordinal);
        Assert.Equal("var(--lyra-button-border-width, 1px)", ShippedLookTests.Value(rule.Body, "--lyra-busy-veil-outset"));
    }

    [Fact]
    public void Button_IgnoresClicksAndCancelsTheDefaultActionOnlyWhileBusy()
    {
        var clicks = 0;
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.Busy, true)
            .Add(component => component.ButtonType, LyraButtonType.Submit)
            .Add(component => component.OnClick, (MouseEventArgs _) => clicks++)
            .AddChildContent("Send"));

        button.Find("button").Click();
        Assert.Equal(0, clicks);
        Assert.True(button.Find("button").HasAttribute("blazor:onclick:preventDefault"));

        button.Render(parameters => parameters.Add(component => component.Busy, false));
        button.Find("button").Click();
        Assert.Equal(1, clicks);
        Assert.False(button.Find("button").HasAttribute("blazor:onclick:preventDefault"));
    }

    [Fact]
    public void Button_DisabledStillDisablesIndependentlyOfBusy()
    {
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.Disabled, true)
            .AddChildContent("Save"));

        Assert.True(button.Find("button").HasAttribute("disabled"));
        Assert.DoesNotContain("lyra-busy", button.Find("button").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void SplitButton_VeilsBothHalvesAndKeepsItsMenuClosedWhileBusy()
    {
        var clicks = 0;
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Publish")
            .Add(component => component.Busy, true)
            .Add(component => component.OnClick, () => clicks++)
            .AddChildContent<LyraMenuItem>(item => item.AddChildContent("Draft")));
        var main = split.Find(".lyra-split-button__main");
        var toggle = split.Find(".lyra-split-button__toggle");

        Assert.Contains("lyra-busy", main.ClassName, StringComparison.Ordinal);
        Assert.Contains("lyra-busy", toggle.ClassName, StringComparison.Ordinal);
        Assert.Equal("true", main.GetAttribute("aria-busy"));
        Assert.False(main.HasAttribute("disabled"));
        Assert.False(toggle.HasAttribute("disabled"));

        main.Click();
        toggle.Click();
        split.Find(".lyra-split-button__toggle").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        Assert.Equal(0, clicks);
        Assert.Empty(split.FindAll("[role='menu']"));
        Assert.Equal("false", split.Find(".lyra-split-button__toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void ToggleButton_KeepsItsValueAndGainsTheVeilWhileBusy()
    {
        var changes = 0;
        var toggle = Render<LyraToggleButton>(parameters => parameters
            .Add(component => component.Busy, true)
            .Add(component => component.ValueChanged, (bool _) => changes++)
            .AddChildContent("Pin"));
        var button = toggle.Find("button");

        Assert.Contains("lyra-busy", button.ClassName, StringComparison.Ordinal);
        Assert.Equal("true", button.GetAttribute("aria-busy"));
        Assert.False(button.HasAttribute("disabled"));

        button.Click();
        Assert.Equal(0, changes);
    }
}
