using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The side <see cref="LyraTimeline"/> sets its entries on. The placement itself is drawn by the
/// stylesheet, checked in Chromium; these tests pin the classes it keys on.
/// </summary>
public sealed class TimelineLayoutTests : LyraBunitContext
{
    [Fact]
    public void DefaultLayout_KeepsTheEntriesAfterTheLine()
    {
        var timeline = Render<LyraTimeline>(parameters => parameters
            .AddChildContent<LyraTimelineItem>(item => item.Add(component => component.Title, "Dépôt")));

        var section = timeline.Find("section");
        Assert.Contains("lyra-timeline--end", section.ClassList);
        Assert.DoesNotContain(section.ClassList, name => name.StartsWith("lyra-timeline--first-", StringComparison.Ordinal));
    }

    [Fact]
    public void StartLayout_SetsTheEntriesBeforeTheLine_WithoutAFirstSide()
    {
        var timeline = Render<LyraTimeline>(parameters => parameters
            .Add(component => component.Layout, LyraTimelineLayout.Start));

        var section = timeline.Find("section");
        Assert.Contains("lyra-timeline--start", section.ClassList);
        Assert.DoesNotContain(section.ClassList, name => name.StartsWith("lyra-timeline--first-", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(LyraTimelineLayout.AlternateStart, "lyra-timeline--first-start")]
    [InlineData(LyraTimelineLayout.AlternateEnd, "lyra-timeline--first-end")]
    public void AlternateLayouts_NameTheSideOfTheFirstEntry(LyraTimelineLayout layout, string expected)
    {
        var timeline = Render<LyraTimeline>(parameters => parameters
            .Add(component => component.Layout, layout)
            .Add(component => component.Class, "hote"));

        var section = timeline.Find("section");
        Assert.Contains("lyra-timeline--alternate", section.ClassList);
        Assert.Contains(expected, section.ClassList);
        Assert.Contains("hote", section.ClassList);
        Assert.DoesNotContain("style=", timeline.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Item_TitleIsAHeadingOfTheChosenLevel_H3ByDefault_AndNoHeadingWithoutTitle()
    {
        var timeline = Render<LyraTimeline>(parameters => parameters
            .AddChildContent<LyraTimelineItem>(item => item.Add(component => component.Title, "Dépôt")));
        var leveled = Render<LyraTimeline>(parameters => parameters
            .AddChildContent<LyraTimelineItem>(item => item
                .Add(component => component.Title, "Dépôt")
                .Add(component => component.Level, LyraHeadingLevel.H5)));
        var untitled = Render<LyraTimeline>(parameters => parameters
            .AddChildContent<LyraTimelineItem>(item => item.Add(component => component.DateText, "hier")));

        Assert.Equal("Dépôt", timeline.Find("h3.lyra-timeline__title").TextContent);
        Assert.Equal("Dépôt", leveled.Find("h5.lyra-timeline__title").TextContent);
        Assert.Empty(leveled.FindAll("h3"));
        Assert.Empty(untitled.FindAll("h1, h2, h3, h4, h5, h6"));
        Assert.Equal("hier", untitled.Find("time").TextContent);
    }

    [Fact]
    public void Stylesheet_AlternatesByRankOnlyInsideAWideEnoughTimeline()
    {
        var css = StylesheetSource.Read();

        Assert.Contains(".lyra-timeline--alternate { container-type: inline-size; }", css, StringComparison.Ordinal);
        var query = css.IndexOf("@container (min-width: 30rem)", StringComparison.Ordinal);
        Assert.True(query > 0);
        Assert.True(css.IndexOf(".lyra-timeline--first-start .lyra-timeline__item:nth-child(odd) .lyra-timeline__content", StringComparison.Ordinal) > query);
        Assert.True(css.IndexOf(".lyra-timeline--first-end .lyra-timeline__item:nth-child(even) .lyra-timeline__content", StringComparison.Ordinal) > query);
    }
}
