using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The layout requests of the recette: the navigation tile (R-036), the settings tiles two
/// per row (R-060) and the sidebar toggle the header places itself (R-037).
/// </summary>
public sealed class NavTileAndSettingsPairTests : LyraBunitContext
{
    [Fact]
    public void ANavTile_IsOneRealLink_WithItsIconOnATintedSquare_AndItsTone()
    {
        var tile = Render<LyraNavTile>(parameters => parameters
            .Add(component => component.Href, "/admin/users")
            .Add(component => component.Title, "Utilisateurs")
            .Add(component => component.Description, "Comptes et rôles")
            .Add(component => component.Tone, LyraTone.Success)
            .Add(component => component.Icon, (RenderFragment)(builder => builder.AddMarkupContent(0, "<svg class=\"lyra-icon\"></svg>"))));

        var link = tile.Find("a.lyra-nav-tile");
        Assert.Equal("/admin/users", link.GetAttribute("href"));
        Assert.Contains("lyra-nav-tile--success", link.ClassList);
        Assert.Equal("true", tile.Find(".lyra-nav-tile__icon").GetAttribute("aria-hidden"));
        Assert.Equal("Utilisateurs", tile.Find(".lyra-nav-tile__title").TextContent);
        Assert.Equal("Comptes et rôles", tile.Find(".lyra-nav-tile__description").TextContent);
        // Hovered (recette R-58), the border, the background and the shadow take the tone, visible on a dark theme
        // too; no rule of the tile moves it.
        var hover = ShippedLookTests.Body(".lyra-nav-tile:hover:not(.lyra-nav-tile--disabled)");
        Assert.Equal("var(--lyra-shadow-md)", ShippedLookTests.Value(hover, "box-shadow"));
        Assert.Equal("color-mix(in srgb, var(--lyra-nav-tile-tone) 55%, var(--lyra-color-border))", ShippedLookTests.Value(hover, "border-color"));
        Assert.Equal("color-mix(in srgb, var(--lyra-nav-tile-tone) 7%, var(--lyra-card-background, var(--lyra-color-surface)))", ShippedLookTests.Value(hover, "background"));
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.StartsWith(".lyra-nav-tile", StringComparison.Ordinal) && rule.Body.Contains("transform", StringComparison.Ordinal));
    }

    [Fact]
    public void ADisabledNavTile_IsNotALink_IsAnnouncedAsUnavailable_AndKeepsItsContentAndClasses()
    {
        var tile = Render<LyraNavTile>(parameters => parameters
            .Add(component => component.Href, "/admin/users")
            .Add(component => component.Title, "Utilisateurs")
            .Add(component => component.Description, "Rien à examiner")
            .Add(component => component.DoubleWidth, true)
            .Add(component => component.Disabled, true));

        var root = tile.Find(".lyra-nav-tile");
        Assert.False(root.HasAttribute("href"));
        Assert.DoesNotContain("/admin/users", tile.Markup, StringComparison.Ordinal);
        Assert.False(root.HasAttribute("tabindex"));
        Assert.Equal("true", root.GetAttribute("aria-disabled"));
        Assert.Equal("link", root.GetAttribute("role"));
        Assert.Contains("lyra-nav-tile--disabled", root.ClassList);
        Assert.Contains("lyra-tile--double", root.ClassList);
        Assert.Equal("Utilisateurs", tile.Find(".lyra-nav-tile__title").TextContent);
        Assert.Equal("Rien à examiner", tile.Find(".lyra-nav-tile__description").TextContent);

        // Attenuated as the other disabled surfaces are, with no hover lift and no change of size.
        var disabled = ShippedLookTests.Body(".lyra-nav-tile--disabled");
        Assert.Equal("0.55", ShippedLookTests.Value(disabled, "opacity"));
        Assert.Equal("not-allowed", ShippedLookTests.Value(disabled, "cursor"));
        Assert.DoesNotContain("padding", disabled, StringComparison.Ordinal);
        Assert.DoesNotContain("block-size", disabled, StringComparison.Ordinal);
        // A disabled tile has no hover at all: every hover rule of the tile (the base one, the tinted one) excludes it.
        var hovers = ShippedLookTests.Rules().Where(rule => rule.Selector.StartsWith(".lyra-nav-tile", StringComparison.Ordinal) && rule.Selector.Contains(":hover", StringComparison.Ordinal)).Select(rule => rule.Selector).ToList();
        Assert.Equal([".lyra-nav-tile:hover:not(.lyra-nav-tile--disabled)", ".lyra-nav-tile--tinted:is(:hover, :focus-visible):not(.lyra-nav-tile--disabled)"], hovers);
        Assert.All(hovers, selector => Assert.EndsWith(":not(.lyra-nav-tile--disabled)", selector, StringComparison.Ordinal));
    }

    [Fact]
    public void AnEnabledNavTile_KeepsItsHref_AndHasNoDisabledMarkers()
    {
        var tile = Render<LyraNavTile>(parameters => parameters
            .Add(component => component.Href, "/admin/users")
            .Add(component => component.Title, "Utilisateurs"));

        var root = tile.Find(".lyra-nav-tile");
        Assert.Equal("/admin/users", root.GetAttribute("href"));
        Assert.False(root.HasAttribute("aria-disabled"));
        Assert.False(root.HasAttribute("role"));
        Assert.DoesNotContain("lyra-nav-tile--disabled", root.ClassList);
    }

    [Fact]
    public void ADisabledNavTile_StillRejectsAnActiveUriScheme()
    {
        Assert.Throws<InvalidOperationException>(() =>
            Render<LyraNavTile>(parameters => parameters
                .Add(component => component.Href, "javascript:alert(1)")
                .Add(component => component.Title, "X")
                .Add(component => component.Disabled, true)));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    public void ANavTile_RejectsActiveUriSchemes_LikeEveryLinkOfThePackage(string href)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            Render<LyraNavTile>(parameters => parameters.Add(component => component.Href, href).Add(component => component.Title, "Piège")));

        Assert.Contains("URI scheme", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANavTile_WithoutDescription_NorIcon_StaysALinkWithItsTitle()
    {
        var tile = Render<LyraNavTile>(parameters => parameters.Add(component => component.Href, "/aide").Add(component => component.Title, "Aide"));

        Assert.Contains("lyra-nav-tile--accent", tile.Find("a").ClassList);
        Assert.Empty(tile.FindAll(".lyra-nav-tile__icon, .lyra-nav-tile__description"));
    }

    [Fact]
    public void ANavTile_WithoutFitTitle_HasNoFitClass()
    {
        var tile = Render<LyraNavTile>(parameters => parameters.Add(component => component.Href, "/aide").Add(component => component.Title, "Aide"));

        Assert.DoesNotContain(tile.Find("a").ClassList, name => name.StartsWith("lyra-nav-tile--fit", StringComparison.Ordinal));
    }

    [Fact]
    public void ANavTile_WithoutAlignments_CarriesNoAlignmentClass()
    {
        var tile = Render<LyraNavTile>(parameters => parameters.Add(component => component.Href, "/aide").Add(component => component.Title, "Aide"));

        Assert.DoesNotContain(tile.Find("a").ClassList, name => name.StartsWith("lyra-nav-tile--icon-", StringComparison.Ordinal)
            || name.StartsWith("lyra-nav-tile--title-", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(LyraAlignment.Start, LyraAlignment.Center, "lyra-nav-tile--icon-start", "lyra-nav-tile--title-center")]
    [InlineData(LyraAlignment.Center, LyraAlignment.End, "lyra-nav-tile--icon-center", "lyra-nav-tile--title-end")]
    [InlineData(LyraAlignment.End, LyraAlignment.Start, "lyra-nav-tile--icon-end", "lyra-nav-tile--title-start")]
    [InlineData(LyraAlignment.Stretch, LyraAlignment.Stretch, "lyra-nav-tile--icon-start", "lyra-nav-tile--title-start")]
    public void ANavTile_CarriesItsIconAndTitleAlignments_Apart_AlongsideFitTitle(LyraAlignment icon, LyraAlignment title, string iconClass, string titleClass)
    {
        var tile = Render<LyraNavTile>(parameters => parameters
            .Add(component => component.Href, "/aide")
            .Add(component => component.Title, "Environnements")
            .Add(component => component.FitTitle, true)
            .Add(component => component.IconAlign, icon)
            .Add(component => component.TitleAlign, title));

        var classes = tile.Find("a").ClassList;
        Assert.Contains(iconClass, classes);
        Assert.Contains(titleClass, classes);
        Assert.Contains("lyra-nav-tile--fit-16", classes);
        Assert.Null(tile.Find("a").GetAttribute("style"));
    }

    [Theory]
    [InlineData("Aide", "lyra-nav-tile--fit-8")]
    [InlineData("Environnements", "lyra-nav-tile--fit-16")]
    [InlineData("Bibliothèques partagées", "lyra-nav-tile--fit-24")]
    [InlineData("Un titre vraiment très long qui dépasse tous les paliers de la tuile", "lyra-nav-tile--fit-48")]
    public void ANavTile_WithFitTitle_CarriesTheFitClass_OfTheLengthStepOfItsTitle(string title, string expectedClass)
    {
        var tile = Render<LyraNavTile>(parameters => parameters
            .Add(component => component.Href, "/aide")
            .Add(component => component.Title, title)
            .Add(component => component.FitTitle, true));

        var link = tile.Find("a");
        Assert.Contains("lyra-nav-tile--fit", link.ClassList);
        Assert.Contains(expectedClass, link.ClassList);
        Assert.Null(link.GetAttribute("style"));
        Assert.Null(tile.Find(".lyra-nav-tile__title").GetAttribute("style"));
    }

    [Fact]
    public void ANavTile_WithFitTitle_AndANullTitle_CarriesTheSmallestStep()
    {
        var tile = Render<LyraNavTile>(parameters => parameters
            .Add(component => component.Href, "/aide")
            .Add(component => component.Title, null!)
            .Add(component => component.FitTitle, true));

        var link = tile.Find("a");
        Assert.Contains("lyra-nav-tile--fit-8", link.ClassList);
        Assert.Equal(string.Empty, tile.Find(".lyra-nav-tile__title").TextContent);
    }

    [Fact]
    public void TheFitTitleRules_FitOnOneLine_WithoutBreakingAWord_AndAlignLeft()
    {
        var tile = ShippedLookTests.Body(".lyra-nav-tile--fit");
        Assert.Equal("inline-size", ShippedLookTests.Value(tile, "container-type"));
        Assert.Equal("flex-start", ShippedLookTests.Value(tile, "align-items"));
        Assert.Equal("start", ShippedLookTests.Value(tile, "text-align"));
        var title = ShippedLookTests.Body(".lyra-nav-tile--fit .lyra-nav-tile__title");
        Assert.Equal("nowrap", ShippedLookTests.Value(title, "white-space"));
        Assert.Equal("normal", ShippedLookTests.Value(title, "overflow-wrap"));
        Assert.Equal("none", ShippedLookTests.Value(title, "hyphens"));
        Assert.Equal("ellipsis", ShippedLookTests.Value(title, "text-overflow"));
        Assert.Contains("cqi", ShippedLookTests.Value(title, "font-size"), StringComparison.Ordinal);
    }

    [Fact]
    public void APairedSection_SetsItsTilesTwoPerRow_AndAFullWidthTileTakesTheRow()
    {
        var section = Render<LyraSettingsSection>(parameters => parameters
            .Add(component => component.Title, "Général")
            .Add(component => component.Paired, true)
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraSettingsTile>(0);
                builder.AddComponentParameter(1, nameof(LyraSettingsTile.Title), "Dossier");
                builder.AddComponentParameter(2, nameof(LyraSettingsTile.FullWidth), true);
                builder.CloseComponent();
                builder.OpenComponent<LyraSettingsTile>(3);
                builder.AddComponentParameter(4, nameof(LyraSettingsTile.Title), "Démarrage");
                builder.CloseComponent();
            })));

        Assert.Contains("lyra-settings-section--paired", section.Find(".lyra-settings-section").ClassList);
        var tiles = section.FindAll(".lyra-settings-tile");
        Assert.Contains("lyra-settings-tile--full", tiles[0].ClassList);
        Assert.DoesNotContain("lyra-settings-tile--full", tiles[1].ClassList);
        var grid = ShippedLookTests.Body(".lyra-settings-section--paired > .lyra-card__body");
        Assert.Contains("max(24rem", ShippedLookTests.Value(grid, "grid-template-columns"), StringComparison.Ordinal);
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.Contains("lyra-settings-section", StringComparison.Ordinal) && rule.Body.Contains("max-inline-size", StringComparison.Ordinal));

        var plain = Render<LyraSettingsSection>(parameters => parameters.Add(component => component.Title, "Affichage"));
        Assert.DoesNotContain("lyra-settings-section--paired", plain.Find(".lyra-settings-section").ClassList);
    }

    [Fact]
    public void TheHeader_PlacesTheSidebarToggleItselfAtItsStart_BeforeTheBrand()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Boutique")
            .Add(component => component.SidebarToggle, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraSidebarToggle>(0);
                builder.AddComponentParameter(1, nameof(LyraSidebarToggle.Controls), "app-sidebar");
                builder.CloseComponent();
            }))
            .AddChildContent("<div class=\"header-bar\">actions</div>"));

        var children = header.Find("header").Children;
        Assert.Contains("lyra-sidebar-toggle", children[0].ClassList);
        Assert.Contains("lyra-header__brand", children[1].ClassList);
        // A direct child of the header: the compensation of the header's own padding is the only one.
        Assert.Contains("lyra-header__brand", children[0].NextElementSibling!.ClassList);
    }
}
