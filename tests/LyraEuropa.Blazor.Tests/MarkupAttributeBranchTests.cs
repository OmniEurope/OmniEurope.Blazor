using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The conditional attributes and classes of the markup in the shapes the component suites leave out:
/// the Razor compiler maps each of these conditions to a neighbouring line, so the coverage report
/// showed them as unexplained branches of an <c>@if</c> or a <c>@ChildContent</c>.
/// </summary>
public sealed class MarkupAttributeBranchTests : LyraBunitContext
{
    private readonly string? _choice = null;
    private readonly DateOnly? _date = null;
    private readonly TimeOnly? _time = null;
    private readonly DateTime? _moment = null;

    [Fact]
    public void Main_ThatIsNoFocusTarget_AndScrollsWithAHiddenScrollbar()
    {
        var plain = Render<LyraMain>(parameters => parameters.Add(component => component.FocusTarget, false));
        var scrolling = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .Add(component => component.FocusTarget, false)
            .Add(component => component.AutoHideScrollbar, true));

        Assert.Null(plain.Find("main").GetAttribute("tabindex"));
        Assert.Null(scrolling.Find("main").GetAttribute("tabindex"));
        Assert.Contains("lyra-main--scrollbar-autohide", scrolling.Find("main").ClassList);
    }

    [Fact]
    public void Row_WrapsByDefault_AndNotWhenAskedNotTo()
    {
        var wrapping = Render<LyraRow>();
        var single = Render<LyraRow>(parameters => parameters.Add(component => component.Wrap, false));

        Assert.Contains("lyra-row--wrap", wrapping.Find(".lyra-row").ClassList);
        Assert.DoesNotContain("lyra-row--wrap", single.Find(".lyra-row").ClassList);
    }

    [Fact]
    public void Header_LinkedLogoWithoutBrandText_IsTheLinkName()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.BrandLogo, "/logo.svg")
            .Add(component => component.BrandHref, "/"));

        Assert.NotNull(header.Find("a.lyra-header__brand--link img"));

        var textOnly = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Lyra")
            .Add(component => component.BrandHref, "/"));
        Assert.Empty(textOnly.FindAll("a.lyra-header__brand--link img"));
        Assert.Contains("Lyra", textOnly.Find("a.lyra-header__brand--link").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Dialog_WindowedDraggableResizableAndNotDismissible()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Modal, false)
            .Add(component => component.Draggable, true)
            .Add(component => component.Resizable, true)
            .Add(component => component.Dismissible, false)
            .Add(component => component.Title, "Fenêtre"));

        var section = dialog.Find("section");
        Assert.Equal("alertdialog", section.GetAttribute("role"));
        Assert.Equal("false", section.GetAttribute("aria-modal"));
        Assert.Contains("lyra-dialog--draggable", section.ClassList);
        Assert.Contains("lyra-dialog--resizable", section.ClassList);
        Assert.NotNull(dialog.Find(".lyra-window-layer"));
    }

    [Fact]
    public void Tooltip_LongAndFocusable_UnfoldsOnDemand()
    {
        var tooltip = Render<LyraTooltip>(parameters => parameters
            .Add(component => component.Text, string.Concat(Enumerable.Repeat("Un texte assez long pour être replié. ", 20)))
            .Add(component => component.Focusable, true)
            .AddChildContent("?"));

        Assert.Equal("0", tooltip.Find(".lyra-tooltip__trigger").GetAttribute("tabindex"));
        tooltip.Find(".lyra-tooltip__more").Click();
        Assert.Contains("lyra-tooltip--expanded", tooltip.Find(".lyra-tooltip").ClassList);
    }

    [Fact]
    public void PageHeader_TrailNamedByTheHost()
    {
        Services.GetRequiredService<LyraBreadcrumbService>().Set(new LyraBreadcrumbEntry("Accueil", "/"), new LyraBreadcrumbEntry("Factures", "/factures"));

        var header = Render<LyraPageHeader>(parameters => parameters
            .Add(component => component.Title, "Factures")
            .Add(component => component.TrailLabel, "Fil"));

        Assert.Equal("Fil", header.Find(".lyra-page-header__trail nav").GetAttribute("aria-label"));
    }

    [Fact]
    public void Diff_AndCode_ThatWrapTheirLines()
    {
        var diff = Render<LyraUnifiedDiff>(parameters => parameters
            .Add(component => component.Files, Array.Empty<LyraDiffFile>())
            .Add(component => component.Wrap, true));
        var code = Render<LyraCodeBlock>(parameters => parameters
            .Add(component => component.Code, "dotnet test")
            .Add(component => component.Inline, true)
            .Add(component => component.Wrap, true));

        Assert.Contains("lyra-unified-diff--wrap", diff.Find(".lyra-unified-diff").ClassList);
        Assert.Contains("lyra-code-block--wrap", code.Find("figure").ClassList);
        Assert.Contains("lyra-code-block--inline", code.Find("figure").ClassList);
    }

    [Fact]
    public void ChoiceList_OptionWithoutValue_PostsNothing()
    {
        string? chosen = "x";
        var list = Render<LyraRadioButtonList<string?>>(parameters => parameters
            .Add(component => component.Options, [new LyraOption<string?>(null, "Aucun"), new LyraOption<string?>("a", "A")])
            .Add(component => component.Value, "a")
            .Add(component => component.ValueChanged, value => chosen = value)
            .Add(component => component.ValueExpression, () => _choice));

        Assert.Null(list.FindAll("input")[0].GetAttribute("value"));
        list.FindAll("input")[0].Change(true);
        Assert.Null(chosen);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DatePickers_ReadOnlyOrDisabled_DisableTheirToggle(bool readOnly)
    {
        var date = Render<LyraDatePicker>(parameters => (readOnly ? parameters.Add(component => component.ReadOnly, true) : parameters.Add(component => component.Disabled, true))
            .Add(component => component.ValueExpression, () => _date));
        var time = Render<LyraTimePicker>(parameters => (readOnly ? parameters.Add(component => component.ReadOnly, true) : parameters.Add(component => component.Disabled, true))
            .Add(component => component.ValueExpression, () => _time));
        var moment = Render<LyraDateTimePicker>(parameters => (readOnly ? parameters.Add(component => component.ReadOnly, true) : parameters.Add(component => component.Disabled, true))
            .Add(component => component.ValueExpression, () => _moment));

        Assert.NotNull(date.Find(".lyra-date__toggle").GetAttribute("disabled"));
        Assert.NotNull(time.Find("button[aria-haspopup]").GetAttribute("disabled"));
        Assert.NotNull(moment.Find("button[aria-haspopup]").GetAttribute("disabled"));
    }

    private readonly string _text = string.Empty;

    [Fact]
    public void Password_NotRevealable_HasNoEye_AndADisabledShowCopyBox_DisablesItsCopy()
    {
        var password = Render<LyraPassword>(parameters => parameters
            .Add(component => component.Revealable, false)
            .Add(component => component.ValueExpression, () => _text));
        var box = Render<LyraTextBox>(parameters => parameters
            .Add(component => component.Value, "secret")
            .Add(component => component.ShowCopy, true)
            .Add(component => component.Disabled, true)
            .Add(component => component.ValueExpression, () => _text));

        Assert.Empty(password.FindAll(".lyra-password__toggle"));
        Assert.NotNull(box.Find(".lyra-text-box-field__copy").GetAttribute("disabled"));
    }

    [Fact]
    public void Upload_Disabled_DisablesItsInput_AsAZoneAndAsAField()
    {
        var zone = Render<LyraUpload>(parameters => parameters.Add(component => component.Disabled, true));
        var field = Render<LyraUpload>(parameters => parameters.Add(component => component.Disabled, true).Add(component => component.Display, LyraUploadDisplay.Field));

        Assert.NotNull(zone.Find("input[type=file]").GetAttribute("disabled"));
        Assert.NotNull(field.Find(".lyra-upload__field input[type=file]").GetAttribute("disabled"));
    }
}
