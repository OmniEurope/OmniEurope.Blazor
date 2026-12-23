using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary><see cref="LyraStepsItem.Icon"/>: an icon in the marker, the number kept for assistive technologies.</summary>
public sealed class StepsItemIconTests : LyraBunitContext
{
    [Fact]
    public void Icon_ReplacesTheVisibleNumber_AndKeepsItForAssistiveTechnologies()
    {
        var item = Render<LyraStepsItem>(parameters => parameters
            .Add(component => component.Index, 1)
            .Add(component => component.Title, "Validation")
            .Add(component => component.Icon, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraIcon>(0);
                builder.AddAttribute(1, nameof(LyraIcon.Name), LyraIconName.Check);
                builder.CloseComponent();
            })));

        var marker = item.Find(".lyra-steps__number");
        Assert.NotNull(marker.QuerySelector(".lyra-steps__icon[aria-hidden=true] svg"));
        Assert.Equal("2", marker.QuerySelector(".lyra-visually-hidden")!.TextContent);
    }

    [Fact]
    public void WithoutIcon_TheMarkerShowsTheNumberAlone()
    {
        var item = Render<LyraStepsItem>(parameters => parameters
            .Add(component => component.Index, 0)
            .Add(component => component.Title, "Saisie"));

        var marker = item.Find(".lyra-steps__number");
        Assert.Equal("1", marker.TextContent);
        Assert.Null(marker.QuerySelector("svg"));
    }
}
