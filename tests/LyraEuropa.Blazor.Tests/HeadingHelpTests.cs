using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The help of a heading: a "?" after the heading, outside it, drawn and behaving as the help of a form field.
/// Without a help text the heading is rendered exactly as before.
/// </summary>
public sealed class HeadingHelpTests : LyraBunitContext
{
    [Fact]
    public void WithoutHelp_TheHeadingIsRenderedAlone_AndThereIsNoMark()
    {
        var heading = Render<LyraHeading>(parameters => parameters
            .Add(component => component.Id, "smtp")
            .Add(component => component.Level, LyraHeadingLevel.H3)
            .AddChildContent("Messagerie"));

        Assert.Equal("H3", heading.Nodes.OfType<AngleSharp.Dom.IElement>().Single().TagName);
        Assert.Empty(heading.FindAll(".lyra-heading-row"));
        Assert.Empty(heading.FindAll(".lyra-tooltip"));
    }

    [Fact]
    public void WithHelp_AFocusableMarkBesideTheHeading_CarriesTheText()
    {
        var heading = Render<LyraHeading>(parameters => parameters
            .Add(component => component.Id, "smtp")
            .Add(component => component.Level, LyraHeadingLevel.H3)
            .Add(component => component.Class, "host-class")
            .Add(component => component.Help, "Serveur qui envoie les notifications.")
            .AddChildContent("Messagerie"));

        var row = heading.Find(".lyra-heading-row");
        var title = row.QuerySelector("h3")!;
        Assert.Equal("smtp", title.GetAttribute("id"));
        Assert.Contains("lyra-heading--h3", title.ClassList);
        Assert.Contains("host-class", title.ClassList);
        // The mark is beside the heading, never inside it: its text is not a part of the heading's name.
        Assert.Equal("Messagerie", title.TextContent.Trim());
        Assert.Null(title.QuerySelector(".lyra-tooltip"));
        var tooltip = row.QuerySelector(".lyra-tooltip.lyra-heading__help")!;
        Assert.Equal("smtp-help", tooltip.GetAttribute("id"));
        var trigger = tooltip.QuerySelector(".lyra-tooltip__trigger")!;
        Assert.Equal("0", trigger.GetAttribute("tabindex"));
        Assert.Equal("smtp-help-content", trigger.GetAttribute("aria-describedby"));
        var mark = trigger.QuerySelector(".lyra-heading__help-mark")!;
        Assert.Equal("img", mark.GetAttribute("role"));
        Assert.Equal("Aide", mark.GetAttribute("aria-label"));
        var content = heading.Find("#smtp-help-content");
        Assert.Equal("tooltip", content.GetAttribute("role"));
        Assert.Equal("Serveur qui envoie les notifications.", content.TextContent);
    }

    [Theory]
    [InlineData(LyraHeadingLevel.H1, "H1")]
    [InlineData(LyraHeadingLevel.H2, "H2")]
    [InlineData(LyraHeadingLevel.H4, "H4")]
    [InlineData(LyraHeadingLevel.H5, "H5")]
    [InlineData(LyraHeadingLevel.H6, "H6")]
    public void WithHelp_EveryLevelKeepsItsElement(LyraHeadingLevel level, string tag)
    {
        var heading = Render<LyraHeading>(parameters => parameters
            .Add(component => component.Level, level)
            .Add(component => component.Help, "Aide")
            .AddChildContent("Titre"));

        Assert.Equal(tag, heading.Find(".lyra-heading-row > .lyra-heading").TagName);
        Assert.Contains($"lyra-heading-row--{tag.ToLowerInvariant()}", heading.Find(".lyra-heading-row").ClassList);
        Assert.Null(heading.Find(".lyra-heading__help").GetAttribute("id"));
    }
}
