using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What a confirmation asks of the user before the action: the details under the question and the
/// validity that gates the action, through <see cref="LyraConfirmRequest"/> and through the danger action
/// of a settings page (an account deletion that needs the current password).
/// </summary>
public sealed class ConfirmDetailsTests : LyraBunitContext
{
    private readonly LyraOverlayService _overlays = new();

    [Fact]
    public async Task ConfirmRequest_WithoutDetailsOrGate_IsUnchanged()
    {
        var host = Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, _overlays));

        var answer = _overlays.ConfirmAsync(new LyraConfirmRequest("Titre", "Question ?"));

        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-confirm__action")));
        Assert.Empty(host.FindAll(".lyra-confirm__details"));
        Assert.False(host.Find(".lyra-confirm__action").HasAttribute("disabled"));
        Assert.Equal(LyraDialogInitialFocus.CloseButton, _overlays.Dialog!.InitialFocus);
        host.Find(".lyra-confirm__action").Click();
        Assert.True(await answer);
    }

    [Fact]
    public async Task ConfirmRequest_ShowsItsDetails_GatesTheAction_AndRefreshRedrawsBoth()
    {
        var host = Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, _overlays));
        var allowed = false;
        var request = new LyraConfirmRequest("Titre", "Question ?")
        {
            Details = builder =>
            {
                builder.OpenElement(0, "p");
                builder.AddAttribute(1, "class", "extra");
                builder.AddContent(2, allowed ? "valide" : "invalide");
                builder.CloseElement();
            },
            CanConfirm = () => allowed
        };

        var answer = _overlays.ConfirmAsync(request);

        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-confirm__details .extra")));
        Assert.Equal("invalide", host.Find(".lyra-confirm__details .extra").TextContent);
        Assert.Equal(LyraDialogInitialFocus.FirstFocusable, _overlays.Dialog!.InitialFocus);
        var action = host.Find(".lyra-confirm__action");
        Assert.True(action.HasAttribute("disabled"));

        // A click on the disabled action answers nothing.
        action.Click();
        Assert.False(answer.IsCompleted);
        Assert.NotNull(_overlays.Dialog);

        allowed = true;
        request.Refresh();

        host.WaitForAssertion(() => Assert.Equal("valide", host.Find(".lyra-confirm__details .extra").TextContent));
        host.WaitForAssertion(() => Assert.False(host.Find(".lyra-confirm__action").HasAttribute("disabled")));
        host.Find(".lyra-confirm__action").Click();
        Assert.True(await answer);
    }

    [Fact]
    public async Task ConfirmRequest_AClickBeforeTheRedraw_IsCheckedAgainstTheGate()
    {
        var host = Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, _overlays));
        var allowed = true;
        var answer = _overlays.ConfirmAsync(new LyraConfirmRequest("Titre", "Question ?") { CanConfirm = () => allowed });

        host.WaitForAssertion(() => Assert.False(host.Find(".lyra-confirm__action").HasAttribute("disabled")));
        // The host closes the gate but the action, drawn enabled, is clicked before any Refresh.
        allowed = false;
        host.Find(".lyra-confirm__action").Click();

        Assert.False(answer.IsCompleted);
        Assert.NotNull(_overlays.Dialog);
        // The refused click redrew the action with the closed gate.
        host.WaitForAssertion(() => Assert.True(host.Find(".lyra-confirm__action").HasAttribute("disabled")));
        host.Find(".lyra-confirm__cancel").Click();
        Assert.False(await answer.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ConfirmRequest_CancellingStaysPossible_WhileTheGateIsClosed()
    {
        var host = Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, _overlays));
        var answer = _overlays.ConfirmAsync(new LyraConfirmRequest("Titre", "Question ?") { CanConfirm = () => false });

        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-confirm__cancel")));
        Assert.False(host.Find(".lyra-confirm__cancel").HasAttribute("disabled"));
        host.Find(".lyra-confirm__cancel").Click();

        Assert.False(await answer);
    }

    [Fact]
    public void DangerAction_AccountDeletion_ConfirmStaysDisabledUntilThePasswordIsValid_ThenRunsOnce()
    {
        var page = RenderPage();

        page.Find(".lyra-settings-danger-action button").Click();
        page.WaitForAssertion(() => Assert.NotNull(page.Find(".lyra-confirm__details input#current-password")));
        var field = page.Find(".lyra-confirm__details input#current-password");
        Assert.Equal("password", field.GetAttribute("type"));
        Assert.True(page.Find(".lyra-confirm__action").HasAttribute("disabled"));
        Assert.Equal(LyraDialogInitialFocus.FirstFocusable, _overlays.Dialog!.InitialFocus);

        // Invalid entry: still disabled, and a click on the disabled action runs nothing.
        field.Input("abc");
        page.WaitForAssertion(() => Assert.True(page.Find(".lyra-confirm__action").HasAttribute("disabled")));
        page.Find(".lyra-confirm__action").Click();
        Assert.Equal(0, PageOf(page).Confirmed);
        Assert.NotNull(_overlays.Dialog);

        // Valid entry: the action comes back and the host receives the value through its own field.
        page.Find(".lyra-confirm__details input#current-password").Input("correct horse");
        page.WaitForAssertion(() => Assert.False(page.Find(".lyra-confirm__action").HasAttribute("disabled")));
        page.Find(".lyra-confirm__action").Click();

        page.WaitForAssertion(() => Assert.Null(_overlays.Dialog));
        page.WaitForAssertion(() => Assert.Equal(1, PageOf(page).Confirmed));
        Assert.Equal("correct horse", PageOf(page).ConfirmedWith);
        Assert.Equal(0, PageOf(page).Cancelled);
    }

    [Fact]
    public void DangerAction_AccountDeletion_InvalidAgainAfterBeingValid_DisablesTheActionAgain()
    {
        var page = RenderPage();

        TypeThePasswordOfTheAccountDeletion(page);
        page.WaitForAssertion(() => Assert.False(page.Find(".lyra-confirm__action").HasAttribute("disabled")));

        page.Find("input#current-password").Input("");

        page.WaitForAssertion(() => Assert.True(page.Find(".lyra-confirm__action").HasAttribute("disabled")));
        Assert.Equal(0, PageOf(page).Confirmed);
    }

    [Fact]
    public void DangerAction_AccountDeletion_CancellingOrEscapeRunsNothing_AndTheEntryIsNotKeptByTheComponent()
    {
        var page = RenderPage();

        TypeThePasswordOfTheAccountDeletion(page);
        page.Find(".lyra-confirm__cancel").Click();

        page.WaitForAssertion(() => Assert.Null(_overlays.Dialog));
        Assert.Equal(0, PageOf(page).Confirmed);
        page.WaitForAssertion(() => Assert.Equal(1, PageOf(page).Cancelled));
        // The typed value belongs to the host's field only: nothing of it is on the tile or in the closed dialog.
        Assert.DoesNotContain("correct horse", page.Markup, StringComparison.Ordinal);

        page.Find(".lyra-settings-danger-action button").Click();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[role=dialog]")));
        page.Find("[role=dialog]").KeyDown("Escape");
        page.WaitForAssertion(() => Assert.Null(_overlays.Dialog));
        Assert.Equal(0, PageOf(page).Confirmed);
    }

    [Fact]
    public void DangerAction_CanConfirmFalseWithoutDetails_StillGatesTheDialogAction()
    {
        var calls = 0;
        var host = Render<LyraComponentsHost>(parameters => parameters
            .Add(component => component.OverlayService, _overlays)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraSettingsDangerAction>(0);
                builder.AddComponentParameter(1, nameof(LyraSettingsDangerAction.Title), "Réinitialiser");
                builder.AddComponentParameter(2, nameof(LyraSettingsDangerAction.CanConfirm), false);
                builder.AddComponentParameter(3, nameof(LyraSettingsDangerAction.OnConfirm), EventCallback.Factory.Create(this, () => calls++));
                builder.CloseComponent();
            }));

        host.Find(".lyra-settings-danger-action button").Click();
        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-confirm__action")));

        Assert.True(host.Find(".lyra-confirm__action").HasAttribute("disabled"));
        Assert.Empty(host.FindAll(".lyra-confirm__details"));
        Assert.Equal(LyraDialogInitialFocus.CloseButton, _overlays.Dialog!.InitialFocus);
        host.Find(".lyra-confirm__action").Click();
        Assert.Equal(0, calls);
    }

    [Fact]
    public void DangerAction_DetailsWithoutAHost_ThrowsInsteadOfAskingWithoutTheField()
    {
        var calls = 0;
        var action = Render<LyraSettingsDangerAction>(parameters => parameters
            .Add(component => component.Title, "Supprimer le compte")
            .Add(component => component.ConfirmDetails, (RenderFragment)(builder => builder.AddContent(0, "champ")))
            .Add(component => component.OnConfirm, EventCallback.Factory.Create(this, () => calls++)));

        // The handler fails before its first await, so the click itself reports it.
        var failure = Assert.ThrowsAny<InvalidOperationException>(() => action.Find("button").Click());
        Assert.Contains(nameof(LyraSettingsDangerAction.ConfirmDetails), failure.Message, StringComparison.Ordinal);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void DangerAction_CanConfirmFalseWithoutAHost_NeverAsksTheBrowserNorRunsTheAction()
    {
        var calls = 0;
        var action = Render<LyraSettingsDangerAction>(parameters => parameters
            .Add(component => component.Title, "Supprimer le compte")
            .Add(component => component.CanConfirm, false)
            .Add(component => component.OnConfirm, EventCallback.Factory.Create(this, () => calls++)));

        action.Find("button").Click();

        Assert.Empty(JSInterop.Invocations);
        Assert.Equal(0, calls);
    }

    private IRenderedComponent<PasswordPage> RenderPage() =>
        Render<PasswordPage>(parameters => parameters.Add(component => component.Overlays, _overlays));

    private static PasswordPage PageOf(IRenderedComponent<PasswordPage> page) => page.Instance;

    /// <summary>Opens the account deletion and types the right password into it.</summary>
    private static void TypeThePasswordOfTheAccountDeletion(IRenderedComponent<PasswordPage> page)
    {
        page.Find(".lyra-settings-danger-action button").Click();
        page.WaitForAssertion(() => Assert.NotNull(page.Find("input#current-password")));
        page.Find("input#current-password").Input("correct horse");
    }

    /// <summary>A settings page as a client application writes it: its own field in the details, its own validity.</summary>
    private sealed class PasswordPage : ComponentBase
    {
        private string _password = string.Empty;

        [Parameter]
        public LyraOverlayService Overlays { get; set; } = default!;

        public int Confirmed { get; private set; }

        public int Cancelled { get; private set; }

        public string? ConfirmedWith { get; private set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<LyraComponentsHost>(0);
            builder.AddComponentParameter(1, nameof(LyraComponentsHost.OverlayService), Overlays);
            builder.AddComponentParameter(2, nameof(LyraComponentsHost.ChildContent), (RenderFragment)(host =>
            {
                host.OpenComponent<LyraSettingsDangerAction>(0);
                host.AddComponentParameter(1, nameof(LyraSettingsDangerAction.Title), "Supprimer le compte");
                host.AddComponentParameter(2, nameof(LyraSettingsDangerAction.CanConfirm), _password.Length >= 8);
                host.AddComponentParameter(3, nameof(LyraSettingsDangerAction.ConfirmDetails), (RenderFragment)(details =>
                {
                    details.OpenElement(0, "input");
                    details.AddAttribute(1, "type", "password");
                    details.AddAttribute(2, "id", "current-password");
                    details.AddAttribute(3, "autocomplete", "current-password");
                    details.AddAttribute(4, "oninput", EventCallback.Factory.Create<ChangeEventArgs>(this, change => _password = change.Value?.ToString() ?? string.Empty));
                    details.CloseElement();
                }));
                host.AddComponentParameter(4, nameof(LyraSettingsDangerAction.OnConfirm), EventCallback.Factory.Create(this, () =>
                {
                    Confirmed++;
                    ConfirmedWith = _password;
                }));
                host.AddComponentParameter(5, nameof(LyraSettingsDangerAction.OnCancel), EventCallback.Factory.Create(this, () =>
                {
                    Cancelled++;
                    _password = string.Empty;
                }));
                host.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }
}
