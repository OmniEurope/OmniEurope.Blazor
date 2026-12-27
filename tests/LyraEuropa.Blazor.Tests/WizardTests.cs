using System.Globalization;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

public sealed class WizardTests : LyraBunitContext
{
    [Fact]
    public void Wizard_ShowsOnlyTheCurrentStepWithItsPositionAndTheWayForward()
    {
        var host = Render<WizardTestHost>();

        Assert.Equal("Contenu 1", host.Find(".lyra-wizard__body").TextContent.Trim());
        Assert.Empty(host.FindAll(".host-step-2"));
        Assert.Equal(["Nom", "Options", "Fin"], host.FindAll(".lyra-steps__button > span:last-child").Select(title => title.TextContent));
        Assert.Equal("Étape 1 sur 3", host.Find(".lyra-wizard__progress").GetAttribute("aria-valuetext"));
        Assert.Equal("0", host.Find(".lyra-wizard__progress").GetAttribute("aria-valuenow"));
        Assert.Equal("Étape 1 sur 3 : Nom", host.Find(".lyra-wizard [role=status]").TextContent);
        Assert.Empty(host.FindAll(".lyra-wizard__previous"));
        Assert.Single(host.FindAll(".lyra-wizard__next"));
        Assert.Contains("lyra-button--secondary", host.Find(".lyra-wizard__cancel").ClassName, StringComparison.Ordinal);
        Assert.DoesNotContain("lyra-button--danger", host.Find(".lyra-wizard__cancel").ClassName, StringComparison.Ordinal);

        // One body shows every step: the step buttons control it and the current one names it.
        var body = host.Find(".lyra-wizard__body");
        Assert.All(host.FindAll(".lyra-steps__button"), button => Assert.Equal(body.Id, button.GetAttribute("aria-controls")));
        Assert.Equal(host.FindAll(".lyra-steps__button")[0].Id, body.GetAttribute("aria-labelledby"));
        Assert.Empty(host.FindAll(".lyra-steps__panel"));
        Assert.DoesNotContain("style=", host.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Step_ThatCannotContinue_DisablesNextUntilItCan()
    {
        var host = Render<WizardTestHost>();

        await host.InvokeAsync(() => host.Instance.Update(() => host.Instance.NameReady = false));
        Assert.True(host.Find(".lyra-wizard__next").HasAttribute("disabled"));
        host.Find(".lyra-wizard__next").Click();
        Assert.Equal(0, host.Instance.Step);

        await host.InvokeAsync(() => host.Instance.Update(() => host.Instance.NameReady = true));
        Assert.False(host.Find(".lyra-wizard__next").HasAttribute("disabled"));
        host.Find(".lyra-wizard__next").Click();
        Assert.Equal(1, host.Instance.Step);
        Assert.Equal("Contenu 2", host.Find(".lyra-wizard__body").TextContent.Trim());
        Assert.Equal("Étape 2 sur 3 : Options", host.Find(".lyra-wizard [role=status]").TextContent);
        Assert.Equal("50", host.Find(".lyra-wizard__progress").GetAttribute("aria-valuenow"));
    }

    [Fact]
    public async Task Validate_RefusingKeepsTheStep_AcceptingMovesOnAndFinishRaisesOnFinish()
    {
        var host = Render<WizardTestHost>();
        host.Find(".lyra-wizard__next").Click();

        await host.InvokeAsync(() => host.Instance.Update(() => host.Instance.Accept = false));
        host.Find(".lyra-wizard__next").Click();
        Assert.Equal(1, host.Instance.Validations);
        Assert.Equal(1, host.Instance.Step);

        await host.InvokeAsync(() => host.Instance.Update(() => host.Instance.Accept = true));
        host.Find(".lyra-wizard__next").Click();
        Assert.Equal(2, host.Instance.Validations);
        Assert.Equal(2, host.Instance.Step);

        Assert.Empty(host.FindAll(".lyra-wizard__next"));
        var finish = host.Find(".lyra-wizard__finish");
        Assert.Contains("Créer", finish.TextContent, StringComparison.Ordinal);
        finish.Click();
        Assert.Equal(1, host.Instance.Finished);
    }

    [Fact]
    public void Previous_AndTheStepList_GoBackFreely_AndForwardOnlyToReachedStepsAfterAsking()
    {
        var host = Render<WizardTestHost>();

        // Not reached yet: the later steps cannot be clicked.
        Assert.True(host.FindAll(".lyra-steps__button")[2].HasAttribute("disabled"));

        host.Find(".lyra-wizard__next").Click();
        host.Find(".lyra-wizard__next").Click();
        Assert.Equal(2, host.Instance.Step);

        host.Find(".lyra-wizard__previous").Click();
        Assert.Equal(1, host.Instance.Step);
        host.FindAll(".lyra-steps__button")[0].Click();
        Assert.Equal(0, host.Instance.Step);
        var validationsBefore = host.Instance.Validations;

        // Forward through the list, the current step is asked first: step 1 has no Validate.
        host.FindAll(".lyra-steps__button")[2].Click();
        Assert.Equal(2, host.Instance.Step);
        Assert.Equal(validationsBefore, host.Instance.Validations);

        host.FindAll(".lyra-steps__button")[1].Click();
        host.Instance.Accept = false;
        host.FindAll(".lyra-steps__button")[2].Click();
        Assert.Equal(1, host.Instance.Step);
    }

    [Fact]
    public async Task BoundValue_MovesTheWizard_AndARenamedStepRedrawsTheList()
    {
        var host = Render<WizardTestHost>();

        await host.InvokeAsync(() => host.Instance.Update(() => host.Instance.Step = 2));
        Assert.Equal("Contenu 3", host.Find(".lyra-wizard__body").TextContent.Trim());
        Assert.Equal("step", host.FindAll(".lyra-steps__button")[2].GetAttribute("aria-current"));

        await host.InvokeAsync(() => host.Instance.Update(() => host.Instance.OptionsTitle = "Réglages"));
        Assert.Equal("Réglages", host.FindAll(".lyra-steps__button > span:last-child")[1].TextContent);
    }

    [Fact]
    public void Cancel_RaisesOnCancel_AndAWizardWithoutHandlerHasNoCancel()
    {
        var host = Render<WizardTestHost>();
        host.Find(".lyra-wizard__cancel").Click();
        Assert.Equal(1, host.Instance.Cancelled);

        var bare = Render<LyraWizard>(parameters => parameters
            .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Seule")));
        Assert.Empty(bare.FindAll(".lyra-wizard__cancel"));
        Assert.Single(bare.FindAll(".lyra-wizard__finish"));
        Assert.Equal("100", bare.Find(".lyra-wizard__progress").GetAttribute("aria-valuenow"));
    }

    [Fact]
    public void Wizard_LivesInsideADialog()
    {
        var host = Render<WizardTestHost>(parameters => parameters.Add(component => component.InDialog, true));

        var dialog = host.Find("[role=dialog]");
        Assert.Equal("Étapes de l'invitation", dialog.QuerySelector(".lyra-steps__list")!.GetAttribute("aria-label"));
        Assert.Single(dialog.QuerySelectorAll(".host-dialog-step"));
        Assert.NotNull(dialog.QuerySelector(".lyra-wizard__next"));
        Assert.Null(dialog.QuerySelector(".lyra-wizard__cancel"));
    }

    // The focus is asked of the script, not of the element, so that a field of the step already entered keeps it.
    [Fact]
    public void MovingForward_TakesTheFocusToTheNewStep()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        var host = Render<WizardTestHost>();
        Assert.Empty(module.Invocations["focusWizardBody"]);

        host.Find(".lyra-wizard__next").Click();

        host.WaitForAssertion(() => Assert.Single(module.Invocations["focusWizardBody"]));
    }

    [Theory]
    [InlineData("fr-FR", "Suivant", "Précédent", "Terminer", "Étapes de l'assistant")]
    [InlineData("en-US", "Next", "Previous", "Finish", "Wizard steps")]
    public void Wizard_DefaultsFollowTheUiCulture(string cultureName, string next, string previous, string finish, string label)
    {
        var former = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            var wizard = Render<LyraWizard>(parameters => parameters
                .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Un"))
                .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Deux")));

            Assert.Equal(label, wizard.Find(".lyra-steps__list").GetAttribute("aria-label"));
            Assert.Contains(next, wizard.Find(".lyra-wizard__next").TextContent, StringComparison.Ordinal);
            wizard.Find(".lyra-wizard__next").Click();
            Assert.Contains(previous, wizard.Find(".lyra-wizard__previous").TextContent, StringComparison.Ordinal);
            Assert.Contains(finish, wizard.Find(".lyra-wizard__finish").TextContent, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = former;
        }
    }

    [Fact]
    public async Task Finish_WhoseValidationResolvesAfterGoingBack_DoesNotRaiseOnFinish()
    {
        var pending = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = 0;
        var wizard = Render<LyraWizard>(parameters => parameters
            .Add(component => component.Value, 1)
            .Add(component => component.OnFinish, () => finished++)
            .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Nom"))
            .AddChildContent<LyraWizardStep>(step => step
                .Add(component => component.Title, "Fin")
                .Add(component => component.Validate, () => pending.Task)));

        var finishing = wizard.Find(".lyra-wizard__finish").ClickAsync(new());
        wizard.Find(".lyra-wizard__previous").Click();
        await wizard.InvokeAsync(() => pending.SetResult(true));
        await finishing;

        // The answer came for a step the user has left: the wizard stays where the user went.
        Assert.Equal(0, finished);
        Assert.Single(wizard.FindAll(".lyra-wizard__next"));
    }

    [Fact]
    public void Wizard_WithoutBodyHeight_KeepsTheStylesheetHeightAndLoadsNoScript()
    {
        var wizard = Render<LyraWizard>(parameters => parameters
            .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Nom")));

        Assert.DoesNotContain("lyra-wizard--flexible", wizard.Find(".lyra-wizard").ClassName, StringComparison.Ordinal);
        Assert.DoesNotContain("style=", wizard.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(JSInterop.Invocations);
    }

    [Theory]
    [InlineData("20rem")]
    [InlineData("400px")]
    [InlineData("50vh")]
    public void Wizard_BodyHeight_IsPushedAsACustomPropertyByTheInteropScript(string height)
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);

        var wizard = Render<LyraWizard>(parameters => parameters
            .Add(component => component.BodyHeight, height)
            .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Nom")));

        wizard.WaitForAssertion(() => Assert.Single(module.Invocations["applyWizardBodyHeight"]));
        Assert.Equal(height, module.Invocations["applyWizardBodyHeight"][0].Arguments[1]);
        Assert.DoesNotContain("style=", wizard.Markup, StringComparison.OrdinalIgnoreCase);

        // A redraw that leaves the height as it is does not write it again.
        wizard.Render(parameters => parameters.Add(component => component.Label, "Étapes"));
        Assert.Single(module.Invocations["applyWizardBodyHeight"]);

        wizard.Render(parameters => parameters.Add(component => component.BodyHeight, (string?)null));
        wizard.WaitForAssertion(() => Assert.Equal(2, module.Invocations["applyWizardBodyHeight"].Count));
        Assert.Null(module.Invocations["applyWizardBodyHeight"][1].Arguments[1]);
    }

    [Fact]
    public void Wizard_BodyHeightAuto_LetsTheBodyFollowItsContentWithoutTheScript()
    {
        var wizard = Render<LyraWizard>(parameters => parameters
            .Add(component => component.BodyHeight, "auto")
            .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Nom")));

        Assert.Contains("lyra-wizard--flexible", wizard.Find(".lyra-wizard").ClassName, StringComparison.Ordinal);
        Assert.Empty(JSInterop.Invocations);
    }

    [Theory]
    [InlineData("tall")]
    [InlineData("calc(100vh - 2rem)")]
    [InlineData("")]
    public void Wizard_BodyHeight_ThatIsNotALengthIsRefused(string height)
    {
        var failure = Assert.ThrowsAny<Exception>(() => Render<LyraWizard>(parameters => parameters
            .Add(component => component.BodyHeight, height)
            .AddChildContent<LyraWizardStep>(step => step.Add(component => component.Title, "Nom"))));

        Assert.Contains(nameof(LyraWizard.BodyHeight), failure.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void Wizard_InADialog_KeepsItsFootAndTheFocusableBody()
    {
        var host = Render<WizardTestHost>(parameters => parameters.Add(component => component.InDialog, true));

        Assert.Equal(2, host.FindAll(".lyra-wizard__body").Count);
        Assert.All(host.FindAll(".lyra-wizard__body"), body => Assert.Equal("-1", body.GetAttribute("tabindex")));
        Assert.Equal(2, host.FindAll(".lyra-wizard__foot").Count);
    }

    [Fact]
    public async Task Wizard_OnALostCircuit_SizesNothingAndStillReleasesItsScript()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        runtime.Module.CallFailures["applyWizardBodyHeight"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);

        var wizard = this.RenderSizedWizard();
        wizard.WaitForAssertion(() => Assert.Contains("applyWizardBodyHeight", runtime.Module.Calls));

        await wizard.Instance.DisposeAsync();

        // The failed write is the only call asked of the script, and the module is released all the same.
        Assert.All(runtime.Module.Calls, call => Assert.Equal("applyWizardBodyHeight", call));
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
        Assert.Single(wizard.FindAll(".lyra-wizard__body"));
    }
}
