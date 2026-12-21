using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A group clicked on the rail opens the sidebar on that group instead of unfolding out of sight, and
/// the header's brand can lead home.
/// </summary>
public sealed class RailGroupAndBrandLinkTests : LyraBunitContext
{
    private IRenderedComponent<LyraSidebar> RenderRail(Action<bool>? openChanged)
    {
        return Render<LyraSidebar>(parameters =>
        {
            parameters
                .Add(component => component.Open, false)
                .Add(component => component.Collapse, LyraSidebarCollapse.Icons)
                .AddChildContent<LyraPanelMenu>(menu => menu
                    .AddChildContent<LyraPanelMenuItem>(group => group
                        .Add(component => component.Text, "Drive")
                        .Add(component => component.Href, "drive/modules")
                        .AddChildContent<LyraPanelMenuItem>(child => child
                            .Add(component => component.Text, "Appareils")
                            .Add(component => component.Href, "drive/devices"))));
            if (openChanged is not null)
            {
                parameters.Add(component => component.OpenChanged, openChanged);
            }
        });
    }

    [Fact]
    public void A_group_clicked_on_the_rail_opens_the_sidebar_on_that_group_unfolded()
    {
        bool? requested = null;
        var sidebar = RenderRail(open => requested = open);

        sidebar.Find(".lyra-panel-menu__summary .lyra-panel-menu__link").Click();

        Assert.True(requested);
        Assert.Contains("lyra-panel-menu__group--open", sidebar.Find(".lyra-panel-menu__group").ClassList);
    }

    [Fact]
    public void Without_a_way_to_open_the_sidebar_a_rail_group_still_unfolds_in_place()
    {
        var sidebar = RenderRail(null);

        sidebar.Find(".lyra-panel-menu__summary .lyra-panel-menu__link").Click();

        Assert.Contains("lyra-panel-menu__group--open", sidebar.Find(".lyra-panel-menu__group").ClassList);
    }

    [Fact]
    public void An_open_sidebar_group_click_only_toggles_it()
    {
        bool? requested = null;
        var sidebar = Render<LyraSidebar>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.OpenChanged, (bool open) => requested = open)
            .AddChildContent<LyraPanelMenu>(menu => menu
                .AddChildContent<LyraPanelMenuItem>(group => group
                    .Add(component => component.Text, "Drive")
                    .AddChildContent<LyraPanelMenuItem>(child => child
                        .Add(component => component.Text, "Appareils")
                        .Add(component => component.Href, "drive/devices")))));

        sidebar.Find(".lyra-panel-menu__summary .lyra-panel-menu__link").Click();

        Assert.Null(requested);
        Assert.Contains("lyra-panel-menu__group--open", sidebar.Find(".lyra-panel-menu__group").ClassList);
    }

    [Fact]
    public void A_brand_with_an_address_is_one_link_holding_the_logo_image_and_the_name()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Atelier")
            .Add(component => component.BrandLogo, "img/logo.svg")
            .Add(component => component.BrandHref, "tasks")
            .AddChildContent("actions"));

        var link = header.Find("a.lyra-header__brand");
        Assert.Equal("tasks", link.GetAttribute("href"));
        Assert.Equal("img/logo.svg", link.QuerySelector("img.lyra-header__logo-image")!.GetAttribute("src"));
        Assert.Equal("Atelier", link.QuerySelector(".lyra-header__brand-name")!.TextContent);
    }

    [Fact]
    public void Appearance_settings_pair_their_rows_two_by_two_mode_beside_the_look()
    {
        // The track floor is at least half the width: two 30rem columns side by side, a third never fits.
        var grid = ShippedLookTests.Body(".lyra-appearance-settings:not(.lyra-appearance-settings--compact, .lyra-appearance-settings--window)");
        Assert.Equal(
            "repeat(auto-fit, minmax(min(100%, max(30rem, calc((100% - var(--lyra-space-md)) / 2))), 1fr))",
            ShippedLookTests.Value(grid, "grid-template-columns"));

        // The mode, then the row that opens the window. A bound font is picked in the window only, never
        // inline (review points 84 and 92).
        var settings = Render<LyraAppearanceSettings>(parameters => parameters.Add(component => component.FontChanged, _ => { }));
        Assert.Equal(["Mode", "Thème, palette et tailles"], Labels(settings));
        Assert.Equal(["Mode", "Thème, palette et tailles"], Labels(Render<LyraAppearanceSettings>()));

        static string[] Labels(IRenderedComponent<LyraAppearanceSettings> rendered) => rendered
            .FindAll(".lyra-appearance-settings > .lyra-appearance-settings__row > .lyra-appearance-settings__label")
            .Select(label => label.TextContent.Trim())
            .ToArray();
    }

    [Fact]
    public void A_brand_without_an_address_stays_a_label()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Atelier")
            .AddChildContent("actions"));

        Assert.Empty(header.FindAll("a.lyra-header__brand"));
        Assert.Equal("SPAN", header.Find(".lyra-header__brand").TagName);
    }
}
