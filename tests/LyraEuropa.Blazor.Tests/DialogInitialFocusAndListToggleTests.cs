using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The initial focus of a dialog (<see cref="LyraDialog.InitialFocus"/>, recette R1-10) and the chevron
/// of a filterable list (<see cref="LyraAutocomplete{TValue}.ShowToggle"/>, recette R1-11). The focus
/// itself moves in the browser: the scripts probe (eng/scripts-probe/requests.mjs) proves it there.
/// </summary>
public sealed class DialogInitialFocusAndListToggleTests : LyraBunitContext
{
    private const string FocusModule = LyraModules.Focus;

    private static readonly IReadOnlyList<LyraOption<string>> Cities =
    [
        new("bxl", "Bruxelles"),
        new("brg", "Bruges"),
        new("brn", "Brno")
    ];

    [Fact]
    public void Dialog_ByDefault_KeepsTheCloseButtonFocusAndTheCallItAlwaysMade()
    {
        var module = JSInterop.SetupModule(FocusModule);

        var dialog = RenderDialog(null);

        dialog.WaitForAssertion(() => Assert.Single(module.Invocations["activateDialog"]));
        Assert.Equal(2, module.Invocations["activateDialog"][0].Arguments.Count);
        Assert.True(dialog.Find(".lyra-dialog__close").HasAttribute("autofocus"));
        Assert.False(dialog.Find("section.lyra-dialog").HasAttribute("tabindex"));
    }

    [Fact]
    public void Dialog_WithPanelFocus_FocusesThePanelAndNothingElse()
    {
        var module = JSInterop.SetupModule(FocusModule);

        var dialog = RenderDialog(LyraDialogInitialFocus.Panel);

        dialog.WaitForAssertion(() => Assert.Single(module.Invocations["activateDialog"]));
        var arguments = module.Invocations["activateDialog"][0].Arguments;
        Assert.Equal(4, arguments.Count);
        Assert.Equal(false, arguments[2]);
        Assert.Equal("panel", arguments[3]);
        // The panel can take the focus; no element of the dialog asks for it on its own.
        Assert.Equal("-1", dialog.Find("section.lyra-dialog").GetAttribute("tabindex"));
        Assert.Empty(dialog.FindAll("[autofocus]"));
    }

    [Fact]
    public void Dialog_WithFirstFocusable_AsksForTheFirstElementOfTheContent()
    {
        var module = JSInterop.SetupModule(FocusModule);

        var dialog = RenderDialog(LyraDialogInitialFocus.FirstFocusable);

        dialog.WaitForAssertion(() => Assert.Single(module.Invocations["activateDialog"]));
        Assert.Equal("content", module.Invocations["activateDialog"][0].Arguments[3]);
        Assert.Empty(dialog.FindAll("[autofocus]"));
        Assert.False(dialog.Find("section.lyra-dialog").HasAttribute("tabindex"));
    }

    [Fact]
    public void ModelessWindow_WithPanelFocus_PassesItToTheWindowScript()
    {
        var module = JSInterop.SetupModule(FocusModule);

        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Modal, false)
            .Add(component => component.Title, "Fenêtre")
            .Add(component => component.InitialFocus, LyraDialogInitialFocus.Panel));

        dialog.WaitForAssertion(() => Assert.Single(module.Invocations["activateWindow"]));
        Assert.Equal("panel", module.Invocations["activateWindow"][0].Arguments[2]);
    }

    [Fact]
    public void DialogRequest_InitialFocus_ReachesTheDialogItOpens()
    {
        var module = JSInterop.SetupModule(FocusModule);
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        service.OpenDialog(new LyraDialogRequest("Confirmation", builder => builder.AddContent(0, "Continuer ?"))
        {
            InitialFocus = LyraDialogInitialFocus.Panel
        });

        host.WaitForAssertion(() => Assert.Single(module.Invocations["activateDialog"]));
        Assert.Equal("panel", module.Invocations["activateDialog"][0].Arguments[3]);
        Assert.Equal("-1", host.Find("section.lyra-dialog").GetAttribute("tabindex"));
    }

    [Fact]
    public void FilterableDropDown_DrawsTheChevron_AndAPlainAutocompleteDoesNot()
    {
        var dropDown = RenderDropDown();
        Assert.Single(dropDown.FindAll(".lyra-autocomplete--toggle > .lyra-autocomplete__toggle[aria-hidden=true]"));
        Assert.False(dropDown.Find(".lyra-autocomplete__toggle").HasAttribute("tabindex"));

        var autocomplete = this.RenderAutocomplete((_, _) => Task.FromResult(Cities));
        Assert.Empty(autocomplete.FindAll(".lyra-autocomplete__toggle"));
    }

    [Fact]
    public async Task FilterableDropDown_Chevron_OpensTheWholeListUnfilteredThenClosesIt()
    {
        var dropDown = RenderDropDown();

        // A filter typed first: the chevron still lists every option.
        await dropDown.Find("input").InputAsync(new ChangeEventArgs { Value = "brn" });
        dropDown.WaitForAssertion(() => Assert.Single(dropDown.FindAll("[role=option]")));
        await dropDown.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(dropDown.FindAll("[role=option]"));

        await dropDown.Find(".lyra-autocomplete__toggle").ClickAsync(new MouseEventArgs());
        dropDown.WaitForAssertion(() => Assert.Equal(3, dropDown.FindAll("[role=option]").Count));
        Assert.Contains("lyra-autocomplete__toggle--open", dropDown.Find(".lyra-autocomplete__toggle").ClassList);
        Assert.Equal("true", dropDown.Find("input").GetAttribute("aria-expanded"));

        await dropDown.Find(".lyra-autocomplete__toggle").ClickAsync(new MouseEventArgs());
        Assert.Empty(dropDown.FindAll("[role=option]"));
        Assert.Equal("false", dropDown.Find("input").GetAttribute("aria-expanded"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task FilterableDropDown_Chevron_FollowsDisabledAndReadOnly(bool disabled, bool readOnly)
    {
        var dropDown = RenderDropDown(disabled, readOnly);

        var toggle = dropDown.Find(".lyra-autocomplete__toggle");
        Assert.Contains("lyra-autocomplete__toggle--disabled", toggle.ClassList);
        await toggle.ClickAsync(new MouseEventArgs());

        Assert.Empty(dropDown.FindAll("[role=option]"));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Autocomplete_Chevron_FollowsTheReadOnlyParameter(bool readOnly, bool disabled)
    {
        var value = string.Empty;
        var autocomplete = Render<LyraAutocomplete<string>>(parameters => parameters
            .Add(component => component.ShowToggle, true)
            .Add(component => component.ReadOnly, readOnly)
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.Search, (_, _) => Task.FromResult(Cities)));

        Assert.Equal(disabled, autocomplete.Find(".lyra-autocomplete__toggle").ClassList.Contains("lyra-autocomplete__toggle--disabled"));
        // A false value writes no readonly attribute: the input stays editable, and so does the chevron.
        Assert.Equal(readOnly, autocomplete.Find("input").HasAttribute("readonly"));
    }

    private IRenderedComponent<LyraDialog> RenderDialog(LyraDialogInitialFocus? initialFocus) =>
        Render<LyraDialog>(parameters =>
        {
            parameters
                .Add(component => component.Open, true)
                .Add(component => component.Title, "Confirmation")
                .Add(component => component.ChildContent, (RenderFragment)(builder =>
                {
                    builder.OpenElement(0, "input");
                    builder.AddAttribute(1, "aria-label", "Nom");
                    builder.CloseElement();
                }));
            if (initialFocus is { } focus) parameters.Add(component => component.InitialFocus, focus);
        });

    private IRenderedComponent<LyraDropDown<string>> RenderDropDown(bool disabled = false, bool readOnly = false) =>
        this.RenderFilterableDropDown(Cities, _ => { }, parameters =>
        {
            parameters.Add(component => component.Disabled, disabled);
            if (readOnly) parameters.AddUnmatched("readonly", true);
        });
}
