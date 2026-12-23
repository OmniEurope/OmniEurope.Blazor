using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary><see cref="LyraHeader.BrandContent"/>: the host's own mark, in the brand area next to the name.</summary>
public sealed class HeaderBrandContentTests : LyraBunitContext
{
    private static readonly RenderFragment Mark = builder =>
    {
        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "class", "host-mark");
        builder.CloseElement();
    };

    [Fact]
    public void BrandContent_RendersInTheBrandArea_BeforeTheName()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Contoso")
            .Add(component => component.BrandContent, Mark)
            .AddChildContent("x"));

        var brand = header.Find(".lyra-header__brand");
        var children = brand.Children.ToList();
        Assert.Equal(2, children.Count);
        Assert.Contains("lyra-header__brand-content", children[0].ClassList);
        Assert.NotNull(children[0].QuerySelector("svg.host-mark"));
        Assert.Contains("lyra-header__brand-name", children[1].ClassList);
        Assert.Equal("Contoso", children[1].TextContent);
    }

    [Fact]
    public void BrandContent_WinsOverBrandLogo_AndAloneStillMakesTheBrand()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.BrandLogo, "logo.png")
            .Add(component => component.BrandContent, Mark)
            .AddChildContent("x"));

        Assert.Empty(header.FindAll("img.lyra-header__logo-image"));
        Assert.NotNull(header.Find(".lyra-header__brand .host-mark"));
        Assert.Contains("lyra-header--branded", header.Find("header").ClassList);
    }

    [Fact]
    public void BrandContent_GoesInsideTheHomeLink_WhenTheBrandLinksHome()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Contoso")
            .Add(component => component.BrandHref, "/")
            .Add(component => component.BrandLogo, "logo.png")
            .Add(component => component.BrandContent, Mark)
            .AddChildContent("x"));

        var link = header.Find("a.lyra-header__brand--link");
        Assert.NotNull(link.QuerySelector(".lyra-header__brand-content .host-mark"));
        Assert.Null(link.QuerySelector("img"));
    }

    [Fact]
    public void WithoutBrandContent_TheMarkupIsUnchanged()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Contoso")
            .Add(component => component.BrandLogo, "logo.png")
            .AddChildContent("x"));

        Assert.Empty(header.FindAll(".lyra-header__brand-content"));
        Assert.Equal("logo.png", header.Find(".lyra-header__brand img.lyra-header__logo-image").GetAttribute("src"));
        Assert.Equal(2, header.Find(".lyra-header__brand").Children.Length);
    }
}
