using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The intention of a dialog (tinted header and footer, a round mark before the title, a discreet close
/// button) and the "⋮" overflow menu (borderless trigger, vertical menu, focus given back).
/// </summary>
public sealed class DialogIntentAndOverflowMenuTests : LyraBunitContext
{
    private const string FocusModule = LyraModules.Focus;

    // ---- dialog intention -----------------------------------------------------------------------

    [Theory]
    [InlineData(LyraTone.Accent, "lyra-dialog--intent-accent", LyraSeverity.Info)]
    [InlineData(LyraTone.Info, "lyra-dialog--intent-info", LyraSeverity.Info)]
    [InlineData(LyraTone.Success, "lyra-dialog--intent-success", LyraSeverity.Success)]
    [InlineData(LyraTone.Warning, "lyra-dialog--intent-warning", LyraSeverity.Warning)]
    [InlineData(LyraTone.Danger, "lyra-dialog--intent-danger", LyraSeverity.Danger)]
    public void Dialog_WithAnIntention_TintsItsBandsAndLeadsTheTitleWithTheGlyphOfTheSameSeverity(LyraTone intent, string expectedClass, LyraSeverity severity)
    {
        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Title, "Annuler l'exécution")
            .Add(component => component.Intent, intent)
            .AddChildContent("Continuer ?"));

        Assert.Contains(expectedClass, dialog.Find(".lyra-dialog").ClassList);
        var mark = dialog.Find(".lyra-dialog__header > .lyra-dialog__intent");
        Assert.Equal("true", mark.GetAttribute("aria-hidden"));
        // The glyph is the one the alert and the notification draw for the severity of the same name.
        var alert = Render<LyraAlert>(parameters => parameters.Add(component => component.Severity, severity).AddChildContent("x"));
        Assert.Equal(alert.Find(".lyra-alert__glyph path").GetAttribute("d"), mark.QuerySelector("svg.lyra-dialog__glyph path")!.GetAttribute("d"));
        // The mark leads the title and does not enter the heading that names the dialog.
        Assert.Equal("lyra-dialog__title", mark.NextElementSibling!.ClassName);
        Assert.Equal("Annuler l'exécution", dialog.Find(".lyra-dialog__title").TextContent);
    }

    [Fact]
    public void Dialog_IntentionIcon_CanBeReplaced()
    {
        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Title, "Paramètres d'exécution")
            .Add(component => component.Intent, LyraTone.Accent)
            .Add(component => component.Icon, builder => builder.AddMarkupContent(0, "<span class=\"host-icon\"></span>")));

        Assert.NotNull(dialog.Find(".lyra-dialog__intent .host-icon"));
        Assert.Empty(dialog.FindAll(".lyra-dialog__intent svg"));
    }

    [Fact]
    public void Dialog_WithoutIntention_HasNoMarkAndNoIntentClass()
    {
        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Title, "Confirmation")
            .Add(component => component.Icon, builder => builder.AddContent(0, "ignored")));

        Assert.Empty(dialog.FindAll(".lyra-dialog__intent"));
        Assert.DoesNotContain("intent", dialog.Find(".lyra-dialog").ClassName, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LyraButtonVariant.Danger, "lyra-dialog--intent-warning")]
    [InlineData(LyraButtonVariant.Primary, "lyra-dialog--intent-accent")]
    public void ConfirmAsync_DerivesTheIntentionFromTheActionUnlessGiven(LyraButtonVariant variant, string expectedClass)
    {
        using var service = new LyraOverlayService();
        var host = Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, service));

        _ = service.ConfirmAsync(new LyraConfirmRequest("Annuler l'exécution", "Ses étapes en cours seront arrêtées.") { ConfirmVariant = variant });

        host.WaitForAssertion(() => Assert.Contains(expectedClass, host.Find(".lyra-dialog").ClassList));
        service.CloseDialog(false);

        _ = service.ConfirmAsync(new LyraConfirmRequest("Publier", "Publier la page ?") { ConfirmVariant = variant, Intent = LyraTone.Danger });
        host.WaitForAssertion(() => Assert.Contains("lyra-dialog--intent-danger", host.Find(".lyra-dialog").ClassList));
    }

    [Fact]
    public void DialogRequest_PassesItsIntentionToTheDialog()
    {
        using var service = new LyraOverlayService();
        var host = Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, service));

        service.OpenDialog(new LyraDialogRequest("Créer une alerte", builder => builder.AddContent(0, "Formulaire")) { Intent = LyraTone.Accent });

        host.WaitForAssertion(() => Assert.Contains("lyra-dialog--intent-accent", host.Find(".lyra-dialog").ClassList));
        Assert.Equal(LyraTone.Neutral, new LyraDialogRequest("Titre", _ => { }).Intent);
    }

    [Fact]
    public void Stylesheet_BandsAreOneHeightAndTheCloseButtonIsDiscreet()
    {
        var header = BodyWith(".lyra-dialog__header", "min-block-size");
        Assert.Equal("calc(var(--lyra-control-height) + 2 * (var(--lyra-card-pad) - 2px))", ShippedLookTests.Value(header, "min-block-size"));
        var close = ShippedLookTests.Body(".lyra-dialog .lyra-dialog__close");
        Assert.Equal("transparent", ShippedLookTests.Value(close, "background"));
        Assert.Equal("var(--lyra-control-height)", ShippedLookTests.Value(close, "block-size"));
        Assert.Equal("0", ShippedLookTests.Value(close, "border"));
        // The drawn button is smaller, its target keeps the audited 44 px.
        Assert.Equal("min(0px, calc((var(--lyra-control-height) - 2.75rem) / 2))", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-dialog .lyra-dialog__close::before"), "inset"));
        // The bands stay neutral whatever the intention (recette R2-029): only the mark takes its tint.
        Assert.DoesNotContain(ShippedLookTests.Rules(), rule => rule.Selector.Contains("lyra-dialog--intent", StringComparison.Ordinal)
            && rule.Selector.Contains("lyra-dialog__footer", StringComparison.Ordinal));
        Assert.StartsWith("var(--lyra-dialog-band,", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-dialog__intent"), "background"), StringComparison.Ordinal);
        Assert.Equal("var(--lyra-color-warning-subtle)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-dialog--intent-warning"), "--lyra-dialog-band"));
        Assert.Equal("var(--lyra-color-accent-subtle)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-dialog--intent-accent"), "--lyra-dialog-band"));
    }

    // ---- overflow menu --------------------------------------------------------------------------

    [Fact]
    public void OverflowMenu_Trigger_IsABorderlessThreeDotButtonThatAnnouncesItsMenu()
    {
        var menu = Render<LyraOverflowMenu>(parameters => parameters
            .Add(component => component.ChildContent, Items(_ => { })));

        var trigger = menu.Find("button.lyra-overflow-menu__trigger");
        Assert.Contains("lyra-button--ghost", trigger.ClassList);
        Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Equal("Plus d'actions", trigger.GetAttribute("aria-label"));
        Assert.NotNull(trigger.QuerySelector("svg.lyra-icon"));
        Assert.Empty(menu.FindAll("[role=menu]"));
    }

    [Fact]
    public void OverflowMenu_Click_OpensAVerticalMenuAndPlacesItThroughTheScript()
    {
        var module = JSInterop.SetupModule(FocusModule);
        var menu = Render<LyraOverflowMenu>(parameters => parameters
            .Add(component => component.Id, "row-actions")
            .Add(component => component.Label, "Actions du pipeline")
            .Add(component => component.ChildContent, Items(_ => { })));

        menu.Find(".lyra-overflow-menu__trigger").Click();

        var popup = menu.Find("#row-actions-menu");
        Assert.Equal("menu", popup.GetAttribute("role"));
        Assert.Equal("Actions du pipeline", popup.GetAttribute("aria-label"));
        Assert.Equal("true", menu.Find(".lyra-overflow-menu__trigger").GetAttribute("aria-expanded"));
        Assert.Equal("row-actions-menu", menu.Find(".lyra-overflow-menu__trigger").GetAttribute("aria-controls"));
        var items = menu.FindAll("[role=menuitem]");
        Assert.Equal(["Modifier", "Supprimer"], items.Select(item => item.QuerySelector(".lyra-menu__label")!.TextContent));
        Assert.All(items, item => Assert.Equal("-1", item.GetAttribute("tabindex")));
        // The rows are menu rows, not buttons: the grid's button rules cannot size them.
        Assert.All(items, item => Assert.DoesNotContain("lyra-button", item.ClassList));
        menu.WaitForAssertion(() => Assert.Single(module.Invocations, call => call.Identifier == "openMenu"));
        Assert.Equal("row-actions-menu", module.Invocations.First(call => call.Identifier == "openMenu").Arguments[0]);
    }

    [Fact]
    public void EveryMenu_IsNeverTallerThanTheWindow_AndScrollsInsideItself()
    {
        // recette: 25 commands in the editor's "⋮" menu ran below a 720px window, out of reach.
        var menu = ShippedLookTests.Rules().Last(rule => rule.Selector == ".lyra-menu" && rule.Body.Contains("max-block-size", StringComparison.Ordinal)).Body;
        // The dynamic window height, after a static fallback for browsers without dvh.
        Assert.Contains("max-block-size: calc(100dvh - 16px)", menu, StringComparison.Ordinal);
        Assert.Equal("auto", ShippedLookTests.Value(menu, "overflow-y"));
        Assert.Equal("contain", ShippedLookTests.Value(menu, "overscroll-behavior"));
    }

    [Fact]
    public void OverflowMenu_Item_ClosesTheMenuWithTheFocusBackBeforeItsActionRuns()
    {
        var module = JSInterop.SetupModule(FocusModule);
        var calls = new List<string>();
        var menu = Render<LyraOverflowMenu>(parameters => parameters
            .Add(component => component.ChildContent, Items(label => calls.Add($"{label}:{module.Invocations.Count(call => call.Identifier == "closeMenu")}"))));

        menu.Find(".lyra-overflow-menu__trigger").Click();
        menu.WaitForAssertion(() => Assert.Single(module.Invocations, call => call.Identifier == "openMenu"));
        menu.Find(".lyra-menu__item").Click();

        // The menu was closed (focus restored) once when the action ran.
        Assert.Equal(["Modifier:1"], calls);
        var close = module.Invocations.Single(call => call.Identifier == "closeMenu");
        Assert.Equal(true, close.Arguments[1]);
        Assert.Empty(menu.FindAll("[role=menu]"));
        Assert.Equal("false", menu.Find(".lyra-overflow-menu__trigger").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void OverflowMenu_TriggerClickedAgain_ClosesTheMenu()
    {
        JSInterop.SetupModule(FocusModule);
        var menu = Render<LyraOverflowMenu>(parameters => parameters
            .Add(component => component.ChildContent, Items(_ => { })));

        menu.Find(".lyra-overflow-menu__trigger").Click();
        Assert.Single(menu.FindAll("[role=menu]"));
        menu.Find(".lyra-overflow-menu__trigger").Click();
        Assert.Empty(menu.FindAll("[role=menu]"));
    }

    [Fact]
    public void OverflowMenu_DisabledItem_IsSkippedAndRunsNothing()
    {
        JSInterop.SetupModule(FocusModule);
        var ran = false;
        var menu = Render<LyraOverflowMenu>(parameters => parameters
            .Add(component => component.ChildContent, builder =>
            {
                builder.OpenComponent<LyraMenuItem>(0);
                builder.AddComponentParameter(1, nameof(LyraMenuItem.Disabled), true);
                builder.AddComponentParameter(2, nameof(LyraMenuItem.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, () => ran = true));
                builder.AddComponentParameter(3, nameof(LyraMenuItem.ChildContent), (RenderFragment)(label => label.AddContent(0, "Publier")));
                builder.CloseComponent();
            }));

        menu.Find(".lyra-overflow-menu__trigger").Click();
        var item = menu.Find("[role=menuitem]");
        Assert.True(item.HasAttribute("disabled"));
        Assert.False(ran);
    }

    [Fact]
    public void OverflowMenu_InsideAHost_IsDrawnInTheOverlayPortal()
    {
        JSInterop.SetupModule(FocusModule);
        using var service = new LyraOverlayService();
        var host = Render<LyraComponentsHost>(parameters => parameters
            .Add(component => component.OverlayService, service)
            .AddChildContent(builder =>
            {
                builder.OpenComponent<LyraOverflowMenu>(0);
                builder.AddComponentParameter(1, nameof(LyraOverflowMenu.ChildContent), Items(_ => { }));
                builder.CloseComponent();
            }));

        host.Find(".lyra-overflow-menu__trigger").Click();

        host.WaitForAssertion(() => Assert.NotNull(host.Find(".lyra-overlay-portal__entry--overflowmenu .lyra-overflow-menu__popup")));
        Assert.Empty(host.FindAll(".lyra-overflow-menu > .lyra-overflow-menu__popup"));
    }

    [Fact]
    public void Stylesheet_OverflowMenu_HasNoFrameAtRestAndAFixedIconColumn()
    {
        Assert.Equal("transparent", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-overflow-menu > .lyra-overflow-menu__trigger"), "border-color"));
        var popup = BodyWith(".lyra-menu", "backdrop-filter");
        Assert.Equal("fixed", ShippedLookTests.Value(popup, "position"));
        Assert.Equal("var(--lyra-menu-x, var(--lyra-space-md))", ShippedLookTests.Value(popup, "left"));
        var icon = ShippedLookTests.Body(".lyra-menu__icon");
        Assert.Equal("1.25rem", ShippedLookTests.Value(icon, "inline-size"));
        Assert.Equal("none", ShippedLookTests.Value(icon, "flex"));
    }

    internal static string BodyWith(string selector, string declaration) =>
        ShippedLookTests.Rules().First(rule => rule.Selector == selector && rule.Body.Contains(declaration, StringComparison.Ordinal)).Body;

    private RenderFragment Items(Action<string> clicked) => builder =>
    {
        AddItem(builder, 0, "Modifier", clicked);
        AddItem(builder, 10, "Supprimer", clicked);
    };

    private void AddItem(RenderTreeBuilder builder, int sequence, string label, Action<string> clicked)
    {
        builder.OpenComponent<LyraMenuItem>(sequence);
        builder.AddComponentParameter(sequence + 1, nameof(LyraMenuItem.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, () => clicked(label)));
        builder.AddComponentParameter(sequence + 2, nameof(LyraMenuItem.Icon), (RenderFragment)(icon =>
        {
            icon.OpenComponent<LyraIcon>(0);
            icon.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Edit);
            icon.CloseComponent();
        }));
        builder.AddComponentParameter(sequence + 3, nameof(LyraMenuItem.ChildContent), (RenderFragment)(text => text.AddContent(0, label)));
        builder.CloseComponent();
    }
}
