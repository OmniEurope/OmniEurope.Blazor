using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The page veil covers the content of the page only (recette R1-29): inside an <see cref="LyraMain"/> it is
/// drawn by that main area over its own frame, never in place, so the header and the sidebar stay visible and
/// no ancestor of the veil (a positioned card, a scrolling box) can capture it.
/// </summary>
public sealed class PageVeilContentTests : LyraBunitContext
{
    private static readonly RenderFragment Mark = builder =>
    {
        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "class", "app-logo");
        builder.CloseElement();
    };

    /// <summary>A page component that owns the veil's state, so a test changes it without rendering the main area again.</summary>
    private sealed class WaitingPage : ComponentBase
    {
        [Parameter]
        public bool Busy { get; set; }

        [Parameter]
        public RenderFragment? Logo { get; set; }

        [Parameter]
        public LyraPageVeilScope Scope { get; set; }

        /// <summary>Changes the state the page declares its veil with and renders the page alone, as a page does when its own state moves.</summary>
        public void Update(bool? busy = null, RenderFragment? logo = null, bool clearLogo = false, LyraPageVeilScope? scope = null)
        {
            Busy = busy ?? Busy;
            Logo = clearLogo ? null : logo ?? Logo;
            Scope = scope ?? Scope;
            _ = InvokeAsync(StateHasChanged);
        }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "page-card");
            builder.OpenComponent<LyraPageVeil>(2);
            builder.AddComponentParameter(3, nameof(LyraPageVeil.Busy), Busy);
            builder.AddComponentParameter(4, nameof(LyraPageVeil.Logo), Logo);
            builder.AddComponentParameter(5, nameof(LyraPageVeil.Scope), Scope);
            builder.CloseComponent();
            builder.CloseElement();
        }
    }

    private IRenderedComponent<LyraMain> RenderMain(bool scrollable) =>
        Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, scrollable)
            .AddChildContent<WaitingPage>(page => page.Add(item => item.Busy, true)));

    [Fact]
    public void InAScrollableMain_TheVeilIsTheLastChildOfTheFrame_NotInTheLandmarkNorWhereItIsDeclared()
    {
        var main = RenderMain(scrollable: true);

        var veil = main.Find(".lyra-main-scroll > .lyra-page-veil");
        Assert.Contains("lyra-page-veil--frame", veil.ClassList);
        Assert.Equal(veil.OuterHtml, main.Find(".lyra-main-scroll").LastElementChild!.OuterHtml);
        Assert.Empty(main.FindAll("main .lyra-page-veil"));
        Assert.Empty(main.FindAll(".page-card .lyra-page-veil"));
        Assert.Contains("lyra-main-scroll--veiled", main.Find(".lyra-main-scroll").ClassList);
        Assert.Equal("status", veil.GetAttribute("role"));
        Assert.Single(main.FindAll(".lyra-page-veil"));
    }

    [Fact]
    public void InAMainThatDoesNotScroll_TheVeilIsTheLastChildOfTheLandmark()
    {
        var main = RenderMain(scrollable: false);

        var veil = main.Find("main > .lyra-page-veil");
        Assert.Contains("lyra-page-veil--flow", veil.ClassList);
        Assert.Equal(veil.OuterHtml, main.Find("main").LastElementChild!.OuterHtml);
        Assert.Empty(main.FindAll(".page-card .lyra-page-veil"));
        Assert.Contains("lyra-main--veiled", main.Find("main").ClassList);
        Assert.Empty(main.FindAll(".lyra-main-scroll"));
    }

    [Fact]
    public void WithoutAVeil_TheMainAreaIsUnchanged()
    {
        var main = Render<LyraMain>(parameters => parameters.Add(component => component.Scrollable, true).AddChildContent("page"));

        Assert.Equal("lyra-main-scroll", main.Find(".lyra-main-scroll").ClassName);
        Assert.DoesNotContain("lyra-main--veiled", main.Find("main").ClassList);
    }

    [Fact]
    public void OutsideAnyMain_TheVeilIsDrawnInPlaceOverTheViewport()
    {
        var page = Render<WaitingPage>(parameters => parameters.Add(component => component.Busy, true));

        var veil = page.Find(".page-card > .lyra-page-veil");
        Assert.DoesNotContain("lyra-page-veil--frame", veil.ClassList);
        Assert.DoesNotContain("lyra-page-veil--flow", veil.ClassList);
    }

    [Fact]
    public void TheViewportScope_DrawsTheVeilInPlaceEvenInsideAMain()
    {
        var main = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .AddChildContent<WaitingPage>(page => page.Add(item => item.Busy, true).Add(item => item.Scope, LyraPageVeilScope.Viewport)));

        var veil = main.Find("main .page-card > .lyra-page-veil");
        Assert.DoesNotContain("lyra-page-veil--frame", veil.ClassList);
        Assert.Empty(main.FindAll(".lyra-main-scroll > .lyra-page-veil"));
        Assert.DoesNotContain("lyra-main-scroll--veiled", main.Find(".lyra-main-scroll").ClassList);
    }

    [Fact]
    public void TheParentScope_DrawsTheVeilInItsElement_NeverInTheMain()
    {
        var main = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .AddChildContent<WaitingPage>(page => page.Add(item => item.Busy, true).Add(item => item.Scope, LyraPageVeilScope.Parent)));

        Assert.Contains("lyra-page-veil--parent", main.Find("main .page-card > .lyra-page-veil").ClassList);
        Assert.Empty(main.FindAll(".lyra-main-scroll > .lyra-page-veil"));
        var css = StylesheetSource.Read();
        Assert.Contains(":where(:has(> .lyra-page-veil--parent)) { position: relative; }", css, StringComparison.Ordinal);
        Assert.Matches(@"\.lyra-page-veil--parent \{[^}]*position: absolute;", css);
    }

    [Fact]
    public void ChangingTheScope_MovesTheVeilBetweenTheMainAndItsPlace()
    {
        var main = RenderMain(scrollable: true);
        var page = main.FindComponent<WaitingPage>();
        Assert.Single(main.FindAll(".lyra-main-scroll > .lyra-page-veil"));

        page.Instance.Update(scope: LyraPageVeilScope.Viewport);
        Assert.Empty(main.FindAll(".lyra-main-scroll > .lyra-page-veil"));
        Assert.Single(main.FindAll(".page-card > .lyra-page-veil"));

        page.Instance.Update(scope: LyraPageVeilScope.Content);
        Assert.Single(main.FindAll(".lyra-main-scroll > .lyra-page-veil"));
        Assert.Empty(main.FindAll(".page-card > .lyra-page-veil"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TogglingBusy_DrawsAndRemovesTheVeil_WhenOnlyTheVeilsParentRendersAgain(bool scrollable)
    {
        var main = RenderMain(scrollable);
        var page = main.FindComponent<WaitingPage>();

        page.Instance.Update(busy: false);
        Assert.Empty(main.FindAll(".lyra-page-veil"));

        page.Instance.Update(busy: true);
        Assert.Single(main.FindAll(".lyra-page-veil"));
    }

    [Fact]
    public void ChangingTheLogo_DrawsTheVeilAgain_WhenOnlyTheVeilsParentRendersAgain()
    {
        var main = RenderMain(scrollable: true);
        var page = main.FindComponent<WaitingPage>();
        Assert.Empty(main.FindAll(".lyra-page-veil__logo"));

        page.Instance.Update(logo: Mark);
        Assert.NotNull(main.Find(".lyra-main-scroll > .lyra-page-veil .lyra-page-veil__logo svg.app-logo"));

        page.Instance.Update(clearLogo: true);
        Assert.Empty(main.FindAll(".lyra-page-veil__logo"));
    }

    [Fact]
    public void TheLabelAndTheAttributes_FollowTheVeilIntoTheMain()
    {
        var main = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .AddChildContent<LyraPageVeil>(veil => veil
                .Add(item => item.Busy, true)
                .Add(item => item.Id, "page-wait")
                .Add(item => item.Class, "app-veil")
                .Add(item => item.Label, "Ouverture du dossier")
                .AddUnmatched("data-testid", "veil")));

        var veil = main.Find(".lyra-main-scroll > #page-wait");
        Assert.Contains("lyra-page-veil", veil.ClassList);
        Assert.Contains("app-veil", veil.ClassList);
        Assert.Equal("veil", veil.GetAttribute("data-testid"));
        Assert.Equal("Ouverture du dossier", veil.QuerySelector(".lyra-visually-hidden")!.TextContent);
    }

    [Fact]
    public void WhenTheVeilIsDisposed_TheMainAreaDrawsItNoMoreAndLosesItsVeiledClasses()
    {
        var main = RenderMain(scrollable: true);
        Assert.Single(main.FindAll(".lyra-page-veil"));

        main.Render(parameters => parameters
            .Add(component => component.Scrollable, true)
            .AddChildContent("page"));

        Assert.Empty(main.FindAll(".lyra-page-veil"));
        Assert.Equal("lyra-main-scroll", main.Find(".lyra-main-scroll").ClassName);
    }

    [Fact]
    public void ANestedMain_HoldsTheVeilDeclaredInItsOwnContent()
    {
        RenderFragment inner = builder =>
        {
            builder.OpenComponent<LyraMain>(0);
            builder.AddAttribute(1, nameof(LyraMain.ChildContent), (RenderFragment)(content =>
            {
                content.OpenComponent<WaitingPage>(0);
                content.AddComponentParameter(1, nameof(WaitingPage.Busy), true);
                content.CloseComponent();
            }));
            builder.CloseComponent();
        };

        var outer = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .AddChildContent(inner));

        Assert.Single(outer.FindAll(".lyra-page-veil"));
        Assert.Empty(outer.FindAll(".lyra-main-scroll > .lyra-page-veil"));
        Assert.Single(outer.FindAll("main main > .lyra-page-veil--flow"));
    }

    [Fact]
    public async Task DisposingTheMainAndItsBusyVeilDoesNotRenderTheDisposedMainAgain()
    {
        var main = RenderMain(scrollable: true);
        var veil = main.FindComponent<LyraPageVeil>();
        Assert.Single(main.FindAll(".lyra-page-veil"));
        var renders = main.RenderCount;

        await DisposeComponentsAsync();

        Assert.True(main.IsDisposed);
        Assert.True(veil.IsDisposed);
        Assert.Equal(renders, main.RenderCount);
    }

    [Fact]
    public async Task RemovingAVeilTwiceLeavesTheOtherVeilAndDoesNotRenderAgain()
    {
        // Explicit internal idempotence contract: normal public lifecycle callers remove a registered veil once.
        var main = Render<LyraMain>(parameters => parameters.AddChildContent(builder =>
        {
            builder.OpenComponent<LyraPageVeil>(0);
            builder.AddComponentParameter(1, nameof(LyraPageVeil.Busy), true);
            builder.AddComponentParameter(2, nameof(LyraPageVeil.Label), "Retiré");
            builder.CloseComponent();
            builder.OpenComponent<LyraPageVeil>(3);
            builder.AddComponentParameter(4, nameof(LyraPageVeil.Busy), true);
            builder.AddComponentParameter(5, nameof(LyraPageVeil.Label), "Conservé");
            builder.CloseComponent();
        }));
        var veils = main.FindComponents<LyraPageVeil>();
        Assert.Equal(2, main.FindAll(".lyra-page-veil").Count);

        await main.InvokeAsync(() => main.Instance.RemoveVeil(veils[0].Instance));
        Assert.Single(main.FindAll(".lyra-page-veil"));
        var renders = main.RenderCount;

        await main.InvokeAsync(() => main.Instance.RemoveVeil(veils[0].Instance));

        Assert.Equal(renders, main.RenderCount);
        Assert.Contains("Conservé", Assert.Single(main.FindAll(".lyra-page-veil")).TextContent, StringComparison.Ordinal);
        Assert.False(veils[1].IsDisposed);
    }
}
