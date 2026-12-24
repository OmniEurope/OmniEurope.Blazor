using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The page header and the breadcrumb service it reads its trail and its title from.</summary>
public sealed class PageHeaderTests : LyraBunitContext
{
    private const string InteropModule = LyraModules.Interop;

    public PageHeaderTests()
    {
        Services.AddSingleton<ILyraBreadcrumbResolver>(new RouteResolver());
    }

    [Fact]
    public void Service_InstallsTheResolvedTrailAndReplacesItOnlyWhenThePathChanges()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("projects/12/overview");
        var service = Services.GetRequiredService<LyraBreadcrumbService>();
        var changes = 0;
        service.Changed += () => changes++;

        Assert.Equal(["Projets", "12", "Overview"], service.Items.Select(entry => entry.Text));
        Assert.Equal("Overview", service.Current?.Text);
        Assert.Equal(["Projets", "12"], service.Ancestors.Select(entry => entry.Text));

        // The page names its entity once loaded; a tab or a filter (query only), a trailing slash or
        // another letter case is still that page, so the name survives.
        service.Replace(1, service.Items[1] with { Text = "Boutique" });
        navigation.NavigateTo("projects/12/overview?tab=logs");
        navigation.NavigateTo("Projects/12/overview/#top");
        Assert.Equal("Boutique", service.Items[1].Text);

        navigation.NavigateTo("servers");
        Assert.Equal(["Serveurs"], service.Items.Select(entry => entry.Text));
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Service_ParentHrefSkipsTheCurrentPageAndCrumbsWithoutLink()
    {
        var service = Services.GetRequiredService<LyraBreadcrumbService>();

        service.Set(new LyraBreadcrumbEntry("Accueil", "/"), new LyraBreadcrumbEntry("Section"), new LyraBreadcrumbEntry("Page", "/page"));
        Assert.Equal("/", service.ParentHref);

        service.Push(new LyraBreadcrumbEntry("Détail"));
        Assert.Equal("/page", service.ParentHref);
        Assert.Equal("Détail", service.Current?.Text);

        service.Set(new LyraBreadcrumbEntry("Seul", "/seul"));
        Assert.Null(service.ParentHref);
        Assert.Empty(service.Ancestors);

        Assert.Throws<ArgumentOutOfRangeException>(() => service.Replace(3, new LyraBreadcrumbEntry("x")));
    }

    [Fact]
    public void Service_WithoutResolver_StartsEmptyAndResetGoesBackToTheRouteTrail()
    {
        using var context = new BunitContext();
        context.Services.AddLogging();
        context.Services.AddLyraEuropaBlazor();
        var bare = context.Services.GetRequiredService<LyraBreadcrumbService>();
        Assert.Empty(bare.Items);

        var service = Services.GetRequiredService<LyraBreadcrumbService>();
        Services.GetRequiredService<NavigationManager>().NavigateTo("servers");
        service.Set(new LyraBreadcrumbEntry("Autre"));
        service.Reset();
        Assert.Equal(["Serveurs"], service.Items.Select(entry => entry.Text));
    }

    [Fact]
    public void Header_TitlesItselfWithTheLastCrumb_AndTheTrailUnderItEndsWithThatTitle()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("projects/12/overview");

        var header = Render<LyraPageHeader>();

        Assert.Equal("Overview", header.Find("h1.lyra-page-header__title").TextContent);
        var trail = header.Find(".lyra-page-header__trail nav.lyra-breadcrumb");
        Assert.Equal("Fil d'Ariane", trail.GetAttribute("aria-label"));
        Assert.Equal(["Projets", "12", "Overview"], header.FindAll(".lyra-breadcrumb__item").Select(item => item.TextContent.Trim()));
        Assert.Equal("/projects", header.Find(".lyra-breadcrumb__item a").GetAttribute("href"));
        // The last item is the page itself: the title, not a link, marked as the current page.
        var last = header.FindAll(".lyra-breadcrumb__item")[^1];
        Assert.Empty(last.QuerySelectorAll("a"));
        Assert.Equal("page", last.QuerySelector("span")!.GetAttribute("aria-current"));
        Assert.DoesNotContain("style=", header.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Header_Line1IsTheTitleRow_AndLine2UnderItIsTheTrail()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("projects/12/overview");

        var header = Render<LyraPageHeader>(parameters => parameters.Add(component => component.ShowBack, true));

        var frame = header.Find(".lyra-page-header__frame");
        Assert.Equal(["lyra-page-header__row", "lyra-page-header__trail"], frame.Children.Select(child => child.ClassName));
        Assert.NotNull(frame.Children[0].QuerySelector(".lyra-page-header__back"));
        Assert.NotNull(frame.Children[0].QuerySelector("h1.lyra-page-header__title"));
        Assert.NotNull(frame.Children[1].QuerySelector("nav.lyra-breadcrumb"));
    }

    [Fact]
    public void Header_WithoutAncestors_WritesTheSubtitleOnLine2_AndWithAncestorsUnderTheBlock()
    {
        var service = Services.GetRequiredService<LyraBreadcrumbService>();
        service.Set(new LyraBreadcrumbEntry("Tableau de bord"));

        var alone = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Subtitle, "Vue d'ensemble du parc."));
        Assert.Equal("Vue d'ensemble du parc.", alone.Find(".lyra-page-header__trail .lyra-page-header__trail-text").TextContent);
        Assert.Empty(alone.FindAll(".lyra-page-header__subtitle"));
        Assert.Empty(alone.FindAll("nav"));

        service.Set(new LyraBreadcrumbEntry("Serveurs", "/servers"), new LyraBreadcrumbEntry("srv-01"));
        var nested = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Subtitle, "Machine virtuelle."));
        Assert.Empty(nested.FindAll(".lyra-page-header__trail-text"));
        Assert.Equal("Machine virtuelle.", nested.Find(".lyra-page-header__frame + .lyra-page-header__subtitle").TextContent);
    }

    [Fact]
    public void Title_HasAScrollButtonOnEachSide_AndTheHeaderAttachesTheTitleScroll()
    {
        var module = JSInterop.SetupModule(LyraModules.PageHeader);
        module.SetupVoid("attach", _ => true).SetVoidResult();

        var header = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Title, "Un titre bien trop long pour sa ligne"));

        var row = header.Find(".lyra-page-header__row");
        var start = row.QuerySelector(".lyra-page-header__scroll--start")!;
        var end = row.QuerySelector(".lyra-page-header__scroll--end")!;
        Assert.Equal("Faire défiler le titre vers le début", start.GetAttribute("aria-label"));
        Assert.Equal("Faire défiler le titre vers la fin", end.GetAttribute("aria-label"));
        Assert.Same(row.QuerySelector(".lyra-page-header__title"), start.NextElementSibling);
        Assert.Same(end, row.QuerySelector(".lyra-page-header__title")!.NextElementSibling);
        module.VerifyInvoke("attach");
    }

    [Fact]
    public void MenuContent_PutsAnOverflowMenuAtTheEndOfLine1_OutsideTheFoldedDetails()
    {
        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Serveur")
            .Add(component => component.ActionsContent, builder => builder.AddContent(0, "Modifier"))
            .Add(component => component.MenuContent, builder => builder.AddContent(0, "Dupliquer")));

        var row = header.Find(".lyra-page-header__row");
        var menu = row.Children[^1];
        Assert.Contains("lyra-page-header__menu", menu.ClassList);
        Assert.Contains("lyra-overflow-menu", menu.ClassList);
        Assert.Empty(header.Find(".lyra-page-header__details").QuerySelectorAll(".lyra-overflow-menu"));

        var bare = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Title, "Sans menu"));
        Assert.Empty(bare.FindAll(".lyra-overflow-menu"));
    }

    [Fact]
    public void Header_Plain_IsTheDefault_AndFramedDrawsTheBorderedBlock()
    {
        var plain = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Projets")
            .Add(component => component.ShowTrail, false));
        var framed = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Projets")
            .Add(component => component.ShowTrail, false)
            .Add(component => component.Framed, true));

        Assert.False(framed.Find(".lyra-page-header__frame").ClassList.Contains("lyra-page-header__frame--plain"));
        Assert.True(plain.Find(".lyra-page-header__frame").ClassList.Contains("lyra-page-header__frame--plain"));
    }

    [Fact]
    public void Header_Icon_IsDrawnBeforeTheTitle_AndHiddenFromAssistiveTechnology()
    {
        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Tableau de bord")
            .Add(component => component.ShowTrail, false)
            .Add(component => component.Icon, (RenderFragment)(icon =>
            {
                icon.OpenComponent<LyraIcon>(0);
                icon.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Home);
                icon.CloseComponent();
            })));

        var row = header.Find(".lyra-page-header__row");
        Assert.Equal(["lyra-page-header__icon", "lyra-page-header__scroll", "lyra-page-header__title", "lyra-page-header__scroll"],
            row.Children.Select(child => child.ClassList.First(name => name.StartsWith("lyra-page-header__", StringComparison.Ordinal))));
        Assert.Equal("true", row.Children[0].GetAttribute("aria-hidden"));
        Assert.NotNull(row.Children[0].QuerySelector("svg.lyra-icon"));

        var bare = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Title, "Sans icône"));
        Assert.Empty(bare.FindAll(".lyra-page-header__icon"));

        // The icon box shares the font and line height of the title, and the icon sits on the middle of
        // the capitals through ex and cap units (review point 95).
        Assert.Contains("lyra-heading--h1", row.Children[0].ClassList);
        var icon = ShippedLookTests.Body(".lyra-page-header__icon > *");
        Assert.Equal("calc(0.5ex - 0.5cap)", ShippedLookTests.Value(icon, "inset-block-start"));
        Assert.Equal("middle", ShippedLookTests.Value(icon, "vertical-align"));
        Assert.Equal("var(--lyra-page-header-line)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-page-header .lyra-page-header__icon"), "line-height"));

        // The title scrolls, so it clips at its padding box: the padding leaves the descenders their room
        // and the equal negative margin keeps the line in place.
        var title = ShippedLookTests.Body(".lyra-page-header .lyra-page-header__title");
        Assert.Equal("0.25em", ShippedLookTests.Value(title, "padding-block"));
        Assert.Equal("-0.25em 0", ShippedLookTests.Value(title, "margin"));
    }

    [Fact]
    public async Task Header_ExplicitTitleWins_AndARenamedCrumbRedrawsTheHeader()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("projects/12/overview");
        var service = Services.GetRequiredService<LyraBreadcrumbService>();

        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Vue d'ensemble")
            .Add(component => component.Level, LyraHeadingLevel.H2)
            .Add(component => component.Subtitle, "Le projet en un coup d'oeil."));

        Assert.Equal("Vue d'ensemble", header.Find("h2").TextContent);
        Assert.Equal("Le projet en un coup d'oeil.", header.Find(".lyra-page-header__subtitle").TextContent);

        await header.InvokeAsync(() => service.Replace(1, service.Items[1] with { Text = "Boutique" }));
        header.WaitForAssertion(() => Assert.Contains("Boutique", header.Find(".lyra-page-header__trail").TextContent, StringComparison.Ordinal));
    }

    [Fact]
    public void LoadingCrumb_SitsOnTheLineOfTheOthers()
    {
        // A list item holding the skeleton's grid grew to twice the trail, its slash on top (recette R2-035).
        var crumb = ShippedLookTests.Body(".lyra-page-header__crumb-loading");
        Assert.Equal("inline-flex", ShippedLookTests.Value(crumb, "display"));
        Assert.Equal("center", ShippedLookTests.Value(crumb, "align-items"));
    }

    [Fact]
    public async Task Header_CrumbsStillLoading_ShowPlaceholdersInsteadOfTextOrTitle()
    {
        var service = Services.GetRequiredService<LyraBreadcrumbService>();
        service.Set(new LyraBreadcrumbEntry("Serveurs", "/servers"), new LyraBreadcrumbEntry("Serveur", Loading: true), new LyraBreadcrumbEntry("Vue", Loading: true));

        var header = Render<LyraPageHeader>();

        Assert.Empty(header.FindAll("h1"));
        Assert.Equal("status", header.Find(".lyra-page-header__title-loading").GetAttribute("role"));
        // The ancestors, then the title as last crumb: both still loading show a placeholder.
        var crumbs = header.FindAll(".lyra-breadcrumb__item");
        Assert.Equal(3, crumbs.Count);
        Assert.Contains("lyra-page-header__crumb-loading", crumbs[1].ClassName, StringComparison.Ordinal);
        Assert.Contains("lyra-page-header__crumb-loading", crumbs[2].ClassName, StringComparison.Ordinal);
        Assert.DoesNotContain("Serveur", crumbs[1].TextContent, StringComparison.Ordinal);

        await header.InvokeAsync(() => service.Replace(2, new LyraBreadcrumbEntry("Vue d'ensemble")));
        header.WaitForAssertion(() => Assert.Equal("Vue d'ensemble", header.Find("h1").TextContent));
    }

    [Fact]
    public void Header_Line2IsAlwaysReserved_WithoutAnEmptyLandmark_AndShowTrailOnlyRemovesTheBreadcrumb()
    {
        var service = Services.GetRequiredService<LyraBreadcrumbService>();
        service.Set(new LyraBreadcrumbEntry("Tableau de bord"));

        var header = Render<LyraPageHeader>();
        Assert.Single(header.FindAll(".lyra-page-header__trail"));
        Assert.Empty(header.FindAll("nav"));

        service.Set(new LyraBreadcrumbEntry("Serveurs", "/servers"), new LyraBreadcrumbEntry("srv-01"));
        var bare = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.ShowTrail, false)
            .Add(component => component.Subtitle, "Machine virtuelle."));
        Assert.Single(bare.FindAll(".lyra-page-header__trail"));
        Assert.Empty(bare.FindAll("nav"));
        Assert.Equal("Machine virtuelle.", bare.Find(".lyra-page-header__trail-text").TextContent);
    }

    [Fact]
    public void BackButton_GoesToBackHrefThenToTheNearestLinkedAncestor()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("projects/12/overview");

        var explicitBack = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.ShowBack, true)
            .Add(component => component.BackHref, "/elsewhere"));
        var button = explicitBack.Find(".lyra-page-header__back");
        Assert.Equal("Retour", button.GetAttribute("aria-label"));
        button.Click();
        Assert.EndsWith("/elsewhere", navigation.Uri, StringComparison.Ordinal);

        navigation.NavigateTo("projects/12/overview");
        var trailBack = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.ShowBack, true)
            .Add(component => component.BackLabel, "Revenir au projet"));
        Assert.Equal("Revenir au projet", trailBack.Find(".lyra-page-header__back").GetAttribute("title"));
        trailBack.Find(".lyra-page-header__back").Click();
        Assert.EndsWith("/projects/12", navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void BackButton_WithNowhereToGo_StepsBackInTheBrowserHistory()
    {
        var module = JSInterop.SetupModule(InteropModule);
        module.SetupVoid("historyBack").SetVoidResult();
        Services.GetRequiredService<LyraBreadcrumbService>().Set(new LyraBreadcrumbEntry("Page"));

        var header = Render<LyraPageHeader>(parameters => parameters.Add(component => component.ShowBack, true));
        header.Find(".lyra-page-header__back").Click();

        module.VerifyInvoke("historyBack");
    }

    [Fact]
    public void Details_FoldBehindAToggleThatSaysWhatItControls()
    {
        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Serveur")
            .Add(component => component.Badges, builder => builder.AddContent(0, "En ligne"))
            .Add(component => component.ActionsContent, builder => builder.AddContent(0, "Modifier"))
            .Add(component => component.Filters, builder => builder.AddContent(0, "Filtres")));

        var toggle = header.Find(".lyra-page-header__toggle");
        var details = header.Find(".lyra-page-header__details");
        Assert.Equal(details.Id, toggle.GetAttribute("aria-controls"));
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        Assert.Equal("Voir plus", toggle.GetAttribute("aria-label"));
        Assert.Equal("En ligne", header.Find(".lyra-page-header__badges").TextContent);
        Assert.Equal("Modifier", header.Find(".lyra-page-header__actions").TextContent);
        Assert.Equal("Filtres", header.Find(".lyra-page-header__filters").TextContent);

        toggle.Click();
        // The name stays "Show more"; aria-expanded alone says the details are now shown.
        Assert.Equal("true", header.Find(".lyra-page-header__toggle").GetAttribute("aria-expanded"));
        Assert.Equal("Voir plus", header.Find(".lyra-page-header__toggle").GetAttribute("aria-label"));
        Assert.Contains("lyra-page-header__details--open", header.Find(".lyra-page-header__details").ClassName, StringComparison.Ordinal);

        var plain = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Title, "Sans actions"));
        Assert.Empty(plain.FindAll(".lyra-page-header__toggle"));
        Assert.Empty(plain.FindAll(".lyra-page-header__details"));
    }

    [Fact]
    public void PinnedActionsContent_SitsOnLine1BeforeTheMenu_OutsideTheFoldedDetails()
    {
        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Exécution")
            .Add(component => component.Badges, builder => builder.AddContent(0, "En ligne"))
            .Add(component => component.ActionsContent, builder => builder.AddContent(0, "Modifier"))
            .Add(component => component.PinnedActionsContent, builder => builder.AddMarkupContent(0, "<button id=\"relaunch\">Relancer</button>"))
            .Add(component => component.MenuContent, builder => builder.AddContent(0, "Dupliquer")));

        var row = header.Find(".lyra-page-header__row");
        var pinned = header.Find(".lyra-page-header__pinned");
        Assert.Contains("lyra-page-header__row", pinned.ParentElement!.ClassList);
        Assert.Equal("Relancer", pinned.TextContent);

        // In the DOM: details, then the pinned actions, then the menu, which stays the last of line 1.
        var details = header.Find(".lyra-page-header__details");
        var children = row.Children.ToList();
        var at = children.FindIndex(child => child.ClassList.Contains("lyra-page-header__pinned"));
        Assert.True(at > 0 && at == children.Count - 2, "The pinned actions are the last item of line 1 before the menu.");
        Assert.Contains("lyra-page-header__details", children[at - 1].ClassList);
        Assert.Contains("lyra-page-header__menu", children[at + 1].ClassList);

        // Never inside the fold, whatever its state: the toggle controls the details alone.
        Assert.Empty(details.QuerySelectorAll("#relaunch"));
        Assert.Equal(details.Id, header.Find(".lyra-page-header__toggle").GetAttribute("aria-controls"));
        header.Find(".lyra-page-header__toggle").Click();
        Assert.Empty(header.Find(".lyra-page-header__details").QuerySelectorAll("#relaunch"));
        Assert.Single(header.FindAll(".lyra-page-header__row > .lyra-page-header__pinned #relaunch"));
    }

    [Fact]
    public void PinnedActionsContent_AloneBringsNoToggleAndNoDetails_AndNullRendersNothing()
    {
        var alone = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Exécution")
            .Add(component => component.PinnedActionsContent, builder => builder.AddContent(0, "Relancer")));
        Assert.Empty(alone.FindAll(".lyra-page-header__toggle"));
        Assert.Empty(alone.FindAll(".lyra-page-header__details"));
        Assert.Equal("Relancer", alone.Find(".lyra-page-header__pinned").TextContent);

        var none = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Exécution")
            .Add(component => component.ActionsContent, builder => builder.AddContent(0, "Modifier")));
        Assert.Empty(none.FindAll(".lyra-page-header__pinned"));
    }

    [Fact]
    public void PinnedActionsContent_IsNeverFolded_AndOnlyAPhoneGivesItARowOfItsOwn()
    {
        var css = ShippedLookTests.Css;

        // No rule hides the pinned actions, at any width or in compact mode, and none mirrors them into
        // the data-compact block: the compact mode keeps them at the end of line 1.
        Assert.DoesNotMatch(@"\.lyra-page-header__pinned[^{]*\{[^}]*display: none", css);
        Assert.DoesNotContain("[data-compact] .lyra-page-header__pinned", css, StringComparison.Ordinal);

        // The phone moves them to a row of their own, right-aligned, after the trail (R-26): line 1 lends its
        // items to the frame (display: contents), the trail takes order 1, the pinned actions order 2 and the
        // open details order 3.
        var phone = System.Text.RegularExpressions.Regex.Matches(css, @"@media \(max-width: 39\.99rem\) \{(?<body>(?:[^{}]*\{[^{}]*\})*)\s*\}")
            .Select(match => match.Groups["body"].Value)
            .Single(body => body.Contains(".lyra-page-header__pinned {", StringComparison.Ordinal));
        Assert.Contains(".lyra-page-header__pinned { flex: 1 1 100%; justify-content: flex-end; margin-block-start: var(--lyra-space-xs); margin-inline-start: 0; order: 2; }", phone, StringComparison.Ordinal);
        Assert.Contains(".lyra-page-header__row:has(> .lyra-page-header__pinned) { display: contents; }", phone, StringComparison.Ordinal);
        Assert.Contains(".lyra-page-header__frame:has(.lyra-page-header__pinned) { align-items: center; block-size: auto; column-gap: var(--lyra-space-sm); flex-direction: row; flex-wrap: wrap; }", phone, StringComparison.Ordinal);
        Assert.Contains(".lyra-page-header__frame:has(.lyra-page-header__pinned) > .lyra-page-header__trail { flex: 1 1 100%; order: 1; }", phone, StringComparison.Ordinal);
        Assert.Contains(".lyra-page-header__frame:has(.lyra-page-header__pinned) .lyra-page-header__details--open { order: 3; }", phone, StringComparison.Ordinal);
        Assert.Contains(".lyra-page-header__details--open { flex: 1 1 100%; flex-wrap: wrap; order: 2; }", css, StringComparison.Ordinal);

        // The title takes no content basis in a folded row, so a wrapping row never drops the menu under it.
        Assert.Contains(".lyra-page-header .lyra-page-header__title { flex: 1 1 0; }", css, StringComparison.Ordinal);
    }

    [Fact]
    public void Title_IsReadWholeOnAPhone_WrappingOntoAsManyLinesAsItNeeds()
    {
        var css = ShippedLookTests.Css;
        var phone = System.Text.RegularExpressions.Regex.Matches(css, @"@media \(max-width: 39\.99rem\) \{(?<body>(?:[^{}]*\{[^{}]*\})*)\s*\}")
            .Select(match => match.Groups["body"].Value)
            .Single(body => body.Contains("white-space: normal", StringComparison.Ordinal) && body.Contains(".lyra-page-header__row", StringComparison.Ordinal));

        // The title wraps, a single very long word included, and clips nothing: no text is left to scroll to,
        // so the script marks neither side and no chevron shows.
        var title = System.Text.RegularExpressions.Regex.Match(phone, @"\.lyra-page-header \.lyra-page-header__title \{(?<body>[^{}]*)\}").Groups["body"].Value;
        Assert.Equal("normal", ShippedLookTests.Value(title, "white-space"));
        Assert.Equal("anywhere", ShippedLookTests.Value(title, "overflow-wrap"));
        Assert.Equal("visible", ShippedLookTests.Value(title, "overflow"));
        // A title of one line stays where it was: the box is as tall as line 1, borders and padding included,
        // and its one line is never taller, whatever the size of the heading.
        Assert.Equal("var(--lyra-page-header-line)", ShippedLookTests.Value(title, "min-block-size"));
        Assert.Equal("border-box", ShippedLookTests.Value(title, "box-sizing"));
        Assert.Equal("min(1.25em, var(--lyra-page-header-line))", ShippedLookTests.Value(title, "line-height"));
        Assert.Equal("0", ShippedLookTests.Value(title, "padding-block"));

        // Trimmed to its capitals, its box is never taller than a button: with pinned actions the row has no box,
        // so a taller title would push line 1 and the block down (measured by the probe, overlays.mjs).
        var trimmed = System.Text.RegularExpressions.Regex.Match(css, @"@supports \(text-box: trim-both cap alphabetic\) \{\s*@media \(max-width: 39\.99rem\) \{\s*\.lyra-page-header \.lyra-page-header__title \{(?<body>[^{}]*)\}");
        Assert.True(trimmed.Success);
        Assert.Equal("0", ShippedLookTests.Value(trimmed.Groups["body"].Value, "min-block-size"));
        Assert.Equal("min(0.25em, calc((var(--lyra-control-height) - 1cap) / 2))", ShippedLookTests.Value(trimmed.Groups["body"].Value, "padding-block"));
        Assert.True(trimmed.Index > css.IndexOf("overflow-wrap: anywhere; padding-block", StringComparison.Ordinal));

        // Line 1 and the block grow with the title instead of keeping their fixed height.
        Assert.Contains(".lyra-page-header__frame { block-size: auto; }", phone, StringComparison.Ordinal);
        Assert.Contains(".lyra-page-header__row { block-size: auto; min-block-size: var(--lyra-page-header-line); }", phone, StringComparison.Ordinal);

        // It comes after the rules that keep the title on one line, which it has to override.
        Assert.True(css.IndexOf("overflow-wrap: anywhere; padding-block", StringComparison.Ordinal) > css.IndexOf("text-box: trim-both cap alphabetic; translate", StringComparison.Ordinal));
    }

    [Fact]
    public void Details_FoldAtAnyWidthOnceTheBlockIsMarkedCompact_WithEveryRuleOfThePhoneFold()
    {
        var css = ShippedLookTests.Css;
        var phone = System.Text.RegularExpressions.Regex.Matches(css, @"@media \(max-width: 39\.99rem\) \{(?<body>(?:[^{}]*\{[^{}]*\})*)\s*\}")
            .Select(match => match.Groups["body"].Value)
            .Single(body => body.Contains(".lyra-page-header__toggle", StringComparison.Ordinal));
        var rules = System.Text.RegularExpressions.Regex.Matches(phone, @"(?<selector>[^{}]+?)\s*\{\s*(?<declarations>[^{}]*?)\s*\}")
            .Select(match => (Selector: match.Groups["selector"].Value.Trim(), Declarations: match.Groups["declarations"].Value))
            .ToList();
        Assert.Contains(rules, rule => rule.Selector == ".lyra-page-header__toggle");

        // lyra-page-header.js marks the frame data-compact when line 1 has no room for the badges and
        // actions: each rule of the phone fold then applies at any width, keyed on that attribute.
        foreach (var (selector, declarations) in rules)
        {
            var compact = selector.StartsWith(".lyra-page-header__frame", StringComparison.Ordinal)
                ? selector.Insert(".lyra-page-header__frame".Length, "[data-compact]")
                : ".lyra-page-header__frame[data-compact] " + (selector.StartsWith(".lyra-page-header .", StringComparison.Ordinal)
                    ? selector[".lyra-page-header ".Length..]
                    : selector);
            Assert.Contains($"{compact} {{ {declarations} }}", css, StringComparison.Ordinal);
        }

        // The "⋮" menu is never folded, compact or not.
        Assert.DoesNotMatch(@"\.lyra-page-header__menu[^{]*\{[^}]*display: none", css);
    }

    [Fact]
    public void CompactScript_MeasuresLine1Unfolded_AndWritesTheAttributeOnly()
    {
        var script = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "lyra-page-header.js"));

        Assert.Contains("frame.removeAttribute('data-compact')", script, StringComparison.Ordinal);
        Assert.Contains("frame.toggleAttribute('data-compact', crowded)", script, StringComparison.Ordinal);
        Assert.Contains("new ResizeObserver(queue)", script, StringComparison.Ordinal);
        // Strict CSP: the module toggles attributes; it writes no style of its own.
        Assert.DoesNotContain(".style", script, StringComparison.Ordinal);
        Assert.DoesNotContain("'style'", script, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Header_Disposed_DetachesTheScriptFromItsFrame()
    {
        var module = JSInterop.SetupModule(LyraModules.PageHeader);
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Serveur")
            .Add(component => component.ActionsContent, builder => builder.AddContent(0, "Modifier")));
        var attached = module.VerifyInvoke("attach").Arguments[0];

        await DisposeComponentsAsync();

        Assert.Equal(attached, module.VerifyInvoke("detach").Arguments[0]);
    }

    [Theory]
    [InlineData("fr-FR", "Retour", "Voir plus")]
    [InlineData("en-US", "Back", "Show more")]
    public void Header_DefaultsFollowTheUiCulture(string cultureName, string back, string toggle)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var header = Render<LyraPageHeader>(parameters => parameters
                .Add(component => component.Title, "Page")
                .Add(component => component.ShowBack, true)
                .Add(component => component.ActionsContent, builder => builder.AddContent(0, "Action")));

            Assert.Equal(back, header.Find(".lyra-page-header__back").GetAttribute("aria-label"));
            Assert.Equal(toggle, header.Find(".lyra-page-header__toggle").GetAttribute("aria-label"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void StepsItem_WithAnExternalPanel_RendersNoPanelOfItsOwnAndControlsThatOne()
    {
        var item = Render<LyraStepsItem>(parameters => parameters
            .Add(component => component.Index, 0)
            .Add(component => component.Title, "Début")
            .AddCascadingValue(new LyraStepsSharedPanel("corps-assistant")));

        Assert.Equal("corps-assistant", item.Find("button").GetAttribute("aria-controls"));
        Assert.Empty(item.FindAll("section"));
    }

    /// <summary>A host resolver: each segment is a crumb linking to its own path, the first ones named.</summary>
    private sealed class RouteResolver : ILyraBreadcrumbResolver
    {
        public IReadOnlyList<LyraBreadcrumbEntry> Resolve(string relativePath)
        {
            if (relativePath.Length == 0)
            {
                return [new LyraBreadcrumbEntry("Accueil")];
            }

            var segments = relativePath.Split('/');
            return
            [
                .. segments.Select((segment, index) => new LyraBreadcrumbEntry(
                    segment switch
                    {
                        "projects" => "Projets",
                        "servers" => "Serveurs",
                        "overview" => "Overview",
                        _ => segment
                    },
                    "/" + string.Join('/', segments.Take(index + 1))))
            ];
        }
    }
}
