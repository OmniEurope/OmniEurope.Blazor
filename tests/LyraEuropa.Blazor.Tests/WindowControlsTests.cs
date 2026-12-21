using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The caption buttons of a borderless desktop window: drawn only for the callbacks the host wires, named for
/// assistive technology, the middle one offering to restore a maximized window, close marked for its red hover,
/// and the stylesheet making them square and as tall as the header.
/// </summary>
public sealed class WindowControlsTests : LyraBunitContext
{
    [Fact]
    public void WindowControls_DrawOnlyTheWiredButtons_InCaptionOrder()
    {
        var closed = 0;
        var controls = Render<LyraWindowControls>(parameters => parameters
            .Add(component => component.OnMinimize, () => { })
            .Add(component => component.OnMaximizeRestore, () => { })
            .Add(component => component.OnClose, () => closed++));

        var buttons = controls.FindAll(".lyra-window-controls__buttons button");
        Assert.Equal(["Réduire", "Agrandir", "Fermer"], buttons.Select(button => button.GetAttribute("aria-label")));
        Assert.Contains("lyra-window-controls__button--close", buttons[^1].ClassList);

        buttons[^1].Click();
        Assert.Equal(1, closed);
    }

    [Fact]
    public void WindowControls_OfferToRestoreAMaximizedWindow_AndHoldExtraActionsBeforeTheCaption()
    {
        var controls = Render<LyraWindowControls>(parameters => parameters
            .Add(component => component.OnMaximizeRestore, () => { })
            .Add(component => component.Maximized, true)
            .Add(component => component.ActionsContent, (RenderFragment)(builder => builder.AddMarkupContent(0, "<button class=\"theme\">t</button>"))));

        Assert.Equal("Restaurer", controls.Find(".lyra-window-controls__buttons button").GetAttribute("aria-label"));
        Assert.NotNull(controls.Find(".lyra-window-controls__actions .theme"));
        Assert.Equal("group", controls.Find(".lyra-window-controls").GetAttribute("role"));
    }

    [Fact]
    public void WindowControls_HaveTheSystemCaptionWidth_AndTakeTheHeaderHeight()
    {
        // A width taken from the height (aspect-ratio) was unknown when the row was sized: the buttons ran
        // past the header. A fixed width, kept whole, sizes the row from the start.
        var button = ShippedLookTests.Body(".lyra-window-controls__button, .lyra-window-controls__actions .lyra-button");
        Assert.Equal("2.875rem", ShippedLookTests.Value(button, "inline-size"));
        Assert.Equal("none", ShippedLookTests.Value(button, "flex"));
        Assert.DoesNotContain("aspect-ratio", button, StringComparison.Ordinal);
        Assert.Equal("100%", ShippedLookTests.Value(button, "block-size"));
        Assert.Equal("calc(-1 * var(--lyra-window-controls-pad-y))", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-window-controls"), "margin-block"));
    }
}

/// <summary>LyraMain.AutoHideScrollbar: the page scrollbar shows only while the page moves.</summary>
public sealed class MainAutoHideScrollbarTests : LyraBunitContext
{
    private const string InteropPath = LyraModules.Interop;

    [Fact]
    public void AutoHideScrollbar_MarksTheScrollingMain_AndAsksTheScriptToWatchIt()
    {
        var module = JSInterop.SetupModule(InteropPath);
        module.SetupVoid("watchScrolling", _ => true).SetVoidResult();

        var main = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .Add(component => component.AutoHideScrollbar, true)
            .AddChildContent("<p>page</p>"));

        Assert.Contains("lyra-main--scrollbar-autohide", main.Find("main").ClassList);
        main.WaitForAssertion(() => Assert.Equal("lyra-main--scrolling", Assert.Single(module.Invocations["watchScrolling"]).Arguments[1]));
        Assert.Equal("transparent transparent", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-main--scrollbar-autohide"), "scrollbar-color"));
    }

    [Fact]
    public void AutoHideScrollbar_IsOffByDefault()
    {
        var main = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .AddChildContent("<p>page</p>"));

        Assert.DoesNotContain("lyra-main--scrollbar-autohide", main.Find("main").ClassList);
    }
}
