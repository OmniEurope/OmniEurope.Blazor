using Bunit;
using Bunit.TestDoubles;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The unsaved-changes guard, the selectable card, the labelled check box and switch, the sign-up line
/// of the sign-in page, the back button look, the icon of a description item, the first line number
/// of a code excerpt, the appearance window and the loading bar of a grid.
/// </summary>
public sealed class FormAndPageAdditionsTests : LyraBunitContext
{
    // ---- unsaved changes ------------------------------------------------------------------------

    /// <summary>Renders a guard, with or without changes, inside a host on <paramref name="service"/>.</summary>
    private (IRenderedComponent<LyraComponentsHost> Host, NavigationManager Navigation) RenderGuarded(LyraOverlayService service, bool hasChanges)
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        var host = Render<LyraComponentsHost>(parameters => parameters
            .Add(component => component.OverlayService, service)
            .AddChildContent(Guard(hasChanges)));
        return (host, navigation);
    }

    [Fact]
    public async Task Guard_WithChanges_AsksBeforeAnInternalNavigation_AndStayKeepsThePage()
    {
        using var service = new LyraOverlayService();
        var (host, navigation) = RenderGuarded(service, hasChanges: true);
        var start = navigation.Uri;

        _ = host.InvokeAsync(() => navigation.NavigateTo("/ailleurs"));

        host.WaitForAssertion(() => Assert.Equal("Modifications non enregistrées", host.Find(".lyra-dialog__title").TextContent), TimeSpan.FromSeconds(10));
        Assert.Contains("lyra-dialog--intent-warning", host.Find(".lyra-dialog").ClassList);
        Assert.Equal("Quitter sans enregistrer", host.Find(".lyra-confirm__action span.lyra-button__content > span").TextContent);
        Assert.Contains("lyra-button--danger", host.Find(".lyra-confirm__action").ClassList);
        host.Find(".lyra-confirm__cancel").Click();

        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".lyra-dialog")), TimeSpan.FromSeconds(10));
        // The navigation manager records the prevented attempt when the location-changing handler
        // returns, after the last render of the dialog: WaitForAssertion only re-checks on a render, so it
        // would check once and time out (flaky on CI). The record is awaited by polling instead.
        var history = ((BunitNavigationManager)navigation).History;
        await Eventually.UntilAsync(() => history.Count > 0);
        Assert.Equal(NavigationState.Prevented, Assert.Single(history).State);
        Assert.Equal(start, navigation.Uri);
    }

    [Fact]
    public async Task Guard_WithChanges_LetsTheNavigationThroughOnceConfirmed()
    {
        using var service = new LyraOverlayService();
        var (host, navigation) = RenderGuarded(service, hasChanges: true);

        _ = host.InvokeAsync(() => navigation.NavigateTo("/ailleurs"));
        // Same readiness as the Stay test: the question is drawn (its title) before its button is used.
        host.WaitForAssertion(() => Assert.Equal("Modifications non enregistrées", host.Find(".lyra-dialog__title").TextContent), TimeSpan.FromSeconds(10));
        host.Find(".lyra-confirm__action").Click();

        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".lyra-dialog")), TimeSpan.FromSeconds(10));
        // The address changes once the location-changing handler returns, after the last render of the
        // host, so a render-driven WaitForAssertion would never re-check it: poll the address instead.
        await Eventually.UntilAsync(() => navigation.Uri.EndsWith("/ailleurs", StringComparison.Ordinal));
        Assert.EndsWith("/ailleurs", navigation.Uri, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Guard_WithoutChanges_NeverAsks()
    {
        using var service = new LyraOverlayService();
        var (host, navigation) = RenderGuarded(service, hasChanges: false);

        _ = host.InvokeAsync(() => navigation.NavigateTo("/ailleurs"));

        await Eventually.UntilAsync(() => navigation.Uri.EndsWith("/ailleurs", StringComparison.Ordinal));
        Assert.EndsWith("/ailleurs", navigation.Uri, StringComparison.Ordinal);
        Assert.Empty(host.FindAll(".lyra-dialog"));
    }

    [Fact]
    public void TemplateForm_GuardsOnceAFieldChanges_AndAValidSubmitReleasesIt()
    {
        var model = new GuardedModel();
        var form = Render<LyraTemplateForm<GuardedModel>>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.GuardUnsavedChanges, true)
            .Add(component => component.OnValidSubmit, _ => { })
            .Add(component => component.ChildContent, (RenderFragment<EditContext>)(context => builder =>
            {
                builder.OpenElement(0, "button");
                builder.AddAttribute(1, "type", "submit");
                builder.CloseElement();
            })));

        var guard = form.FindComponent<LyraUnsavedChangesGuard>();
        Assert.False(guard.Instance.HasChanges);

        var editContext = form.FindComponent<EditForm>().Instance.EditContext!;
        model.Name = "Ada";
        form.InvokeAsync(() => editContext.NotifyFieldChanged(editContext.Field(nameof(GuardedModel.Name))));
        Assert.True(form.FindComponent<LyraUnsavedChangesGuard>().Instance.HasChanges);

        form.Find("form").Submit();
        form.WaitForAssertion(() => Assert.False(form.FindComponent<LyraUnsavedChangesGuard>().Instance.HasChanges));

        // Saved: "Ada" is the new reference, so a change back to it after an edit is no change.
        model.Name = "Grace";
        form.InvokeAsync(() => editContext.NotifyFieldChanged(editContext.Field(nameof(GuardedModel.Name))));
        Assert.True(form.FindComponent<LyraUnsavedChangesGuard>().Instance.HasChanges);
        model.Name = "Ada";
        form.InvokeAsync(() => editContext.NotifyFieldChanged(editContext.Field(nameof(GuardedModel.Name))));
        Assert.False(form.FindComponent<LyraUnsavedChangesGuard>().Instance.HasChanges);
    }

    [Fact]
    public void TemplateForm_TypingThenErasing_LeavesTheFormUnmodified()
    {
        // recette R-061: one keystroke in an empty password field, then erased, kept the form
        // modified and a tab click asked to leave. Empty text and no text are the same value.
        var model = new GuardedModel { Address = new GuardedAddress { City = "Lyon" }, Tags = ["a"] };
        var form = Render<LyraTemplateForm<GuardedModel>>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.GuardUnsavedChanges, true)
            .Add(component => component.ChildContent, (RenderFragment<EditContext>)(_ => _ => { })));
        var editContext = form.FindComponent<EditForm>().Instance.EditContext!;
        bool Modified() => form.FindComponent<LyraUnsavedChangesGuard>().Instance.HasChanges;
        void Changed(object owner, string field) => form.InvokeAsync(() => editContext.NotifyFieldChanged(new FieldIdentifier(owner, field)));

        model.Name = "x";
        Changed(model, nameof(GuardedModel.Name));
        Assert.True(Modified());
        model.Name = "";
        Changed(model, nameof(GuardedModel.Name));
        Assert.False(Modified());

        // A field of an object the model holds, and a list edited in place.
        model.Address.City = "Paris";
        Changed(model.Address, nameof(GuardedAddress.City));
        Assert.True(Modified());
        model.Address.City = "Lyon";
        Changed(model.Address, nameof(GuardedAddress.City));
        Assert.False(Modified());
        model.Tags.Add("b");
        Changed(model, nameof(GuardedModel.Tags));
        Assert.True(Modified());
        model.Tags.Remove("b");
        Changed(model, nameof(GuardedModel.Tags));
        Assert.False(Modified());
    }

    [Fact]
    public void TheFormRecord_ComparesBytesAsBytes_NeverRunsAQuery_AndSurvivesACollectionThatThrows()
    {
        var model = new RecordedModel { Photo = [1, 2, 3] };
        var snapshot = new FormSnapshot();

        snapshot.Take(model);

        // A sequence that is no collection is kept as it is, never listed.
        Assert.Equal(0, model.Listed);
        model.Photo[1] = 9;
        snapshot.Update(new FieldIdentifier(model, nameof(RecordedModel.Photo)));
        Assert.True(snapshot.IsModified);
        model.Photo[1] = 2;
        snapshot.Update(new FieldIdentifier(model, nameof(RecordedModel.Photo)));
        Assert.False(snapshot.IsModified);
        // A collection that cannot list its items is unknown: changed, never thrown.
        snapshot.Update(new FieldIdentifier(model, nameof(RecordedModel.Broken)));
        Assert.True(snapshot.IsModified);
        Assert.Equal(0, model.Listed);
    }

    [Fact]
    public void TemplateForm_GuardIsOptIn()
    {
        // Off by default: a page that already guards its changes would otherwise ask twice.
        var form = Render<LyraTemplateForm<GuardedModel>>(parameters => parameters
            .Add(component => component.Model, new GuardedModel())
            .Add(component => component.ChildContent, (RenderFragment<EditContext>)(_ => _ => { })));

        Assert.Empty(form.FindComponents<LyraUnsavedChangesGuard>());
    }

    [Fact]
    public void TemplateForm_PutsIdClassAndAttributesOnTheForm()
    {
        var form = Render<LyraTemplateForm<GuardedModel>>(parameters => parameters
            .Add(component => component.Model, new GuardedModel())
            .Add(component => component.Id, "profil")
            .Add(component => component.Class, "profil-form")
            .AddUnmatched("aria-label", "Profil")
            .Add(component => component.ChildContent, (RenderFragment<EditContext>)(_ => _ => { })));

        var element = form.Find("form");
        Assert.Equal("profil", element.GetAttribute("id"));
        Assert.Contains("profil-form", element.ClassList);
        Assert.Contains("lyra-template-form__form", element.ClassList);
        Assert.Equal("Profil", element.GetAttribute("aria-label"));
        Assert.Contains("lyra-template-form", form.Find("div").ClassList);
        Assert.Throws<InvalidOperationException>(() => Render<LyraTemplateForm<GuardedModel>>(parameters => parameters
            .Add(component => component.Model, new GuardedModel())
            .AddUnmatched("style", "color: red")
            .Add(component => component.ChildContent, (RenderFragment<EditContext>)(_ => _ => { }))));
    }

    // ---- selectable card ------------------------------------------------------------------------

    [Fact]
    public void SelectableCard_SingleChoice_IsARadioThatAlwaysReportsItsPick()
    {
        var picked = new List<bool>();
        var card = Render<LyraSelectableCard>(parameters => parameters
            .Add(component => component.Title, "Linux")
            .Add(component => component.Description, "Debian, Ubuntu")
            .Add(component => component.Value, true)
            .Add(component => component.ValueChanged, value => picked.Add(value)));

        var button = card.Find("button.lyra-selectable-card");
        Assert.Equal("radio", button.GetAttribute("role"));
        Assert.Equal("true", button.GetAttribute("aria-checked"));
        Assert.Contains("lyra-selectable-card--selected", button.ClassList);
        Assert.Equal("Linux", card.Find(".lyra-selectable-card__title").TextContent);
        Assert.Equal("Debian, Ubuntu", card.Find(".lyra-selectable-card__description").TextContent);
        // No check mark: the choice is the frame, so the text never moves.
        Assert.Empty(card.FindAll("svg"));

        button.Click();
        Assert.Equal([true], picked);
    }

    [Fact]
    public void SelectableCard_Multiple_IsACheckBoxThatToggles_AndDisabledStaysFocusableButInert()
    {
        var picked = new List<bool>();
        var card = this.RenderDockerCard(true, picked);

        Assert.Equal("checkbox", card.Find("button").GetAttribute("role"));
        card.Find("button").Click();
        Assert.Equal([false], picked);

        card.Render(parameters => parameters.Add(component => component.Disabled, true));
        Assert.Equal("true", card.Find("button").GetAttribute("aria-disabled"));
        Assert.False(card.Find("button").HasAttribute("disabled"));
        card.Find("button").Click();
        Assert.Equal([false], picked);
    }

    [Fact]
    public void Stylesheet_SelectableCard_KeepsOneFrameWidthInEveryState()
    {
        Assert.Equal("2px solid var(--lyra-color-border)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-selectable-card"), "border"));
        var selected = ShippedLookTests.Body(".lyra-selectable-card.lyra-selectable-card--selected");
        Assert.Equal("var(--lyra-color-accent)", ShippedLookTests.Value(selected, "border-color"));
        Assert.Equal("var(--lyra-color-accent-subtle)", ShippedLookTests.Value(selected, "background"));
        Assert.DoesNotContain("border-width", selected, StringComparison.Ordinal);
    }

    // ---- check box and switch -------------------------------------------------------------------

    [Fact]
    public void CheckBox_WithText_PutsClassOnTheLabel_AndTextFirstOrdersTheLine()
    {
        var value = false;
        var box = Render<LyraCheckBox<bool>>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Class, "host-row")
            .Add(component => component.TextFirst, true)
            .AddChildContent("Se souvenir de moi"));

        var label = box.Find("label");
        Assert.Contains("lyra-checkbox-label", label.ClassList);
        Assert.Contains("lyra-checkbox-label--text-first", label.ClassList);
        Assert.Contains("host-row", label.ClassList);
        Assert.DoesNotContain("host-row", box.Find("input").ClassList);
        Assert.Contains("lyra-checkbox", box.Find("input").ClassList);
    }

    [Fact]
    public void CheckBox_WithoutText_KeepsClassOnTheInput()
    {
        var value = false;
        var box = Render<LyraCheckBox<bool>>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Class, "host-box"));

        Assert.Contains("host-box", box.Find("input").ClassList);
    }

    [Fact]
    public void Switch_TextFirst_IsOnlyDrawnWithAText()
    {
        var value = false;
        var withText = Render<LyraSwitch<bool>>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.TextFirst, true)
            .AddChildContent("Suivre"));
        Assert.Contains("lyra-switch--text-first", withText.Find("button").ClassList);

        var bare = Render<LyraSwitch<bool>>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.TextFirst, true)
            .Add(component => component.AdditionalAttributes, new Dictionary<string, object> { ["aria-label"] = "Suivre" }));
        Assert.DoesNotContain("lyra-switch--text-first", bare.Find("button").ClassList);
    }

    [Fact]
    public void Stylesheet_CheckBoxText_IsTrimmedToItsLettersAndTextFirstMovesTheBox()
    {
        Assert.Equal("trim-both cap alphabetic", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-checkbox-label__text"), "text-box"));
        Assert.Equal("1lh", ShippedLookTests.Value(DialogIntentAndOverflowMenuTests.BodyWith(".lyra-checkbox-label", "min-block-size"), "min-block-size"));
        Assert.Equal("1", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-checkbox-label--text-first > .lyra-checkbox"), "order"));
        Assert.Equal("1", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-switch--text-first > .lyra-switch__track"), "order"));
    }

    // ---- pages ----------------------------------------------------------------------------------

    [Fact]
    public void FormActions_StayInTheFormOfTheSignInCard_AlignedToTheEnd()
    {
        // recette R-375: the sign-in button sits in the host's form, so it submits it, at the end of the row.
        RenderFragment form = builder =>
        {
            builder.OpenElement(0, "form");
            builder.AddAttribute(1, "id", "sign-in");
            builder.OpenComponent<LyraFormActions>(2);
            builder.AddComponentParameter(3, nameof(LyraFormActions.Id), "sign-in-actions");
            builder.AddComponentParameter(4, nameof(LyraFormActions.ChildContent), (RenderFragment)(button => button.AddMarkupContent(0, "<button type=\"submit\">Se connecter</button>")));
            builder.CloseComponent();
            builder.CloseElement();
        };
        var shell = Render<LyraLoginShell>(parameters => parameters.Add(component => component.ChildContent, form));

        var row = shell.Find(".lyra-card__body form#sign-in > div.lyra-form-actions");
        Assert.Equal("sign-in-actions", row.Id);
        Assert.Equal("submit", row.QuerySelector("button")!.GetAttribute("type"));
        Assert.Empty(shell.FindAll(".lyra-card__footer .lyra-form-actions"));

        var rule = ShippedLookTests.Body(".lyra-form-actions");
        Assert.Equal("flex", ShippedLookTests.Value(rule, "display"));
        Assert.Equal("end", ShippedLookTests.Value(rule, "justify-content"));
        Assert.Equal("wrap", ShippedLookTests.Value(rule, "flex-wrap"));
    }

    [Fact]
    public void LoginShell_SignUpHref_LeadsTheFooterWithADiscreetTextLink()
    {
        var shell = Render<LyraLoginShell>(parameters => parameters
            .Add(component => component.SignUpHref, "/inscription")
            .Add(component => component.FooterContent, builder => builder.AddMarkupContent(0, "<a class=\"forgot\" href=\"/oubli\">Mot de passe oublié</a>")));

        var line = shell.Find(".lyra-card__footer > .lyra-login-shell__sign-up");
        Assert.Equal("Pas de compte ?", line.QuerySelector("span")!.TextContent);
        var link = line.QuerySelector("a.lyra-link.lyra-login-shell__sign-up-link")!;
        Assert.Equal("/inscription", link.GetAttribute("href"));
        Assert.Equal("S'inscrire", link.TextContent.Trim());
        Assert.Empty(shell.FindAll(".lyra-card__footer .lyra-button"));
        // The host's footer follows the sign-up line.
        Assert.Equal("forgot", line.NextElementSibling!.ClassName);
    }

    [Fact]
    public void LoginShell_WithoutSignUp_KeepsItsFooterAsBefore()
    {
        var shell = Render<LyraLoginShell>();
        Assert.Empty(shell.FindAll(".lyra-card__footer"));

        var custom = Render<LyraLoginShell>(parameters => parameters
            .Add(component => component.SignUpContent, builder => builder.AddContent(0, "Demander un accès")));
        Assert.Equal("Demander un accès", custom.Find(".lyra-login-shell__sign-up").TextContent);
    }

    [Fact]
    public void PageHeader_BackVariant_ColoursTheBackButton_PrimaryByDefault()
    {
        // Owner decision (R-395): the same blue back arrow on every site; Ghost stays available.
        var blue = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Détail")
            .Add(component => component.ShowTrail, false)
            .Add(component => component.ShowBack, true));
        Assert.Contains("lyra-button--primary", blue.Find(".lyra-page-header__back").ClassList);

        var plain = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Détail")
            .Add(component => component.ShowTrail, false)
            .Add(component => component.ShowBack, true)
            .Add(component => component.BackVariant, LyraButtonVariant.Ghost));
        Assert.Contains("lyra-button--ghost", plain.Find(".lyra-page-header__back").ClassList);
    }

    [Fact]
    public void DescriptionItem_Icon_LeadsTheLabelAndIsDecorative()
    {
        var item = Render<LyraDescriptionItem>(parameters => parameters
            .Add(component => component.Term, "Version")
            .Add(component => component.Icon, builder =>
            {
                builder.OpenComponent<LyraIcon>(0);
                builder.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Tag);
                builder.CloseComponent();
            })
            .AddChildContent("1.2.0"));

        var icon = item.Find("dt.lyra-description-list__label > .lyra-description-list__icon");
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Equal("Version", item.Find("dt").TextContent.Trim());
        Assert.Empty(Render<LyraDescriptionItem>(parameters => parameters.Add(component => component.Term, "Nom")).FindAll(".lyra-description-list__icon"));
    }

    [Fact]
    public void CodeViewer_FirstLineNumber_NumbersAnExcerptAndItsHighlights()
    {
        var viewer = Render<LyraCodeViewer>(parameters => parameters
            .Add(component => component.Code, "a\nb\nc")
            .Add(component => component.FirstLineNumber, 631)
            .Add(component => component.HighlightedLines, [632]));

        Assert.Equal(["631", "632", "633"], viewer.FindAll(".lyra-code-viewer__number").Select(number => number.TextContent));
        var highlighted = Assert.Single(viewer.FindAll(".lyra-code-viewer__line--highlighted"));
        Assert.Equal("b", highlighted.QuerySelector(".lyra-code-viewer__text")!.TextContent.Trim());
    }

    [Fact]
    public void CodeViewer_FirstLineNumberBelowOne_StartsAtOne()
    {
        var viewer = Render<LyraCodeViewer>(parameters => parameters
            .Add(component => component.Code, "a\nb")
            .Add(component => component.FirstLineNumber, 0));

        Assert.Equal(["1", "2"], viewer.FindAll(".lyra-code-viewer__number").Select(number => number.TextContent));
    }

    // ---- appearance window ----------------------------------------------------------------------

    [Fact]
    public void AppearanceWindow_ShowsOnlyTheRowsTheHostBinds_ThemeAndPaletteFirst()
    {
        LyraThemePreset? theme = LyraThemePresets.All[0];
        var window = Render<LyraAppearanceWindow>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.PresetChanged, value => theme = value)
            .Add(component => component.PaletteChanged, _ => { }));

        Assert.Equal("Apparence", window.Find(".lyra-dialog__title").TextContent);
        Assert.Equal("false", window.Find(".lyra-dialog").GetAttribute("aria-modal"));
        var look = window.FindAll(".lyra-appearance-settings--window .lyra-appearance-settings__row");
        Assert.Equal(2, look.Count);
        Assert.Contains("Thème", look[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Palette", look[1].TextContent, StringComparison.Ordinal);
        Assert.Empty(window.FindAll("input[type=range], [role=radiogroup]"));

        var withScales = Render<LyraAppearanceWindow>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.TextSizeLevelChanged, _ => { })
            .Add(component => component.DensityChanged, _ => { }));
        Assert.Empty(withScales.FindAll("select"));
        Assert.Equal(2, withScales.FindAll(".lyra-appearance-settings--window .lyra-appearance-settings__row").Count);
    }

    [Fact]
    public void AppearanceSettings_Window_NowHoldsThemeAndPaletteAboveTheScales()
    {
        var settings = Render<LyraAppearanceSettings>(parameters => parameters
            .Add(component => component.PresetChanged, _ => { })
            .Add(component => component.PaletteChanged, _ => { })
            .Add(component => component.TextSizeLevelChanged, _ => { })
            .Add(component => component.DensityChanged, _ => { }));

        settings.Find(".lyra-appearance-settings__row--scale button").Click();

        var names = settings.FindAll(".lyra-appearance-window .lyra-appearance-settings--window .lyra-appearance-settings__label").Select(label => label.TextContent.Trim());
        Assert.Equal(["Thème", "Palette", "Taille", "Densité"], names);
    }

    // ---- grid loading bar -----------------------------------------------------------------------

    [Fact]
    public async Task Grid_Loading_DrawsABarBetweenTheHeadersAndTheRows_UnlessTurnedOff()
    {
        var clock = new ManualTimeProvider();
        Services.AddSingleton<TimeProvider>(clock);
        var grid = Render<LyraDataGrid<string>>(parameters => parameters
            .Add(component => component.Items, ["a", "b"])
            .Add(component => component.Busy, true));
        clock.Advance(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => grid.FindAll(".lyra-data-grid__progress").Count == 1);

        var row = grid.Find("thead > tr.lyra-data-grid__progress");
        Assert.Equal("true", row.GetAttribute("aria-hidden"));
        Assert.Contains("lyra-data-grid__progress", grid.Find("thead").LastElementChild!.ClassList);
        var bar = row.QuerySelector(".lyra-loading-bar")!;
        Assert.Contains("lyra-loading-bar--sweep", bar.ClassList);
        Assert.NotNull(bar.QuerySelector(".lyra-loading-bar__track > .lyra-loading-bar__indicator"));

        grid.Render(parameters => parameters.Add(component => component.LoadingBarMode, LyraLoadingBarMode.Continuous));
        Assert.Contains("lyra-loading-bar--continuous", grid.Find(".lyra-data-grid__progress .lyra-loading-bar").ClassList);

        grid.Render(parameters => parameters.Add(component => component.ShowLoadingBar, false));
        Assert.Empty(grid.FindAll(".lyra-data-grid__progress"));

        grid.Render(parameters => parameters
            .Add(component => component.ShowLoadingBar, true)
            .Add(component => component.Busy, false));
        clock.Advance(LoadingBarTimeline.FinishDuration);
        await Eventually.UntilAsync(() => grid.FindAll(".lyra-data-grid__progress").Count == 0);
        Assert.Empty(grid.FindAll(".lyra-data-grid__progress"));
    }

    [Fact]
    public async Task Grid_RemoteLoad_ShowsTheBarWhileTheRequestRuns()
    {
        var clock = new ManualTimeProvider();
        Services.AddSingleton<TimeProvider>(clock);
        var pending = new TaskCompletionSource<LyraDataGridResult<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.PageSize, 10)
            .Add(component => component.Load, _ => pending.Task));

        await Eventually.UntilAsync(() => clock.Pending == 1);
        clock.Advance(LoadingBarTimeline.DefaultDelay);
        await Eventually.UntilAsync(() => grid.FindAll(".lyra-data-grid__progress").Count == 1);
        pending.SetResult(new LyraDataGridResult<int>([1, 2], 2));
        await Eventually.UntilAsync(() => clock.Pending == 1 && grid.FindAll("tbody tr[data-lyra-row-index]").Count == 2);
        clock.Advance(LoadingBarTimeline.FinishDuration);
        await Eventually.UntilAsync(() => grid.FindAll(".lyra-data-grid__progress").Count == 0);
    }

    // ---- stylesheet -----------------------------------------------------------------------------

    [Fact]
    public void Stylesheet_ProgressAndLoadingBars_ShareOneTwoPixelThickness()
    {
        Assert.Equal("2px", ShippedLookTests.Value(DialogIntentAndOverflowMenuTests.BodyWith(":root", "--lyra-progress-thickness"), "--lyra-progress-thickness"));
        Assert.Equal("var(--lyra-progress-thickness, 2px)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-progress__track"), "height"));
        Assert.Equal("var(--lyra-progress-thickness, 2px)", ShippedLookTests.Value(DialogIntentAndOverflowMenuTests.BodyWith(".lyra-loading-bar", "--lyra-loading-bar-thickness"), "--lyra-loading-bar-thickness"));
    }

    [Fact]
    public void Stylesheet_CardActionsSitAtTheEnd_ButASignInFooterReadsAsText()
    {
        var footer = DialogIntentAndOverflowMenuTests.BodyWith(".lyra-card__footer", "justify-content");
        Assert.Equal("flex-end", ShippedLookTests.Value(footer, "justify-content"));
        Assert.Equal("flex", ShippedLookTests.Value(footer, "display"));
        Assert.Equal("block", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-login-shell__card > .lyra-card__footer"), "display"));
    }

    [Fact]
    public void Stylesheet_WizardFoot_SticksToTheBottomAndTheBodyHasAControlledScrollingHeight()
    {
        var foot = ShippedLookTests.Body(".lyra-wizard__foot");
        Assert.Equal("sticky", ShippedLookTests.Value(foot, "position"));
        Assert.Equal("0", ShippedLookTests.Value(foot, "inset-block-end"));
        Assert.Equal("auto", ShippedLookTests.Value(foot, "margin-block-start"));

        // The body keeps one height whatever the step and scrolls: the foot does not move between steps.
        var body = ShippedLookTests.Body(".lyra-wizard__body");
        Assert.Equal("var(--lyra-wizard-body-height, min(24rem, 60vh))", ShippedLookTests.Value(body, "block-size"));
        Assert.Equal("0 0 auto", ShippedLookTests.Value(body, "flex"));
        Assert.Equal("auto", ShippedLookTests.Value(body, "overflow"));

        // BodyHeight="auto" gives the body back to its content, as before.
        var flexible = ShippedLookTests.Body(".lyra-wizard--flexible > .lyra-wizard__body");
        Assert.Equal("auto", ShippedLookTests.Value(flexible, "block-size"));
        Assert.Equal("1 0 auto", ShippedLookTests.Value(flexible, "flex"));
        Assert.Equal("visible", ShippedLookTests.Value(flexible, "overflow"));
    }

    [Fact]
    public void Wizard_ActionsSitInTheStickyFoot()
    {
        var wizard = Render<WizardTestHost>();
        Assert.NotNull(wizard.Find(".lyra-wizard > .lyra-wizard__foot > .lyra-wizard__actions .lyra-wizard__next"));
    }

    [Fact]
    public void Stylesheet_EveryActionOfAGridRow_TakesTheBadgeHeight()
    {
        var rule = ShippedLookTests.Body(".lyra-data-grid__row > td :is(.lyra-button, .lyra-split-button, .lyra-split-button__main, .lyra-split-button__toggle)");
        Assert.Equal("var(--lyra-badge-height)", ShippedLookTests.Value(rule, "--lyra-button-size"));
        Assert.Equal("var(--lyra-font-size-sm)", ShippedLookTests.Value(rule, "--lyra-button-font-size"));
        // The 24 px floor of every button stops at the row: the badge height wins over it there.
        Assert.Equal("var(--lyra-badge-height)", ShippedLookTests.Value(rule, "min-height"));
    }

    [Fact]
    public void Stylesheet_EveryButtonOutsideAGridRow_IsAtLeast24PxOnBothSidesWhenIconOnly()
    {
        // WCAG 2.2 AA 2.5.8: a small button (control height - 0.5rem, 20 px in comfortable, 16 px in compact)
        // and a compact grid bar button stood under 24 px; the floor holds whatever the size and density.
        const string floor = "max(1.5rem, var(--lyra-button-size, var(--lyra-control-height)))";
        var sized = ShippedLookTests.Rules().Single(rule => rule.Selector == ".lyra-button" && rule.Body.Contains("min-height", StringComparison.Ordinal));
        Assert.Equal(floor, ShippedLookTests.Value(sized.Body, "min-height"));
        Assert.Equal(floor, ShippedLookTests.Value(ShippedLookTests.Body(".lyra-button--icon"), "min-inline-size"));
        Assert.Equal(floor, ShippedLookTests.Value(ShippedLookTests.Body(".lyra-toggle-button:where(:has(> .lyra-icon:only-child))"), "min-inline-size"));
    }

    private static RenderFragment Guard(bool hasChanges) => builder =>
    {
        builder.OpenComponent<LyraUnsavedChangesGuard>(0);
        builder.AddComponentParameter(1, nameof(LyraUnsavedChangesGuard.HasChanges), hasChanges);
        builder.CloseComponent();
    };

    public sealed class GuardedModel
    {
        public string? Name { get; set; }

        public GuardedAddress Address { get; set; } = new();

        public List<string> Tags { get; set; } = [];
    }

    public sealed class RecordedModel
    {
        public byte[] Photo { get; set; } = [];

        public int Listed { get; private set; }

        public IEnumerable<int> Query => Count();

        public BrokenCollection Broken { get; } = new();

        private IEnumerable<int> Count()
        {
            Listed++;
            yield return 1;
        }
    }

    public sealed class BrokenCollection : System.Collections.ICollection
    {
        public int Count => 1;

        public bool IsSynchronized => false;

        public object SyncRoot => this;

        public void CopyTo(Array array, int index) => throw new InvalidOperationException("closed");

        public System.Collections.IEnumerator GetEnumerator() => throw new InvalidOperationException("closed");
    }

    public sealed class GuardedAddress
    {
        public string? City { get; set; }
    }
}
