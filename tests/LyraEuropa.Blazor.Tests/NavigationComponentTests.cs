using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

public sealed class NavigationComponentTests : LyraBunitContext
{
    public NavigationComponentTests()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        module.SetupVoid("configureTabs", _ => true);
        module.SetupVoid("disposeTabs", _ => true);
    }

    [Fact]
    public void StructuredNavigation_RendersSemanticCurrentStates()
    {
        var host = Render<NavigationTestHost>();

        Assert.Equal("NAV", host.Find(".lyra-breadcrumb").TagName);
        Assert.Equal("page", host.Find(".lyra-breadcrumb [aria-current]").GetAttribute("aria-current"));
        Assert.Equal("page", host.Find(".lyra-panel-menu [aria-current]").GetAttribute("aria-current"));
        Assert.Equal("true", host.Find(".lyra-tabs__tab").GetAttribute("aria-selected"));
        Assert.Equal("tablist", host.Find(".lyra-tabs__viewport").GetAttribute("role"));
        Assert.Equal("list", host.Find(".lyra-steps__list").GetAttribute("role"));
        Assert.Equal("step", host.Find(".lyra-steps__button").GetAttribute("aria-current"));
        Assert.Equal(host.Find(".lyra-steps__button").Id, host.Find(".lyra-steps__panel").GetAttribute("aria-labelledby"));
        Assert.DoesNotContain("style=", host.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TabsItem_RendersACustomTitleAndAcceptsADrop()
    {
        var host = Render<NavigationTestHost>();

        // The custom title replaces the text but not the accessible name, which stays the Title.
        Assert.Equal("Second (2)", host.Find(".host-tab-count").TextContent);

        // The drop lands on the wrapper, not on the tab button: a button cannot host a drop.
        var target = host.FindAll(".lyra-tabs__item")[1];
        target.Drop();
        Assert.Equal(1, host.Instance.Dropped);

        // The wrapper draws no box (display: contents): the marks go on the tab button. A tab with no
        // handler is not a drop target.
        var buttons = host.FindAll(".lyra-tabs__tab");
        Assert.DoesNotContain("lyra-tabs__tab--drop-target", buttons[0].ClassList);
        Assert.Contains("lyra-tabs__tab--drop-target", buttons[1].ClassList);

        // A drag over the tab lights its button until it leaves, a drag entering a child included.
        host.FindAll(".lyra-tabs__item")[1].DragEnter();
        host.FindAll(".lyra-tabs__item")[1].DragEnter();
        Assert.Contains("lyra-tabs__tab--drag-over", host.FindAll(".lyra-tabs__tab")[1].ClassList);
        host.FindAll(".lyra-tabs__item")[1].DragLeave();
        Assert.Contains("lyra-tabs__tab--drag-over", host.FindAll(".lyra-tabs__tab")[1].ClassList);
        host.FindAll(".lyra-tabs__item")[1].DragLeave();
        Assert.DoesNotContain("lyra-tabs__tab--drag-over", host.FindAll(".lyra-tabs__tab")[1].ClassList);
        Assert.Equal("var(--lyra-color-accent-subtle)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-tabs__tab--drag-over"), "background"));
    }

    [Fact]
    public void TabsAndSteps_AreControlledAndRespectNavigationValidation()
    {
        var host = Render<NavigationTestHost>();

        host.FindAll(".lyra-tabs__tab")[1].Click();
        Assert.Equal("second", host.Instance.Tab);
        Assert.Contains("Contenu 2", host.Find(".lyra-tabs__panel:not([hidden])").TextContent, StringComparison.Ordinal);

        host.Instance.AllowStep = false;
        host.FindAll(".lyra-steps__button")[1].Click();
        Assert.Equal(0, host.Instance.Step);

        host.Instance.AllowStep = true;
        host.FindAll(".lyra-steps__button")[1].Click();
        Assert.Equal(1, host.Instance.Step);
    }

    [Fact]
    public void ProfileMenu_InvokesItsAction()
    {
        var host = Render<NavigationTestHost>();

        host.Find(".lyra-profile-menu__trigger").Click();
        Assert.Equal("menu", host.Find(".lyra-profile-menu__popup").GetAttribute("role"));
        host.FindAll("[role=menuitem]")[1].Click();

        Assert.True(host.Instance.SignedOut);
        Assert.Empty(host.FindAll("[role=menu]"));
    }

    [Fact]
    public void PanelMenu_CanCancelRouteNavigation()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var initial = navigation.Uri;
        var item = Render<LyraPanelMenu>(parameters => parameters
            .Add(component => component.CanNavigate, _ => Task.FromResult(false))
            .AddChildContent<LyraPanelMenuItem>(entry => entry
                .Add(component => component.Text, "Protégé")
                .Add(component => component.Href, "/protected")));

        item.Find("a").Click();

        Assert.Equal(initial, navigation.Uri);
    }

    [Fact]
    public void StructuredNavigation_RejectsActiveUriSchemes()
    {
        Assert.Throws<InvalidOperationException>(() => Render<LyraBreadcrumbItem>(parameters => parameters
            .Add(component => component.Href, "javascript:alert(1)")
            .AddChildContent("Unsafe")));
        Assert.Throws<InvalidOperationException>(() => Render<LyraPanelMenuItem>(parameters => parameters
            .Add(component => component.Text, "Unsafe")
            .Add(component => component.Href, "data:text/html,unsafe")));
        Assert.Throws<InvalidOperationException>(() => Render<LyraMenuItem>(parameters => parameters
            .Add(component => component.Href, "vbscript:msgbox(1)")
            .AddChildContent("Unsafe")));
    }

    [Fact]
    public void PanelMenu_NormalizesQueryAndFragmentWhenDetectingTheActiveRoute()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/page?mode=details#section");

        var item = Render<LyraPanelMenuItem>(parameters => parameters
            .Add(component => component.Text, "Page")
            .Add(component => component.Href, "/page?mode=list#top"));

        Assert.Equal("page", item.Find("a").GetAttribute("aria-current"));
    }

    [Fact]
    public void PanelMenu_OnClickWithoutHref_IsAnActionButton_AndALinkIgnoresIt()
    {
        var clicks = 0;
        var action = Render<LyraPanelMenuItem>(parameters => parameters
            .Add(component => component.Text, "Copier")
            .Add(component => component.OnClick, () => clicks++));

        var button = action.Find("button.lyra-panel-menu__link");
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal("Copier", button.QuerySelector(".lyra-panel-menu__text")!.TextContent);
        Assert.Empty(action.FindAll(".lyra-panel-menu__label"));

        button.Click();
        Assert.Equal(1, clicks);

        var link = Render<LyraPanelMenuItem>(parameters => parameters
            .Add(component => component.Text, "Page")
            .Add(component => component.Href, "/page")
            .Add(component => component.OnClick, () => clicks++));
        Assert.NotNull(link.Find("a.lyra-panel-menu__link"));
        Assert.Empty(link.FindAll("button"));

        var label = Render<LyraPanelMenuItem>(parameters => parameters.Add(component => component.Text, "Libellé"));
        Assert.NotNull(label.Find("span.lyra-panel-menu__label"));
    }

    /// <summary>Renders an open sidebar around "Navigation", with its open state reported to <paramref name="openChanged"/> when given.</summary>
    private IRenderedComponent<LyraSidebar> RenderOpenSidebar(LyraSidebarReveal reveal, Action<bool>? openChanged = null, bool backdrop = false) =>
        Render<LyraSidebar>(parameters =>
        {
            parameters
                .Add(component => component.Open, true)
                .Add(component => component.Reveal, reveal);
            if (backdrop)
            {
                parameters.Add(component => component.Backdrop, true);
            }

            if (openChanged is not null)
            {
                parameters.Add(component => component.OpenChanged, openChanged);
            }

            parameters.AddChildContent("Navigation");
        });

    [Fact]
    public void Sidebar_FloatingOpen_ClosesWhenAnEntryIsChosen()
    {
        var open = true;
        var sidebar = RenderOpenSidebar(LyraSidebarReveal.Overlay, value => open = value, backdrop: true);

        Assert.NotNull(sidebar.Find(".lyra-sidebar__backdrop"));

        Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");

        Assert.False(open);
    }

    [Fact]
    public async Task Sidebar_FloatingOpen_ClosesOnTheBackdropAndOnEscapeFromAnywhere()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        var open = true;
        var sidebar = RenderOpenSidebar(LyraSidebarReveal.Overlay, value => open = value, backdrop: true);

        // Escape is heard on the whole document, since the focus usually stays on the toggle.
        var attached = Assert.Single(module.Invocations["attachEscape"]);
        Assert.IsType<string>(attached.Arguments[0]);

        sidebar.Find(".lyra-sidebar__backdrop").Click();
        Assert.False(open);

        open = true;
        await sidebar.InvokeAsync(sidebar.Instance.CloseFromEscapeAsync);
        Assert.False(open);

        // Closed, it stops listening; a late Escape does nothing.
        sidebar.Render(parameters => parameters.Add(component => component.Open, false));
        Assert.Single(module.Invocations["detachEscape"]);
        open = true;
        await sidebar.InvokeAsync(sidebar.Instance.CloseFromEscapeAsync);
        Assert.True(open);
    }

    [Fact]
    public void Sidebar_Pushing_NeverListensForEscape()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        RenderOpenSidebar(LyraSidebarReveal.Push);

        Assert.Empty(module.Invocations["attachEscape"]);
    }

    [Fact]
    public async Task Sidebar_Pushing_FloatsWithItsVeilOnAPhone()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        var open = true;
        var sidebar = RenderOpenSidebar(LyraSidebarReveal.Push, value => open = value);
        Assert.Single(module.Invocations["watchNarrow"]);

        await sidebar.InvokeAsync(() => sidebar.Instance.SetNarrowAsync(true));
        Assert.Contains("lyra-sidebar--overlay", sidebar.Find("aside").ClassList);
        Assert.NotNull(sidebar.Find(".lyra-sidebar__backdrop"));
        Assert.Single(module.Invocations["attachEscape"]);

        await sidebar.InvokeAsync(() => sidebar.Instance.SetNarrowAsync(false));
        Assert.Contains("lyra-sidebar--push", sidebar.Find("aside").ClassList);
        Assert.Empty(sidebar.FindAll(".lyra-sidebar__backdrop"));
        Assert.Single(module.Invocations["detachEscape"]);

        await sidebar.InvokeAsync(() => sidebar.Instance.SetNarrowAsync(true));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");
        Assert.False(open);
    }

    [Fact]
    public async Task Sidebar_StopsWatchingTheWidth_WhenItCanNoLongerFloat_AndWhenDisposed()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        var sidebar = RenderOpenSidebar(LyraSidebarReveal.Push, _ => { });
        await sidebar.InvokeAsync(() => sidebar.Instance.SetNarrowAsync(true));
        Assert.Contains("lyra-sidebar--overlay", sidebar.Find("aside").ClassList);

        // A host that turns the sidebar to overlay no longer needs the width: the watch is dropped.
        sidebar.Render(parameters => parameters.Add(component => component.Reveal, LyraSidebarReveal.Overlay));
        Assert.Single(module.Invocations["unwatchNarrow"]);

        sidebar.Render(parameters => parameters.Add(component => component.Reveal, LyraSidebarReveal.Push));
        Assert.Equal(2, module.Invocations["watchNarrow"].Count);
        await sidebar.InvokeAsync(() => sidebar.Instance.DisposeAsync().AsTask());
        Assert.Equal(2, module.Invocations["unwatchNarrow"].Count);
    }

    [Fact]
    public async Task Sidebar_PushingThatTheHostNeverCloses_KeepsPushingOnAPhone()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        var sidebar = RenderOpenSidebar(LyraSidebarReveal.Push);

        await sidebar.InvokeAsync(() => sidebar.Instance.SetNarrowAsync(true));

        Assert.Empty(module.Invocations["watchNarrow"]);
        Assert.Contains("lyra-sidebar--push", sidebar.Find("aside").ClassList);
        Assert.Empty(sidebar.FindAll(".lyra-sidebar__backdrop"));
    }

    [Fact]
    public void Sidebar_Pushing_StaysOpenAcrossNavigation()
    {
        var open = true;
        RenderOpenSidebar(LyraSidebarReveal.Push, value => open = value);

        Services.GetRequiredService<NavigationManager>().NavigateTo("/elsewhere");

        Assert.True(open);
    }

    [Fact]
    public void Sidebar_Header_RendersInsideThePanelAndMarksTheSidebar()
    {
        var sidebar = Render<LyraSidebar>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Reveal, LyraSidebarReveal.Overlay)
            .Add(component => component.HeaderContent, (RenderFragment)(builder => builder.AddContent(0, "Brand")))
            .AddChildContent("Navigation"));

        Assert.Contains("lyra-sidebar--has-header", sidebar.Find("aside").ClassName, StringComparison.Ordinal);
        Assert.Equal("Brand", sidebar.Find(".lyra-sidebar__panel > .lyra-sidebar__header").TextContent);
    }

    [Fact]
    public void Sidebar_WithoutHeader_RendersNoHeaderSlot()
    {
        var sidebar = Render<LyraSidebar>(parameters => parameters
            .Add(component => component.Open, true)
            .AddChildContent("Navigation"));

        Assert.Empty(sidebar.FindAll(".lyra-sidebar__header"));
        Assert.DoesNotContain("lyra-sidebar--has-header", sidebar.Find("aside").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void Sidebar_menu_taller_than_the_window_scrolls_under_chevrons_not_a_scrollbar()
    {
        // review point 91 (2026-10-02): no scrollbar beside the menu, a chevron above and below
        // as on a tab strip, hidden until the script finds items hidden that way.
        var sidebar = Render<LyraSidebar>(parameters => parameters
            .Add(component => component.Open, true)
            .AddChildContent("<nav class=\"menu\">Navigation</nav>"));

        var panel = sidebar.Find(".lyra-sidebar__panel");
        var scroller = Assert.Single(panel.Children, child => child.ClassList.Contains("lyra-sidebar__scroller"));
        var children = scroller.Children.Select(child => child.ClassName).ToArray();
        Assert.Equal(
            ["lyra-sidebar__scroll lyra-sidebar__scroll--start", "lyra-sidebar__viewport", "lyra-sidebar__scroll lyra-sidebar__scroll--end"],
            children);
        Assert.NotNull(sidebar.Find(".lyra-sidebar__viewport > .menu"));
        foreach (var chevron in sidebar.FindAll(".lyra-sidebar__scroll"))
        {
            Assert.True(chevron.HasAttribute("hidden"));
            Assert.Equal("-1", chevron.GetAttribute("tabindex"));
            Assert.Equal("true", chevron.GetAttribute("aria-hidden"));
        }

        var configure = Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "configureSidebarOverflow");
        Assert.IsType<ElementReference>(configure.Arguments[0]);

        Assert.Equal("hidden", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar__panel"), "overflow"));
        var viewport = ShippedLookTests.Body(".lyra-sidebar__viewport");
        Assert.Equal("auto", ShippedLookTests.Value(viewport, "overflow-y"));
        Assert.Equal("none", ShippedLookTests.Value(viewport, "scrollbar-width"));
        Assert.Equal("none", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar__scroll[hidden]"), "display"));
    }

    // Recette R1-22: a chevron that comes or goes must not resize the box it scrolls, so it never takes room.
    [Theory]
    [InlineData(".lyra-tabs__scroll")]
    [InlineData(".lyra-stack-scroll__button")]
    [InlineData(".lyra-sidebar__scroll")]
    public void Scroll_chevrons_lie_over_the_edge_of_their_box_and_take_no_room(string selector)
    {
        var chevron = ShippedLookTests.Body(selector);
        Assert.Equal("absolute", ShippedLookTests.Value(chevron, "position"));
        // Slightly see-through (the fill is mixed with transparent), the glyph keeps the text colour.
        Assert.Contains("color-mix(in srgb,", ShippedLookTests.Value(chevron, "background"), StringComparison.Ordinal);
        Assert.Contains("transparent", ShippedLookTests.Value(chevron, "background"), StringComparison.Ordinal);
    }

    [Fact]
    public void Sidebar_scroller_is_the_box_the_chevrons_lie_over_and_the_viewport_keeps_the_whole_of_it()
    {
        Assert.Equal("relative", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar__scroller"), "position"));
        Assert.Equal("1 1 auto", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar__scroller"), "flex"));
        Assert.Equal("1 1 auto", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar__viewport"), "flex"));
        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-sidebar__scroller"), "min-block-size"));
    }
}
