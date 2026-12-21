using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class ComponentCspTests : LyraBunitContext
{
    [Fact]
    public void PilotComponents_RenderWithoutInlineStyles()
    {
        var button = Render<LyraButton>(parameters => parameters.AddChildContent("Enregistrer"));
        var card = Render<LyraCard>(parameters => parameters.AddChildContent("Contenu"));
        var stack = Render<LyraStack>(parameters => parameters.AddChildContent("Contenu"));
        var alert = Render<LyraAlert>(parameters => parameters.AddChildContent("Information"));

        AssertMarkupHasNoInlineStyle(button.Markup);
        AssertMarkupHasNoInlineStyle(card.Markup);
        AssertMarkupHasNoInlineStyle(stack.Markup);
        AssertMarkupHasNoInlineStyle(alert.Markup);
    }

    [Fact]
    public void AdditionalStyleAttribute_IsRejected()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            Render<LyraCard>(parameters => parameters
                .AddChildContent("Contenu")
                .AddUnmatched("style", "color: red")));

        Assert.Contains("Inline style attributes are forbidden", exception.Message);
    }

    [Fact]
    public void StringEventHandlerAttribute_IsRejected()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            Render<LyraButton>(parameters => parameters
                .AddChildContent("Action")
                .AddUnmatched("onmouseover", "alert(1)")));

        Assert.Contains("Inline event handler", exception.Message);
    }

    [Theory]
    [InlineData("onmouseover", 42)]
    [InlineData("onfocus", true)]
    public void NonStringEventHandlerAttributes_AreRejected(string name, object value)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            Render<LyraButton>(parameters => parameters
                .AddChildContent("Action")
                .AddUnmatched(name, value)));

        Assert.Contains("Inline event handler", exception.Message);
    }

    [Fact]
    public void MarkupStringEventHandlerAttribute_IsRejected()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            Render<LyraButton>(parameters => parameters
                .AddChildContent("Action")
                .AddUnmatched("onfocus", new MarkupString("alert(1)"))));

        Assert.Contains("Inline event handler", exception.Message);
    }

    private static void AssertMarkupHasNoInlineStyle(string markup) =>
        Assert.False(markup.Contains("style=", StringComparison.OrdinalIgnoreCase), markup);
}
