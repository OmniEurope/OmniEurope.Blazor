using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The detail shell, the empty state, the sign-in shell, the return address and the description list.</summary>
public sealed class PageLayoutTests : LyraBunitContext
{
    [Fact]
    public void DetailShell_WhileLoading_PaintsTheHeaderAndKeepsTheContentMountedButHidden()
    {
        var shell = RenderShell(LyraDetailState.Loading);

        Assert.Equal("true", shell.Find(".lyra-detail-shell").GetAttribute("aria-busy"));
        Assert.Equal("En-tête", shell.Find(".host-header").TextContent);
        Assert.Equal("status", shell.Find(".lyra-detail-shell__loading").GetAttribute("role"));
        // Mounted, so a child that starts the load from its own lifecycle does start it.
        var content = shell.Find(".lyra-detail-shell__content");
        Assert.True(content.HasAttribute("hidden"));
        Assert.Equal("Contenu", content.TextContent);
        Assert.DoesNotContain("style=", shell.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DetailShell_OnceFound_ShowsHeaderAndContentWithoutPlaceholder()
    {
        var shell = RenderShell(LyraDetailState.Found);

        Assert.Null(shell.Find(".lyra-detail-shell").GetAttribute("aria-busy"));
        Assert.Single(shell.FindAll(".host-header"));
        Assert.Empty(shell.FindAll(".lyra-detail-shell__loading"));
        Assert.False(shell.Find(".lyra-detail-shell__content").HasAttribute("hidden"));
    }

    [Fact]
    public void DetailShell_NotFound_ReplacesTheHeaderWithAWayBack()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var shell = RenderShell(LyraDetailState.NotFound, parameters => parameters
            .Add(component => component.BackHref, "/servers")
            .Add(component => component.BackText, "Retour aux serveurs")
            .Add(component => component.NotFoundDescription, "Le serveur a été retiré."));

        Assert.Empty(shell.FindAll(".host-header"));
        Assert.Equal("Élément introuvable", shell.Find(".lyra-detail-shell__not-found h2").TextContent);
        Assert.Equal("Le serveur a été retiré.", shell.Find(".lyra-empty-state__description").TextContent);
        Assert.True(shell.Find(".lyra-detail-shell__content").HasAttribute("hidden"));

        var back = shell.Find(".lyra-detail-shell__not-found button");
        Assert.Contains("Retour aux serveurs", back.TextContent, StringComparison.Ordinal);
        back.Click();
        Assert.EndsWith("/servers", navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public void DetailShell_CustomNotFoundAndLoadingContent_ReplaceTheDefaults()
    {
        var loading = RenderShell(LyraDetailState.Loading, parameters => parameters
            .Add(component => component.LoadingContent, builder => builder.AddMarkupContent(0, "<p class=\"host-loading\">Patience</p>")));
        Assert.Single(loading.FindAll(".host-loading"));
        Assert.Empty(loading.FindAll(".lyra-detail-shell__loading"));

        var missing = RenderShell(LyraDetailState.NotFound, parameters => parameters
            .Add(component => component.NotFoundTitle, "Projet introuvable")
            .Add(component => component.NotFoundContent, builder => builder.AddMarkupContent(0, "<p class=\"host-missing\">Absent</p>")));
        Assert.Single(missing.FindAll(".host-missing"));
        Assert.Empty(missing.FindAll(".lyra-empty-state"));
    }

    [Fact]
    public void StatTile_WithoutOnClick_IsAPlainBlockWithValueLabelAndDetail()
    {
        var tile = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Value, "12,4 k")
            .Add(component => component.Title, "Tokens aujourd'hui")
            .Add(component => component.Detail, "Réinitialisation à 18:00")
            .Add(component => component.Icon, (RenderFragment)(icon =>
            {
                icon.OpenComponent<LyraIcon>(0);
                icon.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Database);
                icon.CloseComponent();
            })));

        var root = tile.Find(".lyra-stat-tile");
        Assert.Equal("DIV", root.TagName);
        Assert.Empty(tile.FindAll("button"));
        Assert.Equal("true", tile.Find(".lyra-stat-tile__icon").GetAttribute("aria-hidden"));
        Assert.Equal("12,4 k", tile.Find(".lyra-stat-tile__value").TextContent);
        Assert.Equal("Tokens aujourd'hui", tile.Find(".lyra-stat-tile__label").TextContent);
        Assert.Equal("Réinitialisation à 18:00", tile.Find(".lyra-stat-tile__detail").TextContent);
        Assert.DoesNotContain("style=", tile.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StatTile_WithOnClick_IsOneNamedButton_AndOmitsAMissingDetail()
    {
        var clicks = 0;
        var tile = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Value, "83 %")
            .Add(component => component.Title, "Hebdomadaire")
            .Add(component => component.OnClick, () => clicks++));

        var button = tile.Find("button.lyra-stat-tile.lyra-stat-tile--action");
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal("Hebdomadaire : 83 %", button.GetAttribute("aria-label"));
        Assert.Empty(tile.FindAll(".lyra-stat-tile__detail"));
        Assert.Empty(tile.FindAll(".lyra-stat-tile__icon"));

        button.Click();
        Assert.Equal(1, clicks);

        // Without a value, the label alone names the button.
        var named = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Title, "Tokens")
            .Add(component => component.OnClick, () => { }));
        Assert.Equal("Tokens", named.Find("button").GetAttribute("aria-label"));
    }

    [Fact]
    public void EmptyState_DefaultsToADecorativeTrayAndAParagraphTitle()
    {
        var empty = Render<LyraEmptyState>(parameters => parameters
            .Add(component => component.Title, "Aucun projet")
            .Add(component => component.Description, "Créez le premier.")
            .Add(component => component.ActionsContent, builder => builder.AddMarkupContent(0, "<button type=\"button\">Créer</button>")));

        Assert.Equal("true", empty.Find(".lyra-empty-state__icon").GetAttribute("aria-hidden"));
        Assert.Single(empty.FindAll(".lyra-empty-state__icon svg.lyra-icon"));
        Assert.Equal("P", empty.Find(".lyra-empty-state__title").TagName);
        Assert.Equal("Aucun projet", empty.Find(".lyra-empty-state__title").TextContent);
        Assert.Equal("Créez le premier.", empty.Find(".lyra-empty-state__description").TextContent);
        Assert.Equal("Créer", empty.Find(".lyra-empty-state__actions button").TextContent);
    }

    [Fact]
    public void EmptyState_LevelMakesTheTitleAHeading_AndNothingIsWrittenForMissingText()
    {
        var heading = Render<LyraEmptyState>(parameters => parameters
            .Add(component => component.Title, "Aucun résultat")
            .Add(component => component.Level, LyraHeadingLevel.H3)
            .Add(component => component.Icon, builder => builder.AddMarkupContent(0, "<i class=\"host-icon\"></i>")));
        Assert.Equal("H3", heading.Find(".lyra-empty-state__title").TagName);
        Assert.Single(heading.FindAll(".host-icon"));
        Assert.Empty(heading.FindAll("svg"));

        var bare = Render<LyraEmptyState>();
        Assert.Empty(bare.FindAll(".lyra-empty-state__title"));
        Assert.Empty(bare.FindAll(".lyra-empty-state__description"));
        Assert.Empty(bare.FindAll(".lyra-empty-state__actions"));
    }

    [Theory]
    [InlineData("fr-FR", "Connexion")]
    [InlineData("en-US", "Sign in")]
    public void LoginShell_NamesItsCardByTheTitleAndPlacesLogoFormAndFooter(string cultureName, string defaultTitle)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var shell = Render<LyraLoginShell>(parameters => parameters
                .Add(component => component.Description, "Espace d'administration")
                .Add(component => component.Logo, builder => builder.AddMarkupContent(0, "<img src=\"logo.svg\" alt=\"Logo\" />"))
                .Add(component => component.ChildContent, builder => builder.AddMarkupContent(0, "<form class=\"host-form\"></form>"))
                .Add(component => component.FooterContent, builder => builder.AddContent(0, "Version 2.4")));

            var title = shell.Find("h1.lyra-login-shell__title");
            Assert.Equal(defaultTitle, title.TextContent);
            Assert.Equal(title.Id, shell.Find(".lyra-login-shell__card").GetAttribute("aria-labelledby"));
            Assert.Single(shell.FindAll(".lyra-login-shell__logo img"));
            Assert.Equal("Espace d'administration", shell.Find(".lyra-login-shell__description").TextContent);
            Assert.Single(shell.FindAll(".lyra-card__body .host-form"));
            Assert.Equal("Version 2.4", shell.Find(".lyra-card__footer").TextContent);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void LoginShell_WithoutLogoOrFooter_RendersNeither()
    {
        var shell = Render<LyraLoginShell>(parameters => parameters
            .Add(component => component.Title, "Identification")
            .Add(component => component.Level, LyraHeadingLevel.H2));

        Assert.Equal("Identification", shell.Find("h2").TextContent);
        Assert.Empty(shell.FindAll(".lyra-login-shell__logo"));
        Assert.Empty(shell.FindAll(".lyra-card__footer"));
    }

    [Theory]
    [InlineData("/projects/12", true)]
    [InlineData("/go?to=https://example.org", true)]
    [InlineData("/", true)]
    [InlineData("//evil.example", false)]
    [InlineData("/\\evil.example", false)]
    [InlineData("https://evil.example", false)]
    [InlineData("/https://evil.example", false)]
    [InlineData("projects/12", false)]
    [InlineData("/a\tb", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ReturnUrl_AcceptsOnlyPathsOfTheApplication(string? url, bool local)
    {
        Assert.Equal(local, LyraReturnUrl.IsLocal(url));
    }

    [Fact]
    public void ReturnUrl_ResolvesAndAppendsOnlyALocalAddress()
    {
        Assert.False(LyraReturnUrl.IsLocal("/" + new string('a', 2048)));
        Assert.Equal("/projects/12?tab=logs", LyraReturnUrl.Resolve("/projects/12?tab=logs"));
        Assert.Equal("/", LyraReturnUrl.Resolve("//evil.example"));
        Assert.Equal("/home", LyraReturnUrl.Resolve(null, "/home"));

        Assert.Equal("/login?returnUrl=%2Fprojects%2F12%3Ftab%3Dlogs", LyraReturnUrl.Append("/login", "/projects/12?tab=logs"));
        Assert.Equal("/login?x=1&next=%2Fa", LyraReturnUrl.Append("/login?x=1", "/a", "next"));
        Assert.Equal("/login", LyraReturnUrl.Append("/login", "https://evil.example"));
    }

    [Fact]
    public void DescriptionList_PairsEachValueWithItsLabelInTheColumnsAsked()
    {
        var list = Render<LyraDescriptionList>(parameters => parameters
            .Add(component => component.Columns, 2)
            .AddChildContent<LyraDescriptionItem>(item => item
                .Add(component => component.Term, "Adresse IP")
                .Add(component => component.ActionsContent, builder => builder.AddMarkupContent(0, "<button type=\"button\">Copier</button>"))
                .AddChildContent("10.0.4.21")));

        var root = list.Find("dl");
        Assert.Contains("lyra-description-list--columns-2", root.ClassName, StringComparison.Ordinal);
        var item = list.Find("dl > div.lyra-description-list__item");
        Assert.Equal("Adresse IP", item.QuerySelector("dt")!.TextContent);
        Assert.Equal("10.0.4.21", item.QuerySelector("dd .lyra-description-list__content")!.TextContent);
        Assert.Equal("Copier", item.QuerySelector("dd .lyra-description-list__actions button")!.TextContent);
    }

    [Fact]
    public void DescriptionList_GivesTheLabelsTheLongestWidth_AndTheValuesTheRoomLeft()
    {
        var styles = StylesheetSource.Read();

        // Two tracks per column shared by its items: a value no longer wraps beside a label holding 40% of
        // the column for three words. The layout itself, at 1280 and 375 px, is the scripts probe's.
        Assert.Contains("grid-template-columns: repeat(var(--lyra-description-columns, 1), fit-content(calc(40% / var(--lyra-description-columns, 1))) minmax(0, 1fr));", styles, StringComparison.Ordinal);
        Assert.Matches(@"\.lyra-description-list__item \{[^}]*grid-column: span 2; grid-template-columns: subgrid;", styles);
        Assert.Contains(".lyra-description-list { --lyra-description-columns: 1; }", styles, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 3)]
    [InlineData(9, 4)]
    public void DescriptionList_KeepsTheColumnCountBetweenOneAndFour(int asked, int rendered)
    {
        var list = Render<LyraDescriptionList>(parameters => parameters
            .Add(component => component.Columns, asked)
            .AddChildContent<LyraDescriptionItem>(item => item.Add(component => component.Term, "Nom")));

        Assert.Contains($"lyra-description-list--columns-{rendered}", list.Find("dl").ClassName, StringComparison.Ordinal);
        Assert.Empty(list.FindAll(".lyra-description-list__actions"));
    }

    [Fact]
    public void DescriptionList_IsResponsiveByDefault_AndCanStayBesideItsLabelsWhenAsked()
    {
        var responsive = Render<LyraDescriptionList>(parameters => parameters
            .AddChildContent<LyraDescriptionItem>(item => item.Add(component => component.Term, "Statut")));
        var fixedList = Render<LyraDescriptionList>(parameters => parameters
            .Add(component => component.Responsive, false)
            .Add(component => component.Columns, 2)
            .AddChildContent<LyraDescriptionItem>(item => item.Add(component => component.Term, "Statut")));

        Assert.Contains("lyra-description-list--responsive", responsive.Find("dl").ClassName, StringComparison.Ordinal);
        Assert.DoesNotContain("lyra-description-list--responsive", fixedList.Find("dl").ClassName, StringComparison.Ordinal);
        Assert.Contains("lyra-description-list--columns-2", fixedList.Find("dl").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptionList_StacksBelowThirtyRemOfItsOwnWidth_AndCentresEachLabelOnItsValueAbove()
    {
        var styles = StylesheetSource.Read();

        // A container query on the list itself, named so a nested non-responsive list is never restyled; the
        // stacking and the centring are measured in a real browser by the scripts probe.
        Assert.Contains(".lyra-description-list--responsive { container: lyra-description-list / inline-size; }", styles, StringComparison.Ordinal);
        Assert.Matches(@"@container lyra-description-list \(width < 30rem\) \{\s*\.lyra-description-list--responsive > \.lyra-description-list__item \{ align-items: start; grid-column: 1 / -1; grid-template-columns: minmax\(0, 1fr\);", styles);
        Assert.Matches(@"\.lyra-description-list__item \{ align-items: center;", styles);
    }

    private IRenderedComponent<LyraDetailShell> RenderShell(
        LyraDetailState state,
        Action<ComponentParameterCollectionBuilder<LyraDetailShell>>? configure = null) =>
        Render<LyraDetailShell>(parameters =>
        {
            parameters
                .Add(component => component.State, state)
                .Add(component => component.HeaderContent, builder => builder.AddMarkupContent(0, "<div class=\"host-header\">En-tête</div>"))
                .Add(component => component.ChildContent, builder => builder.AddContent(0, "Contenu"));
            configure?.Invoke(parameters);
        });
}
