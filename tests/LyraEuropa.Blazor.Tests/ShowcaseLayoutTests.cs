using System.Net;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Showcase.Components.Layout;
using LyraEuropa.Blazor.Showcase.Localization;
using LyraEuropa.Blazor.Showcase.Theming;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The shell of the showcase (STD-SHELL): the layout renders the library's own pieces, the sidebar toggle,
/// the application menu at the end of the header and the appearance window, and they write the same
/// <see cref="ThemeState"/> as the customizer. A bUnit render proves the markup and the wiring to the state,
/// not the browser: the push or overlay of the sidebar and the breakpoint are checked in a real browser.
/// </summary>
public sealed class ShowcaseLayoutTests : LyraBunitContext
{
    private const string Css = ":root { --lyra-color-accent: #2563eb; }";

    public ShowcaseLayoutTests()
    {
        Services.AddShowcaseShell(Css);
    }

    [Fact]
    public void Shell_ComesFromTheLibrary_WithTheToggleThenTheBrandAndTheAppMenuAtTheEndOfTheBar() =>
        ShowcaseLanguageTests.WithUiCulture("en-IE", () =>
    {
        var layout = RenderLayout();

        var header = layout.Find("header.lyra-header");
        var children = header.Children.Select(child => child.ClassName ?? string.Empty).ToArray();
        Assert.StartsWith("lyra-sidebar-toggle", children[0], StringComparison.Ordinal);
        Assert.Contains("lyra-header__brand", children[1], StringComparison.Ordinal);
        Assert.Contains("lyra-app-menu", children[^1], StringComparison.Ordinal);
        Assert.Equal("LyraEuropa.Blazor", layout.Find("a.lyra-header__brand").TextContent.Trim());
        // R1-22: the header carries no badge beside the brand any more.
        Assert.Empty(header.QuerySelectorAll(".lyra-badge"));
        // R1-20: only the main area scrolls, the header and the menu stay in place.
        Assert.Contains("lyra-main--scrollable", layout.Find("main.lyra-main").ClassName, StringComparison.Ordinal);
        Assert.NotNull(layout.Find("a.lyra-skip-link"));
        Assert.Equal("showcase-theme", layout.Find("[data-lyra-theme]").Id);
    });

    [Fact]
    public void AppMenu_HasNoDeploymentMoment_OnALocalCopy() =>
        Assert.Null(RenderLayout().FindComponent<LyraAppMenu>().Instance.DeployedAt);

    [Fact]
    public void AppMenu_TakesTheDeploymentMomentFromTheRuntimeSettings()
    {
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [MainLayout.DeployedAtKey] = "2026-11-27T18:20:00Z" }).Build());
        var deployed = RenderLayout().FindComponent<LyraAppMenu>().Instance.DeployedAt;

        Assert.Equal(new DateTimeOffset(2026, 11, 27, 18, 20, 0, TimeSpan.Zero), deployed);
    }

    [Fact]
    public void AppMenu_HasNoDeploymentMoment_WhenTheSettingIsNotAMoment()
    {
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [MainLayout.DeployedAtKey] = "not a date" }).Build());

        Assert.Null(RenderLayout().FindComponent<LyraAppMenu>().Instance.DeployedAt);
    }

    [Fact]
    public void Toggle_ControlsTheSidebar_AndClosesAndReopensIt()
    {
        var layout = RenderLayout();
        var sidebar = layout.Find("#showcase-sidebar");
        var toggle = layout.Find("button.lyra-sidebar-toggle");
        Assert.Equal("showcase-sidebar", toggle.GetAttribute("aria-controls"));
        Assert.Equal("true", toggle.GetAttribute("aria-expanded"));
        Assert.Contains("lyra-sidebar--push", sidebar.ClassName, StringComparison.Ordinal);

        toggle.Click();

        Assert.Equal("false", layout.Find("button.lyra-sidebar-toggle").GetAttribute("aria-expanded"));
        Assert.DoesNotContain("lyra-sidebar--open", layout.Find("#showcase-sidebar").ClassName, StringComparison.Ordinal);

        layout.Find("button.lyra-sidebar-toggle").Click();

        Assert.Equal("true", layout.Find("button.lyra-sidebar-toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void OnAPhone_TheSidebarOverlaysThePageWithItsVeil_AndStartsClosed()
    {
        JSInterop.Setup<bool>("lyraShowcaseLayout.narrow").SetResult(true);

        var layout = RenderLayout();

        layout.WaitForAssertion(() =>
        {
            var sidebar = layout.Find("#showcase-sidebar");
            Assert.Contains("lyra-sidebar--overlay", sidebar.ClassName, StringComparison.Ordinal);
            Assert.DoesNotContain("lyra-sidebar--open", sidebar.ClassName, StringComparison.Ordinal);
            Assert.Equal("false", layout.Find("button.lyra-sidebar-toggle").GetAttribute("aria-expanded"));
        });
        Assert.Contains(JSInterop.Invocations, invocation => invocation.Identifier == "lyraShowcaseLayout.watch");
    }

    [Fact]
    public void TheSiteMenu_ShowsOutsideTheGallery_AndTheGalleryMenuReplacesItInside() =>
        ShowcaseLanguageTests.WithUiCulture("en-IE", () =>
    {
        var layout = RenderLayout();
        var labels = layout.FindAll("#showcase-sidebar .lyra-panel-menu__text").Select(text => text.TextContent.Trim()).ToArray();
        Assert.Equal(["Overview", "Documentation", "Components", "Customisation"], labels);

        Services.GetRequiredService<NavigationManager>().NavigateTo("components/theme");

        layout.WaitForAssertion(() =>
        {
            var inGallery = layout.FindAll("#showcase-sidebar .lyra-panel-menu__text").Select(text => text.TextContent.Trim()).ToArray();
            Assert.Equal("Overview", inGallery[0]);
            Assert.DoesNotContain("Documentation", inGallery);
            // R1-27: the gallery menu has no "Back to the site" entry any more, the brand of the header leads home.
            Assert.DoesNotContain("Back to the site", inGallery);
        });
    });

    [Fact]
    public void TheModeButtonsOfTheAppMenu_WriteTheShowcaseTheme()
    {
        var layout = RenderLayout();
        var state = Services.GetRequiredService<ThemeState>();
        layout.Find("button.lyra-app-menu__trigger").Click();

        layout.FindAll(".lyra-app-menu__mode [role=radio]")[1].Click();

        Assert.Equal(LyraAppearance.Dark, state.Mode);
        Assert.Equal("dark", layout.Find("#showcase-theme").GetAttribute("data-lyra-theme"));
    }

    [Fact]
    public void TheThemeRowOfTheAppMenu_OpensTheAppearanceWindow_ThatDrivesTheSameState()
    {
        var layout = RenderLayout();
        var state = Services.GetRequiredService<ThemeState>();
        Assert.Empty(layout.FindAll(".lyra-appearance-window"));
        layout.Find("button.lyra-app-menu__trigger").Click();

        layout.Find(".lyra-app-menu__theme").Click();

        layout.WaitForAssertion(() => Assert.NotEmpty(layout.FindAll(".lyra-appearance-window")));
        var themes = layout.FindAll(".lyra-appearance-window select")[0];
        var galet = themes.QuerySelectorAll("option").Single(option => option.TextContent.StartsWith("Galet", StringComparison.Ordinal));
        themes.Change(galet.GetAttribute("value")!);

        Assert.Equal("Galet", state.Theme.Name);
        Assert.True(state.HasThemePalette);
    }

    [Fact]
    public void TheLanguageRowOfTheAppMenu_ListsBothLanguages_AndSavesThePickedOne()
    {
        JSInterop.Setup<bool>("lyraShowcaseCulture.save", ShowcaseLanguages.StorageKey, "fr").SetResult(true);
        ShowcaseLanguageTests.WithUiCulture("en-IE", () =>
        {
            var navigation = (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();
            var layout = RenderLayout();
            layout.Find("button.lyra-app-menu__trigger").Click();

            var select = layout.Find(".lyra-app-menu__language-row select");
            Assert.Equal(["English", "Français"], select.QuerySelectorAll("option").Select(option => option.TextContent).ToArray());
            Assert.Equal("English", select.QuerySelector("option[selected]")?.TextContent);

            select.Change(select.QuerySelectorAll("option").Single(option => option.TextContent == "Français").GetAttribute("value")!);

            Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "lyraShowcaseCulture.save");
            var reload = Assert.Single(navigation.History);
            Assert.True(reload.Options.ForceLoad);
        });
    }

    [Fact]
    public void TheAppMenu_CarriesTheVersionOfTheLibrary()
    {
        ShowcaseLanguageTests.WithUiCulture("en-IE", () =>
        {
            var layout = RenderLayout();
            layout.Find("button.lyra-app-menu__trigger").Click();

            Assert.Matches(@"^Version \d+\.\d+\.\d+$", layout.Find(".lyra-app-menu__version").TextContent.Trim());
        });
    }

    private IRenderedComponent<MainLayout> RenderLayout() => this.RenderShowcaseLayout();
}
