using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The PLAN-007 coherence pass on the navigation and overlay families: a link that opens a new tab
/// keeps its protection whatever <c>rel</c> the host adds, the arrow order of the tabs comes from the
/// tabs themselves, a group of the panel menu reports its hand toggles, and the optional texts fall
/// back to the localized defaults when left null.
/// </summary>
public sealed class NavigationOverlayCoherenceTests : LyraBunitContext
{
    public NavigationOverlayCoherenceTests()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        module.SetupVoid("configureTabs", _ => true);
        module.SetupVoid("disposeTabs", _ => true);
    }

    // ---- LyraLink ------------------------------------------------------------------------------

    [Fact]
    public void Link_NewTab_KeepsNoopenerAndNoreferrer_WhenTheHostAddsItsOwnRel()
    {
        var link = Render<LyraLink>(parameters => parameters
            .Add(component => component.Href, "https://example.org")
            .Add(component => component.NewTab, true)
            .AddUnmatched("rel", "nofollow")
            .AddChildContent("Ailleurs"));

        var anchor = link.Find("a");
        Assert.Equal("_blank", anchor.GetAttribute("target"));
        Assert.Equal(["nofollow", "noopener", "noreferrer"], anchor.GetAttribute("rel")!.Split(' '));
    }

    [Fact]
    public void Link_AHostTargetBlank_GetsTheProtectionToo_AndASameTabLinkKeepsTheHostRel()
    {
        var blank = Render<LyraLink>(parameters => parameters
            .Add(component => component.Href, "https://example.org")
            .AddUnmatched("target", "_blank")
            .AddChildContent("Ailleurs"));
        Assert.Equal("_blank", blank.Find("a").GetAttribute("target"));
        Assert.Equal("noopener noreferrer", blank.Find("a").GetAttribute("rel"));

        var same = Render<LyraLink>(parameters => parameters
            .Add(component => component.Href, "documentation")
            .AddUnmatched("rel", "help")
            .AddChildContent("Aide"));
        Assert.Equal("help", same.Find("a").GetAttribute("rel"));
        Assert.False(same.Find("a").HasAttribute("target"));

        var plain = Render<LyraLink>(parameters => parameters
            .Add(component => component.Href, "documentation")
            .AddChildContent("Aide"));
        Assert.False(plain.Find("a").HasAttribute("rel"));
    }

    [Fact]
    public void Link_Label_NamesTheLink_AndTheNewTabNoticeIsLocalized()
    {
        var link = Render<LyraLink>(parameters => parameters
            .Add(component => component.Href, "https://example.org")
            .Add(component => component.NewTab, true)
            .Add(component => component.Label, "Site du projet")
            .AddChildContent("Site"));

        Assert.Equal("Site du projet", link.Find("a").GetAttribute("aria-label"));
        Assert.False(string.IsNullOrWhiteSpace(link.Find(".lyra-visually-hidden").TextContent));
    }

    // ---- LyraTabs ------------------------------------------------------------------------------

    [Fact]
    public void Tabs_ArrowOrderComesFromTheTabs_AndADisabledOneIsMarkedForTheScript()
    {
        var tabs = Render<LyraTabs>(parameters => parameters
            .Add(component => component.Value, "a")
            .AddChildContent(builder =>
            {
                AddTab(builder, 0, "a", "Premier", disabled: false);
                AddTab(builder, 10, "b", "Deuxième", disabled: true);
                AddTab(builder, 20, "c", "Troisième", disabled: false);
            }));

        // The script walks the tab buttons in document order and skips those that are disabled.
        var buttons = tabs.FindAll(".lyra-tabs__viewport [role=tab]");
        Assert.Equal(["a", "b", "c"], buttons.Select(button => button.GetAttribute("data-key")));
        Assert.Equal([false, true, false], buttons.Select(button => button.HasAttribute("disabled")));
    }

    [Fact]
    public void TabsItem_WithoutKey_HandsTheScriptItsTitleAsTheKey()
    {
        var tabs = Render<LyraTabs>(parameters => parameters
            .AddChildContent<LyraTabsItem>(item => item.Add(component => component.Title, "Général").AddChildContent("Contenu")));

        // The script selects a tab by its data-key: an item without Key is registered under its title,
        // so the key it hands over has to be the title, not an empty string.
        Assert.Equal("Général", tabs.Find(".lyra-tabs__tab").GetAttribute("data-key"));
    }

    // ---- LyraPanelMenuItem ---------------------------------------------------------------------

    [Fact]
    public void PanelMenuGroup_ReportsItsHandToggles_AndFollowsANewValueFromTheHost()
    {
        var reported = new List<bool>();
        var menu = Render<LyraPanelMenu>(parameters => parameters
            .AddChildContent<LyraPanelMenuItem>(item => item
                .Add(component => component.Text, "Section")
                .Add(component => component.Id, "group")
                .Add(component => component.ExpandedChanged, value => reported.Add(value))
                .AddChildContent<LyraPanelMenuItem>(child => child.Add(component => component.Text, "Entrée"))));

        Assert.Contains("lyra-panel-menu__group--closed", menu.Find("#group").ClassName, StringComparison.Ordinal);
        menu.Find("#group .lyra-panel-menu__toggle").Click();
        Assert.Contains("lyra-panel-menu__group--open", menu.Find("#group").ClassName, StringComparison.Ordinal);
        menu.Find("#group .lyra-panel-menu__toggle").Click();
        Assert.Equal([true, false], reported);
    }

    [Fact]
    public void PanelMenuGroup_BoundExpanded_OpensAndClosesWhenTheHostChangesIt()
    {
        var host = Render<PanelMenuExpandedHost>();
        Assert.Contains("lyra-panel-menu__group--closed", host.Find("#bound").ClassName, StringComparison.Ordinal);

        host.InvokeAsync(() => host.Instance.Set(true));
        Assert.Contains("lyra-panel-menu__group--open", host.Find("#bound").ClassName, StringComparison.Ordinal);

        host.Find("#bound .lyra-panel-menu__toggle").Click();
        Assert.False(host.Instance.Expanded);
        Assert.Contains("lyra-panel-menu__group--closed", host.Find("#bound").ClassName, StringComparison.Ordinal);
    }

    // ---- Optional texts: null falls back to the localized default ------------------------------

    [Fact]
    public void OptionalLabels_LeftNull_UseTheLocalizedDefaults()
    {
        var breadcrumb = Render<LyraBreadcrumb>();
        var steps = Render<LyraSteps>();
        var panelMenu = Render<LyraPanelMenu>();
        var sidebar = Render<LyraSidebar>(parameters => parameters.AddChildContent("Menu"));
        var toggle = Render<LyraSidebarToggle>(parameters => parameters.Add(component => component.Controls, "nav"));
        var window = Render<LyraWindowControls>(parameters => parameters.Add(component => component.OnClose, () => { }));

        Assert.False(string.IsNullOrWhiteSpace(breadcrumb.Find("nav").GetAttribute("aria-label")));
        Assert.False(string.IsNullOrWhiteSpace(steps.Find(".lyra-steps__list").GetAttribute("aria-label")));
        Assert.False(string.IsNullOrWhiteSpace(panelMenu.Find("nav").GetAttribute("aria-label")));
        Assert.False(string.IsNullOrWhiteSpace(sidebar.Find("aside").GetAttribute("aria-label")));
        Assert.False(string.IsNullOrWhiteSpace(toggle.Find("button").GetAttribute("aria-label")));
        Assert.False(string.IsNullOrWhiteSpace(window.Find("[role=group]").GetAttribute("aria-label")));
        Assert.False(string.IsNullOrWhiteSpace(window.Find(".lyra-window-controls__button--close").GetAttribute("aria-label")));

        var named = Render<LyraSidebar>(parameters => parameters
            .Add(component => component.Label, "Navigation du dossier")
            .AddChildContent("Menu"));
        Assert.Equal("Navigation du dossier", named.Find("aside").GetAttribute("aria-label"));
        var namedWindow = Render<LyraWindowControls>(parameters => parameters
            .Add(component => component.Label, "Fenêtre")
            .Add(component => component.OnClose, () => { }));
        Assert.Equal("Fenêtre", namedWindow.Find("[role=group]").GetAttribute("aria-label"));
    }

    [Fact]
    public void Notification_CloseLabel_NamesTheCloseButton_ElseTheLocalizedDefault()
    {
        var named = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Enregistré")
            .Add(component => component.CloseLabel, "Masquer"));
        var close = named.Find(".lyra-notification__dismiss");
        Assert.Equal("Masquer", close.GetAttribute("aria-label"));
        Assert.Equal("Masquer", close.GetAttribute("title"));

        var bare = Render<LyraNotification>(parameters => parameters.Add(component => component.Message, "Enregistré"));
        Assert.False(string.IsNullOrWhiteSpace(bare.Find(".lyra-notification__dismiss").GetAttribute("aria-label")));
        Assert.NotEqual("Masquer", bare.Find(".lyra-notification__dismiss").GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(LyraSeverity.Info)]
    [InlineData(LyraSeverity.Success)]
    [InlineData(LyraSeverity.Warning)]
    [InlineData(LyraSeverity.Danger)]
    public void Notification_AndAlert_DrawTheSameGlyphForTheSameSeverity(LyraSeverity severity)
    {
        var (notification, alert) = this.RenderNotificationAndAlert(severity);

        Assert.Equal(
            alert.Find(".lyra-alert__glyph path").GetAttribute("d"),
            notification.Find(".lyra-notification__glyph path").GetAttribute("d"));
    }

    [Fact]
    public void Dialog_CloseLabelLeftNull_IsTheLocalizedClose_AndTheButtonIsAnIconWithATooltip()
    {
        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Title, "Confirmation"));

        var close = dialog.Find(".lyra-dialog__close");
        Assert.False(string.IsNullOrWhiteSpace(close.GetAttribute("aria-label")));
        Assert.Equal(close.GetAttribute("aria-label"), close.GetAttribute("title"));
        Assert.NotNull(close.QuerySelector("svg.lyra-icon"));
        Assert.True(close.HasAttribute("autofocus"));
    }

    private static void AddTab(RenderTreeBuilder builder, int sequence, string key, string title, bool disabled)
    {
        builder.OpenComponent<LyraTabsItem>(sequence);
        builder.AddComponentParameter(sequence + 1, nameof(LyraTabsItem.Key), key);
        builder.AddComponentParameter(sequence + 2, nameof(LyraTabsItem.Title), title);
        builder.AddComponentParameter(sequence + 3, nameof(LyraTabsItem.Disabled), disabled);
        builder.AddComponentParameter(sequence + 4, nameof(LyraTabsItem.ChildContent), (RenderFragment)(content => content.AddContent(0, title)));
        builder.CloseComponent();
    }
}
