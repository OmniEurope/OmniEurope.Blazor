using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Layout and page components in the shapes their own suites leave out: containers without content, a
/// linked brand with its logo, column spans past the grid, a plain tile without icon or detail, a trail
/// followed by a listener, and scripts released on a lost circuit or after their owner went.
/// </summary>
public sealed class LayoutAndPagesBranchTests : LyraBunitContext
{
    [Fact]
    public void Containers_WithoutContent_DrawTheirFrameOnly()
    {
        var row = Render<LyraRow>();
        var main = Render<LyraMain>();
        var scrolling = Render<LyraMain>(parameters => parameters.Add(component => component.Scrollable, true));

        Assert.Equal(string.Empty, row.Find(".lyra-row").TextContent.Trim());
        Assert.Equal(string.Empty, main.Find("main").TextContent.Trim());
        Assert.NotNull(scrolling.Find(".lyra-main-scroll > main.lyra-main--scrollable"));
    }

    [Fact]
    public void Header_LinkedBrandWithALogo_DrawsTheLogoInsideTheLink()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Lyra")
            .Add(component => component.BrandLogo, "/logo.svg")
            .Add(component => component.BrandHref, "/"));

        Assert.Equal("/logo.svg", header.Find("a.lyra-header__brand--link img.lyra-header__logo-image").GetAttribute("src"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Column_SpanOutsideTheTwelveColumns_IsRefused(int span) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraColumn>(parameters => parameters.Add(component => component.LargeSpan, span)));

    [Fact]
    public void StatTile_WithoutIconOrDetail_DrawsItsValueAndLabelOnly()
    {
        var tile = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Value, "12")
            .Add(component => component.Title, "Factures"));

        Assert.Empty(tile.FindAll(".lyra-stat-tile__icon"));
        Assert.Empty(tile.FindAll(".lyra-stat-tile__detail"));
        Assert.Equal("Factures", tile.Find(".lyra-stat-tile__label").TextContent);
    }

    [Fact]
    public void BreadcrumbPush_TellsItsListener()
    {
        var service = new LyraBreadcrumbService(Services.GetRequiredService<NavigationManager>());
        var changes = 0;
        service.Changed += () => changes++;

        service.Push(new LyraBreadcrumbEntry("Accueil", "/"));

        Assert.Equal(1, changes);
        service.Dispose();
    }

    [Fact]
    public void PageHeader_UntitledOnALoadingCrumb_WaitsForIt_WithItsTrailSwitchedOff_AndBadgesWithoutActions()
    {
        var trail = Services.GetRequiredService<LyraBreadcrumbService>();
        trail.Set(new LyraBreadcrumbEntry("Accueil", "/"), new LyraBreadcrumbEntry("Facture", "/factures/1", Loading: true));
        RenderFragment badges = builder => builder.AddContent(0, "Payée");

        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.ShowTrail, false)
            .Add(component => component.Badges, badges));

        Assert.Empty(header.FindAll(".lyra-page-header__trail nav, .lyra-page-header__trail ol"));
        Assert.Equal("Payée", header.Find(".lyra-page-header__badges").TextContent);
        Assert.Empty(header.FindAll(".lyra-page-header__actions"));
        Assert.Single(header.FindAll(".lyra-page-header__title-loading"));

        trail.Set(new LyraBreadcrumbEntry("Accueil", "/"), new LyraBreadcrumbEntry("Facture 1", "/factures/1"));
        header.WaitForAssertion(() => Assert.Equal("Facture 1", header.Find(".lyra-page-header__title").TextContent.Trim()));
    }

    [Fact]
    public void PageHeader_WithoutTitleNorTrail_HasAnEmptyTitle()
    {
        Services.RemoveAll<LyraBreadcrumbService>();

        var header = Render<LyraPageHeader>();

        Assert.Equal(string.Empty, header.Find(".lyra-page-header__title").TextContent.Trim());
    }

    [Fact]
    public void DetailShell_WithoutBackText_SaysTheDefaultOne()
    {
        var shell = Render<LyraDetailShell>(parameters => parameters
            .Add(component => component.State, LyraDetailState.NotFound)
            .Add(component => component.BackHref, "/factures"));

        Assert.Contains("Retour", shell.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FieldsetAndStack_ReleasingTheirScriptOnALostCircuit_AreQuiet()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        Services.AddSingleton<IJSRuntime>(runtime);
        var fieldset = Render<LyraFieldset>(parameters => parameters
            .Add(component => component.Legend, (RenderFragment)(builder => builder.AddContent(0, "Adresse")))
            .Add(component => component.Collapsible, true)
            .Add(component => component.ExpandedChanged, _ => { }));
        var stack = Render<LyraStack>(parameters => parameters
            .Add(component => component.Overflow, LyraStackOverflow.Scroll)
            .AddChildContent("Contenu"));

        await fieldset.Instance.DisposeAsync();
        await stack.Instance.DisposeAsync();

        Assert.Contains("disposeScrollOverflow", runtime.Module.Calls);
    }

    [Fact]
    public async Task BootSplashGoneWhileItsScriptLoads_StillRemovesTheSplash_AndReportsNothing()
    {
        var runtime = new ManualJSRuntime { HoldImports = true };
        Services.AddSingleton<IJSRuntime>(runtime);
        var reported = new List<bool>();
        var splash = Render<LyraBootSplash>(parameters => parameters.Add(component => component.OnHide, hidden => reported.Add(hidden)));

        await splash.Instance.DisposeAsync();
        runtime.PendingImport.SetResult(runtime.Module);

        // The splash is hidden, then the module released at once since nobody is left to keep it.
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.Contains("hideBootSplash", runtime.Module.Calls);
        Assert.Empty(reported);
    }
}
