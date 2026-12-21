using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class StackTests : LyraBunitContext
{
    [Fact]
    public void Scroll_WrapsTheRowBetweenTwoHiddenChevronsThatTheOverflowScriptOwns()
    {
        var stack = Render<LyraStack>(parameters => parameters
            .Add(component => component.Orientation, LyraOrientation.Horizontal)
            .Add(component => component.Overflow, LyraStackOverflow.Scroll)
            .Add(component => component.Class, "host")
            .AddUnmatched("role", "group")
            .AddChildContent("<button>Un</button><button>Deux</button>"));

        // The host's class and attributes stay on the outer element, the stack classes on the row.
        var wrapper = stack.Find(".lyra-stack-scroll");
        Assert.Contains("host", wrapper.ClassList);
        Assert.Equal("group", wrapper.GetAttribute("role"));
        var row = wrapper.QuerySelector(":scope > .lyra-stack-scroll__viewport")!;
        Assert.Contains("lyra-stack--overflow-scroll", row.ClassList);
        Assert.Equal(2, row.QuerySelectorAll("button").Length);

        // The chevrons are decorative mouse affordances: hidden until the script sees an overflow,
        // out of the tab order and of the accessibility tree.
        var chevrons = wrapper.QuerySelectorAll(":scope > .lyra-stack-scroll__button");
        Assert.Equal(2, chevrons.Length);
        Assert.All(chevrons, chevron =>
        {
            Assert.True(chevron.HasAttribute("hidden"));
            Assert.Equal("-1", chevron.GetAttribute("tabindex"));
            Assert.Equal("true", chevron.GetAttribute("aria-hidden"));
        });
        JSInterop.VerifyInvoke("configureScrollOverflow");
        Assert.DoesNotContain("style=", stack.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Scroll_ReleasesTheOverflowScriptWhenDisposed()
    {
        Render<LyraStack>(parameters => parameters
            .Add(component => component.Orientation, LyraOrientation.Horizontal)
            .Add(component => component.Overflow, LyraStackOverflow.Scroll)
            .AddChildContent("<button>Un</button>"));

        await DisposeComponentsAsync();

        // The observers and listeners live in the browser: without this call they would outlive the row.
        JSInterop.VerifyInvoke("disposeScrollOverflow");
    }

    [Theory]
    [InlineData(LyraStackOverflow.None)]
    [InlineData(LyraStackOverflow.Collapse)]
    public void OtherModes_KeepASingleElementAndNoScript(LyraStackOverflow overflow)
    {
        var stack = Render<LyraStack>(parameters => parameters
            .Add(component => component.Orientation, LyraOrientation.Horizontal)
            .Add(component => component.Overflow, overflow)
            .AddChildContent("Contenu"));

        Assert.Empty(stack.FindAll(".lyra-stack-scroll"));
        Assert.Single(stack.FindAll(".lyra-stack"));
        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void Wrap_LetsTheItemsFlowOntoFurtherLines_UnlessAnOverflowModeKeepsThemOnOne()
    {
        var plain = Render<LyraStack>(parameters => parameters
            .Add(component => component.Orientation, LyraOrientation.Horizontal)
            .AddChildContent("Contenu"));
        var wrapping = Render<LyraStack>(parameters => parameters
            .Add(component => component.Orientation, LyraOrientation.Horizontal)
            .Add(component => component.Wrap, true)
            .AddChildContent("Contenu"));
        var collapsing = Render<LyraStack>(parameters => parameters
            .Add(component => component.Orientation, LyraOrientation.Horizontal)
            .Add(component => component.Wrap, true)
            .Add(component => component.Overflow, LyraStackOverflow.Collapse)
            .AddChildContent("Contenu"));

        Assert.DoesNotContain("lyra-stack--wrap", plain.Find(".lyra-stack").ClassList);
        Assert.Contains("lyra-stack--wrap", wrapping.Find(".lyra-stack").ClassList);
        Assert.DoesNotContain("lyra-stack--wrap", collapsing.Find(".lyra-stack").ClassList);

        var css = StylesheetSource.Read();
        Assert.Contains(".lyra-stack--wrap { flex-wrap: wrap; }", css, StringComparison.Ordinal);
    }
}
