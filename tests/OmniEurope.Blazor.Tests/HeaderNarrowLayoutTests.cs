using Bunit;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The app bar stays on one line on a narrow window (consumer report of 2026-12-17: at 420 px it wrapped to
/// two lines and pushed the user menu to a second line). The markup says when the brand name may leave the
/// screen (a mark stands for it); the stylesheet keeps the row from wrapping and hides the name below 40rem.
/// The layout itself is measured at 420 and 1280 px in a real browser by eng/Test-ShowcaseHeaderProbe.mjs.
/// </summary>
public sealed class HeaderNarrowLayoutTests : OmniBunitContext
{
    private const string Collapsible = "omni-header--brand-collapsible";

    [Fact]
    public void ALogoBesideAName_MakesTheNameCollapsible_AndKeepsItInThePage()
    {
        var header = Render<OmniHeader>(parameters => parameters
            .Add(component => component.Brand, "Contoso")
            .Add(component => component.BrandLogo, "logo.png")
            .AddChildContent("x"));

        Assert.Contains(Collapsible, header.Find("header").ClassList);
        Assert.Equal("Contoso", header.Find(".omni-header__brand-name").TextContent);
    }

    [Fact]
    public void ABrandContentBesideAName_MakesTheNameCollapsible_InALinkToo()
    {
        var header = Render<OmniHeader>(parameters => parameters
            .Add(component => component.Brand, "Contoso")
            .Add(component => component.BrandHref, "/")
            .Add(component => component.BrandContent, builder => builder.AddMarkupContent(0, "<svg class=\"host-mark\"></svg>"))
            .AddChildContent("x"));

        Assert.Contains(Collapsible, header.Find("header").ClassList);
        Assert.Equal("Contoso", header.Find("a.omni-header__brand--link .omni-header__brand-name").TextContent);
    }

    [Fact]
    public void ANameAlone_IsNeverCollapsible_ItIsTheOnlyThingNamingTheBrand()
    {
        var header = Render<OmniHeader>(parameters => parameters
            .Add(component => component.Brand, "Contoso")
            .AddChildContent("x"));

        Assert.DoesNotContain(Collapsible, header.Find("header").ClassList);
    }

    [Fact]
    public void ALogoAlone_AndNoBrand_AreNotCollapsible()
    {
        var logoOnly = Render<OmniHeader>(parameters => parameters
            .Add(component => component.BrandLogo, "logo.png")
            .AddChildContent("x"));
        var none = Render<OmniHeader>(parameters => parameters.AddChildContent("x"));

        Assert.DoesNotContain(Collapsible, logoOnly.Find("header").ClassList);
        Assert.DoesNotContain(Collapsible, none.Find("header").ClassList);
    }

    [Fact]
    public void TheStylesheet_KeepsTheRowOnOneLine_AndHidesTheNameBelow40rem()
    {
        var styles = StylesheetSource.Read();

        Assert.Matches(@"\.omni-header \{[^}]*display: flex; flex-wrap: nowrap;", styles);
        Assert.DoesNotMatch(@"\.omni-header \{[^}]*flex-wrap: wrap;", styles);
        // The one bar that still wraps holds a site search, whose field takes a row of its own on a phone.
        Assert.Contains(".omni-header:has(> .omni-site-search) { flex-wrap: wrap; }", styles, StringComparison.Ordinal);
        // The name is cut by an ellipsis instead of pushing the actions, and leaves the screen (not the page) on a phone.
        Assert.Contains(".omni-header__brand-name { min-inline-size: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }", styles, StringComparison.Ordinal);
        Assert.Matches(@"@media \(max-width: 39\.99rem\) \{\s*\.omni-header--brand-collapsible \.omni-header__brand-name \{[^}]*clip-path: inset\(50%\);[^}]*position: absolute;", styles);
        Assert.DoesNotMatch(@"\.omni-header--brand-collapsible \.omni-header__brand-name \{[^}]*display: none", styles);
    }
}
