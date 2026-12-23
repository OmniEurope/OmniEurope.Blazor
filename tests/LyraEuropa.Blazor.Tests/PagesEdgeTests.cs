using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The page components at their edges: the breadcrumb service with nobody listening, the connection
/// overlay's texts and failing script, shells with the host's words, a page header without the service or
/// on a lost circuit, a stat tile's details, and a wizard whose steps change, refuse or validate twice.
/// </summary>
public sealed class PagesEdgeTests : LyraBunitContext
{
    [Fact]
    public void BreadcrumbService_WithNobodyListening_ChangesQuietly_AndDisposesOnce()
    {
        var service = new LyraBreadcrumbService(Services.GetRequiredService<NavigationManager>());
        service.Set();
        Assert.Null(service.Current);

        service.Push(new LyraBreadcrumbEntry("Accueil", "/"));
        service.Replace(0, new LyraBreadcrumbEntry("Début", "/"));
        Assert.Equal("Début", service.Current!.Text);

        service.Dispose();
        service.Dispose();
    }

    [Fact]
    public async Task ConnectionOverlay_UsesTheHostWords_AndSurvivesItsFocusScript()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        runtime.Module.CallFailures["activateDialog"] = new JSException("refus");
        Services.AddSingleton<IJSRuntime>(runtime);
        var overlay = Render<LyraConnectionOverlay>(parameters => parameters
            .Add(component => component.Id, "connexion")
            .Add(component => component.State, LyraConnectionState.Rejected)
            .Add(component => component.ReloadText, "Recharger maintenant"));

        Assert.Contains("id=\"connexion", overlay.Markup, StringComparison.Ordinal);
        Assert.Contains("Recharger maintenant", overlay.Markup, StringComparison.Ordinal);
        Assert.Contains("activateDialog", runtime.Module.Calls);

        await overlay.Instance.DisposeAsync();
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public void Shells_SpeakTheHostWords()
    {
        var detail = Render<LyraDetailShell>(parameters => parameters
            .Add(component => component.State, LyraDetailState.NotFound)
            .Add(component => component.NotFoundTitle, "Facture introuvable")
            .Add(component => component.BackHref, "/factures")
            .Add(component => component.BackText, "Toutes les factures"));
        Assert.Contains("Facture introuvable", detail.Markup, StringComparison.Ordinal);
        Assert.Contains("Toutes les factures", detail.Markup, StringComparison.Ordinal);

        var login = Render<LyraLoginShell>(parameters => parameters
            .Add(component => component.Id, "connexion")
            .Add(component => component.Title, "Connexion")
            .Add(component => component.SignUpHref, "/inscription")
            .Add(component => component.SignUpText, "Créer un compte")
            .Add(component => component.SignUpPrompt, "Nouveau ici ?"));
        Assert.Equal("connexion-title", login.Find("h1").Id);
        Assert.Contains("Créer un compte", login.Markup, StringComparison.Ordinal);
        Assert.Contains("Nouveau ici ?", login.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void StatTile_ShowsItsDetailAndIcon()
    {
        RenderFragment icon = builder => builder.AddContent(0, "€");
        var tile = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Value, "12")
            .Add(component => component.Detail, "+3 cette semaine")
            .Add(component => component.Icon, icon));
        var button = Render<LyraStatTile>(parameters => parameters
            .Add(component => component.Value, "12")
            .Add(component => component.Detail, "+3 cette semaine")
            .Add(component => component.OnClick, () => { }));

        Assert.Equal("+3 cette semaine", tile.Find(".lyra-stat-tile__detail").TextContent);
        Assert.Equal("+3 cette semaine", button.Find(".lyra-stat-tile__detail").TextContent);
        Assert.Contains("€", tile.Markup, StringComparison.Ordinal);
    }

    // ---- page header ------------------------------------------------------------------------------

    [Fact]
    public void PageHeader_WithoutTheBreadcrumbService_IsTitledByItsTitle_AndShowsItsActions()
    {
        Services.RemoveAll<LyraBreadcrumbService>();
        RenderFragment actions = builder => builder.AddContent(0, "Exporter");

        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Factures")
            .Add(component => component.Id, "entete")
            .Add(component => component.ActionsContent, actions)
            .Add(component => component.ShowBack, true));

        Assert.Equal("Factures", header.Find("h1").TextContent.Trim());
        Assert.Equal("Exporter", header.Find(".lyra-page-header__actions").TextContent);
        header.Find(".lyra-page-header__back, [data-lyra-back], button").Click();
    }

    [Fact]
    public async Task PageHeaderGoneWhileItsScriptLoads_ReleasesItOnArrival()
    {
        var runtime = new ManualJSRuntime { HoldImports = true };
        Services.AddSingleton<IJSRuntime>(runtime);
        var header = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Title, "Factures"));

        await header.Instance.DisposeAsync();
        runtime.PendingImport.SetResult(runtime.Module);

        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(runtime.Module.Calls);
    }

    [Fact]
    public async Task PageHeader_OnALostCircuit_AttachesAndLeavesQuietly()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.CallFailures["attach"] = new JSDisconnectedException("perdu");
        runtime.Module.CallFailures["detach"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);
        var header = Render<LyraPageHeader>(parameters => parameters.Add(component => component.Title, "Factures"));

        await header.Instance.DisposeAsync();

        Assert.Equal(["installPackageTooltips", "attach", "uninstallPackageTooltips", "detach"], runtime.Module.Calls);
    }

    // ---- wizard -----------------------------------------------------------------------------------

    private static RenderFragment Steps(params (string Title, bool CanContinue, Func<Task<bool>>? Validate)[] steps) => builder =>
    {
        for (var index = 0; index < steps.Length; index++)
        {
            builder.OpenComponent<LyraWizardStep>(index * 10);
            builder.SetKey(steps[index].Title);
            builder.AddComponentParameter(index * 10 + 1, nameof(LyraWizardStep.Title), steps[index].Title);
            builder.AddComponentParameter(index * 10 + 2, nameof(LyraWizardStep.CanContinue), steps[index].CanContinue);
            builder.AddComponentParameter(index * 10 + 3, nameof(LyraWizardStep.Validate), steps[index].Validate);
            builder.CloseComponent();
        }
    };

    [Fact]
    public void WizardWhoseLastStepLeaves_StaysOnTheLastStepLeft()
    {
        var wizard = Render<LyraWizard>(parameters => parameters
            .Add(component => component.Value, 2)
            .AddChildContent(Steps(("Un", true, null), ("Deux", true, null), ("Trois", true, null))));

        wizard.Render(parameters => parameters.AddChildContent(Steps(("Un", true, null), ("Deux", true, null))));

        wizard.WaitForAssertion(() => Assert.Equal("2", wizard.Find(".lyra-steps__item--selected .lyra-steps__number").TextContent));
    }

    [Fact]
    public void WizardStep_ThatRefuses_KeepsTheStepListFromGoingForward_AndTheCurrentStepIsNoMove()
    {
        var changes = new List<int>();
        var wizard = Render<LyraWizard>(parameters => parameters
            .Add(component => component.Value, 1)
            .Add(component => component.ValueChanged, value => changes.Add(value))
            .AddChildContent(Steps(("Un", true, null), ("Deux", true, null), ("Trois", true, null))));
        wizard.FindAll(".lyra-steps__button")[0].Click();
        Assert.Equal([0], changes);

        wizard.Render(parameters => parameters.AddChildContent(Steps(("Un", false, null), ("Deux", true, null), ("Trois", true, null))));
        wizard.FindAll(".lyra-steps__button")[1].Click();
        wizard.FindAll(".lyra-steps__button")[0].Click();

        Assert.Equal([0], changes);
    }

    [Fact]
    public async Task WizardValidatingAlready_RefusesASecondNext()
    {
        var pending = new TaskCompletionSource<bool>();
        var validations = 0;
        var wizard = Render<LyraWizard>(parameters => parameters
            .AddChildContent(Steps(("Un", true, () => { validations++; return pending.Task; }), ("Deux", true, null))));
        var steps = wizard.FindAll(".lyra-steps__button");

        var first = wizard.Find(".lyra-wizard__next").ClickAsync(new());
        await wizard.InvokeAsync(() => wizard.FindAll(".lyra-steps__button")[1].ClickAsync(new()));
        pending.SetResult(true);
        await first;

        Assert.Equal(1, validations);
        Assert.NotEmpty(steps);
    }

    [Fact]
    public async Task WizardValidating_RefusesAStepAlreadyReached_UntilTheAnswerComes()
    {
        var pending = new TaskCompletionSource<bool>();
        var validations = 0;
        var wizard = Render<LyraWizard>(parameters => parameters
            .AddChildContent(Steps(("Un", true, () => ++validations == 1 ? Task.FromResult(true) : pending.Task), ("Deux", true, null))));
        wizard.Find(".lyra-wizard__next").Click();
        wizard.FindAll(".lyra-steps__button")[0].Click();

        // Step two was reached once, so the list offers it; while step one validates again it refuses.
        var next = wizard.Find(".lyra-wizard__next").ClickAsync(new());
        await wizard.InvokeAsync(() => wizard.FindAll(".lyra-steps__button")[1].ClickAsync(new()));
        Assert.Equal(2, validations);
        pending.SetResult(true);
        await next;

        Assert.Equal(2, validations);
        Assert.Equal("step", wizard.FindAll(".lyra-steps__button")[1].GetAttribute("aria-current"));
    }

    [Fact]
    public void Wizard_GivenANewId_NamesItsBodyAfterIt()
    {
        var wizard = Render<LyraWizard>(parameters => parameters
            .Add(component => component.Id, "commande")
            .AddChildContent(Steps(("Un", true, null), ("Deux", true, null))));

        wizard.Render(parameters => parameters.Add(component => component.Id, "facture"));

        Assert.NotNull(wizard.Find("#facture-body"));
    }

    [Fact]
    public void WizardWithoutSteps_FinishesAtOnce_AndAStepOutsideAWizardDrawsNothing()
    {
        var finished = 0;
        var wizard = Render<LyraWizard>(parameters => parameters.Add(component => component.OnFinish, () => finished++));
        wizard.Find(".lyra-wizard__finish").Click();
        Assert.Equal(1, finished);

        var alone = Render<LyraWizardStep>(parameters => parameters.Add(component => component.Title, "Seule").AddChildContent("contenu"));
        alone.Render(parameters => parameters.Add(component => component.Title, "Seule encore"));
        Assert.DoesNotContain("contenu", alone.Markup, StringComparison.Ordinal);
        alone.Instance.Dispose();
    }

    [Fact]
    public async Task WizardStep_DisposedTwice_LeavesTheWizardOnce()
    {
        var wizard = Render<LyraWizard>(parameters => parameters.AddChildContent(Steps(("Un", true, null), ("Deux", true, null))));
        var step = wizard.FindComponents<LyraWizardStep>()[1];

        await wizard.InvokeAsync(() =>
        {
            step.Instance.Dispose();
            step.Instance.Dispose();
        });

        Assert.Single(wizard.FindAll(".lyra-steps__button"));
    }
}
