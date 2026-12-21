using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A smooth pushing sidebar stays in the page when closed so its width can slide, and is still out of
/// reach; the instant one keeps disappearing as before.
/// </summary>
public sealed class SidebarTransitionTests : LyraBunitContext
{
    /// <summary>A closed sidebar that hides when it collapses, drawn with <paramref name="transition"/> and what the test adds.</summary>
    private IRenderedComponent<LyraSidebar> RenderClosedHiddenSidebar(
        LyraSidebarTransition transition, Action<ComponentParameterCollectionBuilder<LyraSidebar>>? configure = null) =>
        Render<LyraSidebar>(parameters =>
        {
            parameters
                .Add(component => component.Open, false)
                .Add(component => component.Collapse, LyraSidebarCollapse.Hidden)
                .Add(component => component.Transition, transition)
                .AddChildContent("Menu");
            configure?.Invoke(parameters);
        });

    [Fact]
    public void The_default_sidebar_keeps_an_icon_rail_and_animates_push()
    {
        var sidebar = Render<LyraSidebar>(parameters => parameters
            .Add(component => component.Open, false)
            .AddChildContent("Menu"));

        var aside = sidebar.Find("aside");
        Assert.False(aside.HasAttribute("hidden"));
        Assert.Contains("lyra-sidebar--collapse-icons", aside.ClassName, StringComparison.Ordinal);
        Assert.Contains("lyra-sidebar--smooth", aside.ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void A_closed_instant_sidebar_is_removed_from_the_page()
    {
        var sidebar = RenderClosedHiddenSidebar(LyraSidebarTransition.Instant);

        var aside = sidebar.Find("aside");
        Assert.True(aside.HasAttribute("hidden"));
        Assert.DoesNotContain("lyra-sidebar--smooth", aside.ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void A_closed_smooth_sidebar_stays_in_the_page_but_out_of_reach()
    {
        var sidebar = RenderClosedHiddenSidebar(LyraSidebarTransition.Smooth);

        var aside = sidebar.Find("aside");
        Assert.False(aside.HasAttribute("hidden"));
        Assert.True(aside.HasAttribute("inert"));
        Assert.Equal("true", aside.GetAttribute("aria-hidden"));
        Assert.Contains("lyra-sidebar--smooth", aside.ClassName, StringComparison.Ordinal);

        sidebar.Render(parameters => parameters.Add(component => component.Open, true));
        aside = sidebar.Find("aside");
        Assert.False(aside.HasAttribute("inert"));
        Assert.Null(aside.GetAttribute("aria-hidden"));
    }

    [Fact]
    public void The_smooth_transition_leaves_a_floating_sidebar_alone()
    {
        var sidebar = RenderClosedHiddenSidebar(LyraSidebarTransition.Smooth, parameters => parameters
            .Add(component => component.Reveal, LyraSidebarReveal.Overlay));

        var aside = sidebar.Find("aside");
        Assert.True(aside.HasAttribute("hidden"));
        Assert.DoesNotContain("lyra-sidebar--smooth", aside.ClassName, StringComparison.Ordinal);
    }
}
