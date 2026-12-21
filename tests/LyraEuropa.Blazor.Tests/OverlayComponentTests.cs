using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class OverlayComponentTests : LyraBunitContext
{
    public OverlayComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void ToggleAndSplitButtons_ExposeControlledStatesAndKeyboardMenu()
    {
        var pressed = false;
        var toggle = Render<LyraToggleButton>(parameters => parameters
            .Add(component => component.Value, pressed)
            .Add(component => component.ValueChanged, value => pressed = value)
            .AddChildContent("Activer"));

        toggle.Find("button").Click();
        Assert.True(pressed);

        var clicked = false;
        var itemClicked = false;
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Enregistrer")
            .Add(component => component.OnClick, () => clicked = true)
            .AddChildContent<LyraMenuItem>(item => item
                .Add(component => component.OnClick, () => itemClicked = true)
                .AddChildContent("Dupliquer")));

        split.Find(".lyra-split-button__main").Click();
        split.Find(".lyra-split-button__toggle").KeyDown("ArrowDown");

        Assert.True(clicked);
        Assert.NotNull(split.Find("[role=menu]"));
        Assert.Equal("true", split.Find(".lyra-split-button__toggle").GetAttribute("aria-expanded"));

        split.Find("[role=menuitem]").Click();
        Assert.True(itemClicked);
        // Choosing an item closes the menu before its action runs.
        Assert.Empty(split.FindAll("[role=menu]"));
        Assert.Equal("false", split.Find(".lyra-split-button__toggle").GetAttribute("aria-expanded"));

        var disabledClicked = false;
        var disabledItem = Render<LyraMenuItem>(parameters => parameters
            .Add(component => component.Disabled, true)
            .Add(component => component.OnClick, () => disabledClicked = true)
            .AddChildContent("Indisponible"));
        disabledItem.Find("button").Click();
        Assert.False(disabledClicked);
    }

    [Fact]
    public void OverlayService_DrivesDialogAndNotificationHost()
    {
        var service = new LyraOverlayService();
        var host = Render<LyraComponentsHost>(parameters => parameters
            .Add(component => component.OverlayService, service)
            .AddChildContent("Application"));

        service.OpenDialog(new LyraDialogRequest("Confirmation", Content("Continuer ?")));
        service.Notify("Enregistré", LyraSeverity.Success, "Succès");

        host.WaitForAssertion(() => Assert.Contains("Confirmation", host.Markup, StringComparison.Ordinal));
        Assert.Contains("Enregistré", host.Markup, StringComparison.Ordinal);
        Assert.Equal("dialog", host.Find(".lyra-dialog").GetAttribute("role"));
        Assert.Equal("status", host.Find(".lyra-notification").GetAttribute("role"));

        host.Find(".lyra-dialog__close").Click();
        host.Find(".lyra-notification__dismiss").Click();

        Assert.Null(service.Dialog);
        Assert.Empty(service.Notifications);
        Assert.DoesNotContain("style=", host.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ComponentsHost_ReplacesItsObservedOverlayService()
    {
        using var first = new LyraOverlayService();
        using var second = new LyraOverlayService();
        var host = Render<LyraComponentsHost>(parameters => parameters
            .Add(component => component.OverlayService, first));

        first.Notify("Premier", duration: TimeSpan.Zero);
        host.WaitForAssertion(() => Assert.Contains("Premier", host.Markup, StringComparison.Ordinal));

        host.Render(parameters => parameters.Add(component => component.OverlayService, second));
        first.Notify("Ancien", duration: TimeSpan.Zero);
        second.Notify("Nouveau", duration: TimeSpan.Zero);

        host.WaitForAssertion(() => Assert.Contains("Nouveau", host.Markup, StringComparison.Ordinal));
        Assert.DoesNotContain("Ancien", host.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void OverlayService_RendersAndInvokesAnExplicitDialogFooterAction()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);
        service.OpenDialog(new LyraDialogRequest("Confirmation", Content("Continuer ?"))
        {
            FooterContent = builder =>
            {
                builder.OpenElement(0, "button");
                builder.AddAttribute(1, "type", "button");
                builder.AddAttribute(2, "onclick", EventCallback.Factory.Create(this, () => service.CloseDialog()));
                builder.AddContent(3, "Fermer");
                builder.CloseElement();
            }
        });

        host.WaitForAssertion(() => Assert.Equal("Fermer", host.Find(".lyra-dialog__footer button").TextContent));
        host.Find(".lyra-dialog__footer button").Click();

        Assert.Null(service.Dialog);
        Assert.Empty(host.FindAll(".lyra-dialog"));
    }

    [Fact]
    public async Task ConfirmAsync_PutsTheActionFirstAndCancelAfterItInNeutralSecondary_EachWithAnIcon()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        var pending = service.ConfirmAsync(new LyraConfirmRequest("Supprimer le dossier", "Le dossier sera retiré.")
        {
            ConfirmText = "Supprimer",
            ConfirmVariant = LyraButtonVariant.Danger,
            ConfirmIcon = LyraIconName.Delete
        });

        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll(".lyra-dialog__footer .lyra-button").Count));
        var buttons = host.FindAll(".lyra-dialog__footer .lyra-button");
        Assert.Equal("Le dossier sera retiré.", host.Find(".lyra-dialog__content .lyra-confirm__message").TextContent);
        Assert.Contains("lyra-confirm__action", buttons[0].ClassList);
        Assert.Contains("lyra-button--danger", buttons[0].ClassList);
        Assert.Equal("Supprimer", buttons[0].QuerySelector("span.lyra-button__content > span")!.TextContent);
        Assert.NotNull(buttons[0].QuerySelector("svg.lyra-icon"));
        Assert.Contains("lyra-confirm__cancel", buttons[1].ClassList);
        Assert.Contains("lyra-button--secondary", buttons[1].ClassList);
        Assert.DoesNotContain("lyra-button--danger", buttons[1].ClassList);
        Assert.Equal("Annuler", buttons[1].QuerySelector("span.lyra-button__content > span")!.TextContent);
        Assert.NotNull(buttons[1].QuerySelector("svg.lyra-icon"));

        buttons[0].Click();

        Assert.True(await pending);
        Assert.Null(service.Dialog);
    }

    private static LyraConfirmRequest PublishRequest => new("Publier", "Publier la page ?");

    [Fact]
    public async Task ConfirmAsync_DefaultsToAPrimaryConfirmAndAnswersFalseOnCancel()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        var pending = service.ConfirmAsync(PublishRequest);

        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-confirm__cancel")));
        var action = host.Find(".lyra-confirm__action");
        Assert.Contains("lyra-button--primary", action.ClassList);
        Assert.Equal("Confirmer", action.QuerySelector("span.lyra-button__content > span")!.TextContent);

        host.Find(".lyra-confirm__cancel").Click();

        Assert.False(await pending);
    }

    [Fact]
    public async Task OpenDialogAsyncOfComponent_RendersTheComponentWithItsParameters_AndAnswersItsResult()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        var pending = service.OpenDialogAsync<LyraText>(
            "Renommer",
            new Dictionary<string, object?>
            {
                [nameof(LyraText.ChildContent)] = (RenderFragment)(content => content.AddContent(0, "Contenu du dialogue")),
                [nameof(LyraText.Class)] = "dialog-probe",
            });

        host.WaitForAssertion(() => Assert.Equal("Contenu du dialogue", host.Find(".dialog-probe").TextContent));
        Assert.Equal("Renommer", service.Dialog!.Title);

        service.CloseDialog("fait");

        Assert.Equal("fait", await pending);
        Assert.Null(service.Dialog);
    }

    [Fact]
    public async Task ConfirmAsync_ClosedAnyOtherWay_AnswersFalse()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        var pending = service.ConfirmAsync(PublishRequest);
        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-dialog__close")));
        host.Find(".lyra-dialog__close").Click();

        Assert.False(await pending);
    }

    [Fact]
    public void ToggleAndSplitButtons_TakeTheButtonSizes()
    {
        var toggle = Render<LyraToggleButton>(parameters => parameters
            .Add(component => component.Size, LyraControlSize.Small)
            .AddChildContent("Épingler"));
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Publier")
            .Add(component => component.Size, LyraControlSize.Large));
        var resting = Render<LyraToggleButton>(parameters => parameters.AddChildContent("Épingler"));

        Assert.Contains("lyra-toggle-button--small", toggle.Find("button").ClassList);
        Assert.Contains("lyra-split-button--large", split.Find(".lyra-split-button").ClassList);
        Assert.Contains("lyra-toggle-button--medium", resting.Find("button").ClassList);
        // The menu part carries an icon of the catalogue rather than a text glyph.
        Assert.NotNull(split.Find(".lyra-split-button__toggle svg.lyra-icon"));
    }

    [Fact]
    public void OverlayService_BoundsAndExpiresNotifications()
    {
        using var service = new LyraOverlayService(notificationCapacity: 2, defaultNotificationDuration: TimeSpan.FromMilliseconds(20));
        var host = Render<LyraComponentsHost>(parameters => parameters
            .Add(component => component.OverlayService, service));

        service.Notify("Premier", duration: TimeSpan.Zero);
        service.Notify("Deuxième", duration: TimeSpan.Zero);
        service.Notify("Troisième", duration: TimeSpan.Zero);

        Assert.Equal(2, service.Notifications.Count);
        Assert.DoesNotContain(service.Notifications, notification => notification.Message == "Premier");

        service.Notify("Temporaire");
        host.WaitForAssertion(
            () => Assert.DoesNotContain(service.Notifications, notification => notification.Message == "Temporaire"),
            TimeSpan.FromSeconds(2));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(0, "lyra-tooltip--delay-0")]
    [InlineData(500, "lyra-tooltip--delay-500")]
    [InlineData(349, "lyra-tooltip--delay-300")]
    [InlineData(350, "lyra-tooltip--delay-400")]
    [InlineData(9000, "lyra-tooltip--delay-2000")]
    public void Tooltip_Delay_IsDrawnAtAHundredMillisecondStep(int? milliseconds, string? expectedClass)
    {
        var tooltip = Render<LyraTooltip>(parameters => parameters
            .Add(component => component.Text, "Information")
            .Add(component => component.Delay, milliseconds is { } ms ? TimeSpan.FromMilliseconds(ms) : null)
            .AddChildContent("Aide"));

        var delayClasses = tooltip.Find(".lyra-tooltip").ClassList.Where(name => name.StartsWith("lyra-tooltip--delay-", StringComparison.Ordinal)).ToList();
        string[] expected = expectedClass is null ? [] : [expectedClass];
        Assert.Equal(expected, delayClasses);
        Assert.DoesNotContain("style=", tooltip.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TooltipAndContextMenu_AreKeyboardAccessible()
    {
        var tooltip = Render<LyraTooltip>(parameters => parameters
            .Add(component => component.Id, "help")
            .Add(component => component.Text, "Information")
            .AddChildContent("Aide"));

        Assert.Equal("help-content", tooltip.Find(".lyra-tooltip__trigger").GetAttribute("aria-describedby"));
        Assert.Equal("tooltip", tooltip.Find("#help-content").GetAttribute("role"));
        Assert.Null(tooltip.Find(".lyra-tooltip__trigger").GetAttribute("tabindex"));

        var focusableTooltip = Render<LyraTooltip>(parameters => parameters
            .Add(component => component.Text, "Information")
            .Add(component => component.Focusable, true)
            .AddChildContent("Texte non interactif"));
        Assert.Equal("0", focusableTooltip.Find(".lyra-tooltip__trigger").GetAttribute("tabindex"));

        var open = false;
        var menu = Render<LyraContextMenu>(parameters => parameters
            .Add(component => component.Open, open)
            .Add(component => component.OpenChanged, value => open = value)
            .Add(component => component.TriggerContent, Content("Cible"))
            .AddChildContent<LyraMenuItem>(item => item.AddChildContent("Action")));

        menu.Find(".lyra-context-menu").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs
        {
            Key = "F10",
            ShiftKey = true
        });

        Assert.True(open);
    }

    [Fact]
    public void DialogAndUrgentNotification_ExposeAccessibleSemantics()
    {
        var open = true;
        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Id, "confirm")
            .Add(component => component.Open, open)
            .Add(component => component.OpenChanged, value => open = value)
            .Add(component => component.Title, "Confirmation")
            .AddChildContent("Continuer ?"));

        var dialogElement = dialog.Find("[role=dialog]");
        Assert.Equal("true", dialogElement.GetAttribute("aria-modal"));
        Assert.Equal("confirm-title", dialogElement.GetAttribute("aria-labelledby"));
        Assert.Equal("Confirmation", dialog.Find("#confirm-title").TextContent);
        Assert.Equal(2, dialog.FindAll(".lyra-visually-hidden").Count);
        dialogElement.KeyDown("Escape");
        Assert.False(open);

        var notification = Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Échec")
            .Add(component => component.Severity, LyraSeverity.Danger));
        Assert.Equal("alert", notification.Find("article").GetAttribute("role"));
        Assert.Equal("assertive", notification.Find("article").GetAttribute("aria-live"));
    }

    [Fact]
    public void OverlayHost_StacksDialogsAndRestoresThePreviousOne()
    {
        var host = Render<OverlayPortalTestHost>();

        host.InvokeAsync(host.Instance.OpenNestedDialogs);
        host.WaitForAssertion(() =>
        {
            var dialogs = host.FindAll(".lyra-dialog");
            Assert.Equal(2, dialogs.Count);
            Assert.Equal("true", dialogs[0].GetAttribute("aria-hidden"));
            Assert.True(dialogs[0].HasAttribute("inert"));
            Assert.Contains("Second", dialogs[1].TextContent, StringComparison.Ordinal);
            Assert.NotEqual(dialogs[0].GetAttribute("aria-labelledby"), dialogs[1].GetAttribute("aria-labelledby"));
        });
        host.FindAll(".lyra-dialog__close")[1].Click();

        host.WaitForAssertion(() =>
        {
            Assert.Single(host.FindAll(".lyra-dialog"));
            Assert.Contains("Premier", host.Find(".lyra-dialog__title").TextContent, StringComparison.Ordinal);
            Assert.False(host.Find(".lyra-dialog").HasAttribute("inert"));
        });
        host.Find(".lyra-dialog__close").Click();
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".lyra-dialog")));
    }

    [Fact]
    public void ContextMenu_UsesTheCentralPortalAndEscapeRemovesItsEntry()
    {
        var host = Render<OverlayPortalTestHost>();
        host.Find(".lyra-context-menu").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs
        {
            Key = "F10",
            ShiftKey = true
        });

        host.WaitForAssertion(() =>
        {
            Assert.True(host.Instance.MenuOpen);
            Assert.Equal("1", host.Find(".lyra-overlay-portal").GetAttribute("data-overlay-count"));
            Assert.Equal("menu", host.Find(".lyra-overlay-portal .lyra-context-menu__popup").GetAttribute("role"));
        });

        host.Find(".lyra-overlay-portal .lyra-context-menu__popup").KeyDown("Escape");
        host.WaitForAssertion(() =>
        {
            Assert.False(host.Instance.MenuOpen);
            Assert.Empty(host.FindAll(".lyra-overlay-portal"));
        });
    }

    [Fact]
    public void MenuAndDialog_DelegateFocusMovementAndRestorationToTheStaticModule()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Actions")
            .AddChildContent<LyraMenuItem>(item => item.AddChildContent("Dupliquer")));

        split.Find(".lyra-split-button__toggle").Click();
        split.WaitForAssertion(() => Assert.Single(module.Invocations["openMenu"]));
        split.Find("[role=menu]").KeyDown("End");

        split.WaitForAssertion(() => Assert.Single(module.Invocations["moveMenuFocus"]));

        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Title, "Confirmation"));
        dialog.WaitForAssertion(() =>
        {
            Assert.Single(module.Invocations["activateDialog"]);
        });

        var sentinels = dialog.FindAll("[data-focus-sentinel]");
        sentinels[0].Focus();
        sentinels[1].Focus();
        dialog.WaitForAssertion(() =>
        {
            var boundaries = module.Invocations["focusBoundary"];
            Assert.Equal(2, boundaries.Count);
            Assert.Equal(true, boundaries[0].Arguments[1]);
            Assert.Equal(false, boundaries[1].Arguments[1]);
        });

        dialog.Render(parameters => parameters
            .Add(component => component.Open, false)
            .Add(component => component.Title, "Confirmation"));
        dialog.WaitForAssertion(() => Assert.Single(module.Invocations["restoreFocus"]));
    }

    [Fact]
    public async Task OpenDialogAsync_HandsTheClosingResultToItsCaller()
    {
        using var service = new LyraOverlayService();
        var request = new LyraDialogRequest("Confirmer", Content("Supprimer ?"));

        var pending = service.OpenDialogAsync(request);
        Assert.False(pending.IsCompleted);
        Assert.Same(request, service.Dialog);

        service.CloseDialog("deleted");

        Assert.Equal("deleted", await pending);
        Assert.Null(service.Dialog);
    }

    [Fact]
    public async Task DismissingADialogAnyOtherWayAnswersItsCallerWithNull()
    {
        using var service = new LyraOverlayService();

        var pending = service.OpenDialogAsync(new LyraDialogRequest("Confirmer", Content("Supprimer ?")));
        service.CloseDialog();

        Assert.Null(await pending);
    }

    [Fact]
    public void DialogTitleContent_ReplacesTheTextInsideTheNamingHeading_AndTitleStaysTheDefault()
    {
        var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        service.OpenDialog(new LyraDialogRequest("Raccourcis", Content("Liste"))
        {
            TitleContent = builder =>
            {
                builder.OpenElement(0, "span");
                builder.AddAttribute(1, "class", "title-marker");
                builder.AddContent(2, "Raccourcis clavier");
                builder.CloseElement();
            }
        });

        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-dialog__title .title-marker")));
        var dialog = host.Find(".lyra-dialog");
        var heading = host.Find(".lyra-dialog__title");
        Assert.Equal(heading.Id, dialog.GetAttribute("aria-labelledby"));
        Assert.Equal("Raccourcis clavier", heading.TextContent.Trim());

        service.CloseDialog();
        service.OpenDialog(new LyraDialogRequest("Confirmation", Content("Continuer ?")));
        host.WaitForAssertion(() => Assert.Equal("Confirmation", host.Find(".lyra-dialog__title").TextContent.Trim()));
    }
    [Fact]
    public async Task ReopeningTheSameRequestAnswersTheCallerItDisplaces()
    {
        using var service = new LyraOverlayService();

        // The same instance twice is what a consumer holding one request in a field produces on a
        // double click. The first caller must be answered rather than left waiting for ever.
        var request = new LyraDialogRequest("Confirmer", Content("Supprimer ?"));
        var first = service.OpenDialogAsync(request);
        var second = service.OpenDialogAsync(request);

        Assert.Null(await first);
        Assert.False(second.IsCompleted);

        service.CloseDialog("deleted");
        Assert.Equal("deleted", await second);
    }

    [Fact]
    public async Task DisposingTheServiceReleasesEveryCallerStillWaiting()
    {
        var service = new LyraOverlayService();
        var pending = service.OpenDialogAsync(new LyraDialogRequest("Confirmer", Content("Supprimer ?")));

        service.Dispose();

        Assert.Null(await pending);
    }

    [Fact]
    public void ComponentsHost_SwappedService_ReachesTheChildrenAlreadyOnThePage()
    {
        using var first = new LyraOverlayService();
        using var second = new LyraOverlayService();
        var host = Render<LyraComponentsHost>(parameters => parameters
            .Add(component => component.OverlayService, first)
            .AddChildContent<OverlayServiceProbe>());
        Assert.Same(first, host.FindComponent<OverlayServiceProbe>().Instance.Service);

        host.Render(parameters => parameters.Add(component => component.OverlayService, second));

        Assert.Same(second, host.FindComponent<OverlayServiceProbe>().Instance.Service);
    }

    /// <summary>A child that only reads the service its host cascades.</summary>
    public sealed class OverlayServiceProbe : ComponentBase
    {
        [CascadingParameter]
        public LyraOverlayService? Service { get; set; }
    }

    private static RenderFragment Content(string value) => builder => builder.AddContent(0, value);
}
