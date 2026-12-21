using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Behaviour defects found while documenting the public API: each test failed before its fix. The
/// scripts are replaced by bUnit's module doubles, so the tests cover what .NET asks of them.
/// </summary>
public sealed class ReportedDefectRegressionTests : LyraBunitContext
{
    private static JSDisconnectedException Lost() => new("The circuit is gone.");

    // ---- lost circuit during the first render ----

    [Fact]
    public void TitleTooltips_ALostCircuitWhileInstalling_IsIgnored()
    {
        JSInterop.SetupModule(LyraModules.Tooltip).SetupVoid("installTitleTooltips", _ => true).SetException(Lost());

        var tooltips = Render<LyraTitleTooltips>();

        Assert.Empty(tooltips.Markup.Trim());
    }

    [Fact]
    public void Tabs_ALostCircuitWhileConfiguring_IsIgnored()
    {
        JSInterop.SetupModule(LyraModules.Focus).SetupVoid("configureTabs", _ => true).SetException(Lost());

        var tabs = Render<LyraTabs>(parameters => parameters.Add(component => component.ChildContent, builder =>
        {
            builder.OpenComponent<LyraTabsItem>(0);
            builder.AddAttribute(1, nameof(LyraTabsItem.Title), "Général");
            builder.CloseComponent();
        }));

        Assert.Single(tabs.FindAll("[role=tab]"));
    }

    [Fact]
    public void LogViewer_ALostCircuitWhileAttaching_IsIgnored()
    {
        JSInterop.SetupModule(LyraModules.LogViewer).SetupVoid("attach", _ => true).SetException(Lost());

        var viewer = Render<LyraLogViewer>(parameters => parameters.Add(component => component.Lines, Array.Empty<LyraLogLine>()));

        Assert.NotNull(viewer.Instance);
    }

    [Fact]
    public void Spreadsheet_ALostCircuitWhileAttaching_IsIgnored()
    {
        JSInterop.SetupModule(LyraModules.Spreadsheet).SetupVoid("attach", _ => true).SetException(Lost());

        var sheet = Render<LyraSpreadsheet>(parameters => parameters.Add(component => component.Value, LyraSpreadsheetData.Create(2, 2)));

        Assert.Equal(2, sheet.FindAll("tbody tr").Count);
    }

    [Fact]
    public void Stack_ALostCircuitWhileConfiguringTheScroll_IsIgnored()
    {
        JSInterop.SetupModule(LyraModules.Focus).SetupVoid("configureScrollOverflow", _ => true).SetException(Lost());

        var stack = Render<LyraStack>(parameters => parameters
            .Add(component => component.Overflow, LyraStackOverflow.Scroll)
            .AddChildContent("Contenu"));

        Assert.Contains("Contenu", stack.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectBar_ALostCircuitWhileConfiguring_IsIgnored()
    {
        JSInterop.SetupModule(LyraModules.Focus).SetupVoid("configureSelectBarOverflow", _ => true).SetException(Lost());
        var value = "a";

        var bar = this.RenderBound<LyraSelectBar<string>, string>(value, parameters => parameters
            .Add(component => component.Options, [new LyraOption<string>("a", "Alpha"), new LyraOption<string>("b", "Beta")]));

        Assert.Equal(2, bar.FindAll(".lyra-select-bar__item").Count);
    }

    // ---- LyraTitleTooltips ----

    [Fact]
    public async Task TitleTooltips_Dispose_UninstallsTheDocumentListeners()
    {
        var module = JSInterop.SetupModule(LyraModules.Tooltip);
        Render<LyraTitleTooltips>();
        Assert.Single(module.Invocations["installTitleTooltips"]);

        await DisposeComponentsAsync();

        Assert.Single(module.Invocations["uninstallTitleTooltips"]);
    }

    // ---- LyraStepsItem.Index ----

    [Fact]
    public void Steps_WithoutIndex_AreNumberedInTheirOrder()
    {
        var steps = Render<LyraSteps>(parameters => parameters
            .Add(component => component.Value, 1)
            .Add(component => component.ChildContent, builder =>
            {
                foreach (var title in new[] { "Dépôt", "Examen", "Décision" })
                {
                    builder.OpenComponent<LyraStepsItem>(0);
                    builder.AddAttribute(1, nameof(LyraStepsItem.Title), title);
                    builder.CloseComponent();
                }
            }));

        Assert.Equal(["1", "2", "3"], steps.FindAll(".lyra-steps__number").Select(number => number.TextContent));
        var selected = Assert.Single(steps.FindAll(".lyra-steps__item--selected"));
        Assert.Contains("Examen", selected.TextContent, StringComparison.Ordinal);
    }

    // ---- LyraOverlayService.Dispose ----

    [Fact]
    public async Task OverlayService_Dispose_ClosesEveryDialogAndSaysSo()
    {
        var service = new LyraOverlayService();
        var changes = 0;
        service.OpenDialog(new LyraDialogRequest("Premier", _ => { }));
        var awaited = service.OpenDialogAsync(new LyraDialogRequest("Second", _ => { }));
        service.Changed += () => changes++;

        service.Dispose();

        Assert.Null(await awaited);
        Assert.Null(service.Dialog);
        Assert.Empty(service.Dialogs);
        Assert.Equal(1, changes);
    }

    // ---- LyraTreeItem: a load replaced by a newer one ----

    [Fact]
    public async Task TreeItem_AReplacedLoadThatStops_IsNeitherAFailureNorTheEndOfTheNewLoad()
    {
        var firstGate = new TaskCompletionSource();
        var calls = 0;
        Exception? reported = null;
        Func<CancellationToken, Task> loader = async token =>
        {
            if (++calls == 1)
            {
                await firstGate.Task;
                token.ThrowIfCancellationRequested();
                return;
            }

            await new TaskCompletionSource().Task;
        };
        var item = Render<LyraTreeItem<string>>(parameters => parameters
            .Add(component => component.Value, "root")
            .Add(component => component.Text, "Racine")
            .Add(component => component.LoadChildren, loader)
            .Add(component => component.OnLoadError, (Exception exception) => reported = exception));

        item.Find(".lyra-tree__toggle").Click();
        item.Find(".lyra-tree__toggle").Click();
        item.Find(".lyra-tree__toggle").Click();
        Assert.Equal(2, calls);
        await item.InvokeAsync(firstGate.SetResult);

        Assert.Null(reported);
        Assert.Equal("status", item.Find(".lyra-tree__state").GetAttribute("role"));
    }

    // ---- LyraSpreadsheetValue / LyraSpreadsheetData ----

    [Fact]
    public void SpreadsheetValue_AnErrorWithoutACode_IsRefused() =>
        Assert.Throws<ArgumentNullException>(() => LyraSpreadsheetValue.FromError(null!));

    [Fact]
    public void SpreadsheetAddress_ANegativeRow_IsRefused()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => LyraSpreadsheetData.Address(-1, 0));

        Assert.Equal("row", exception.ParamName);
    }

    // ---- LyraValidatorBase: a failure nobody handles ----

    [Fact]
    public void Validator_AFieldValidationFailureWithoutHandler_ReachesTheErrorBoundary()
    {
        var host = Render<ValidatorUnhandledFailureTestHost>();

        host.InvokeAsync(host.Instance.Trigger);

        host.WaitForAssertion(() => Assert.Equal("validation failure", host.Find(".boundary-error").TextContent));
    }

    // ---- LyraTextBox.Debounce: the pending value is not lost ----

    [Fact]
    public void TextBoxDebounce_SubmittingDuringTheDelay_SubmitsTheTypedValue()
    {
        var model = new TextModel();
        string? submitted = null;
        var form = Render<EditForm>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.OnValidSubmit, (EditContext _) => submitted = model.Text)
            .Add(component => component.ChildContent, (EditContext _) => DebouncedTextBox(model)));

        _ = form.Find("input").InputAsync(new ChangeEventArgs { Value = "abc" });
        form.Find("form").Submit();

        Assert.Equal("abc", submitted);
    }

    [Fact]
    public void TextBoxDebounce_LeavingTheFieldDuringTheDelay_UpdatesTheValue()
    {
        var model = new TextModel();
        var form = Render<EditForm>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.ChildContent, (EditContext _) => DebouncedTextBox(model)));

        _ = form.Find("input").InputAsync(new ChangeEventArgs { Value = "abc" });
        Assert.Equal(string.Empty, model.Text);
        form.Find("input").Blur();

        Assert.Equal("abc", model.Text);
    }

    private RenderFragment DebouncedTextBox(TextModel model) => builder =>
    {
        builder.OpenComponent<LyraTextBox>(0);
        builder.AddAttribute(1, nameof(LyraTextBox.Value), model.Text);
        builder.AddAttribute(2, nameof(LyraTextBox.ValueChanged), EventCallback.Factory.Create<string>(this, text => model.Text = text));
        builder.AddAttribute(3, nameof(LyraTextBox.ValueExpression), (Expression<Func<string>>)(() => model.Text));
        builder.AddAttribute(4, nameof(LyraTextBox.Debounce), TimeSpan.FromHours(1));
        builder.CloseComponent();
    };

    private sealed class TextModel
    {
        public string Text { get; set; } = string.Empty;
    }

    // ---- LyraImage ----

    [Fact]
    public void Image_Fit_LeavesTheHeightToTheAttributes_SoTheBoxIsTheOneGiven()
    {
        var image = Render<LyraImage>(parameters => parameters
            .Add(component => component.Source, "/photo.png")
            .Add(component => component.Alt, "Photo")
            .Add(component => component.Width, 180)
            .Add(component => component.Height, 120)
            .Add(component => component.Fit, LyraImageFit.Cover));

        var img = image.Find("img");
        Assert.Equal(["lyra-image", "lyra-image--cover"], img.ClassList);
        Assert.Equal("120", img.GetAttribute("height"));
        // object-fit only shows inside a box of its own: the base rule no longer forces height:auto,
        // which replaced the height attribute by the picture's own ratio; only a natural image takes it.
        var css = ShippedLookTests.Css;
        Assert.Matches(@"\.lyra-image \{ display: block; max-width: 100%; \}", css);
        Assert.Matches(@"\.lyra-image--natural \{ height: auto; \}", css);
        Assert.DoesNotMatch(@"\.lyra-image--(contain|cover) \{[^}]*height", css);
    }

    [Fact]
    public void Image_AnInvalidHeight_NamesTheHeight()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraImage>(parameters => parameters
            .Add(component => component.Source, "/photo.png")
            .Add(component => component.Alt, "Photo")
            .Add(component => component.Height, 0)));

        Assert.Equal(nameof(LyraImage.Height), exception.ParamName);
    }

    [Fact]
    public void TextArea_AnInvalidMaxLength_NamesTheMaxLength()
    {
        var value = string.Empty;
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => this.RenderBound<LyraTextArea, string>(value, parameters => parameters
            .Add(component => component.MaxLength, 0)));

        Assert.Equal(nameof(LyraTextArea.MaxLength), exception.ParamName);
    }

    // ---- PhosphorIconGlyphs.For ----

    [Fact]
    public void IconGlyphs_EveryNameHasItsGlyph_AndAnUnknownNameIsRefused()
    {
        foreach (var name in Enum.GetValues<LyraIconName>())
        {
            Assert.False(string.IsNullOrEmpty(PhosphorIconGlyphs.For(name).PathData), name.ToString());
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => PhosphorIconGlyphs.For((LyraIconName)9999));
    }

    // ---- LyraLoadingState ----

    [Fact]
    public void LoadingState_LoadsFromSeveralThreads_AreCountedExactly()
    {
        var state = new LyraLoadingState();

        Parallel.For(0, 200_000, index =>
        {
            if (index % 2 == 0)
            {
                state.Begin();
                state.End();
            }
            else
            {
                using var _ = state.Track();
            }
        });

        Assert.False(state.Loading);
        state.Begin();
        Assert.True(state.Loading);
        state.End();
        Assert.False(state.Loading);
    }

    // ---- LyraMain.AutoHideScrollbar ----

    [Fact]
    public void Main_TurningAutoHideOff_StopsWatchingTheScroll_AndOnAgainWatchesIt()
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        var main = Render<LyraMain>(parameters => parameters
            .Add(component => component.Scrollable, true)
            .Add(component => component.AutoHideScrollbar, true)
            .AddChildContent("Main"));
        Assert.Single(module.Invocations["watchScrolling"]);

        main.Render(parameters => parameters.Add(component => component.AutoHideScrollbar, false));
        Assert.Single(module.Invocations["unwatchScrolling"]);

        main.Render(parameters => parameters.Add(component => component.AutoHideScrollbar, true));
        Assert.Equal(2, module.Invocations["watchScrolling"].Count);
    }

    // ---- LyraSlider ----

    [Fact]
    public void Slider_WritesItsValueTextInTheCurrentCulture_AndItsNumbersInvariant()
    {
        var value = 0.5;
        var slider = this.RenderBound<LyraSlider, double>(value, parameters => parameters
            .Add(component => component.Minimum, 0d)
            .Add(component => component.Maximum, 1d)
            .Add(component => component.Step, 0.1d));

        var input = slider.Find("input");
        Assert.Equal("0,5", input.GetAttribute("aria-valuetext"));
        Assert.Equal("0.5", input.GetAttribute("aria-valuenow"));
        Assert.Equal("0.5", input.GetAttribute("value"));
        Assert.Equal("0,5", slider.Find("output").TextContent);
    }

    // ---- LyraValueAxis.TickCount ----

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void ValueAxis_ATickCountBelowOne_IsRefused(int tickCount)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraValueAxis>(parameters => parameters
            .Add(component => component.Minimum, 0d)
            .Add(component => component.Maximum, 10d)
            .Add(component => component.TickCount, tickCount)));

        Assert.Equal(nameof(LyraValueAxis.TickCount), exception.ParamName);
    }

    // ---- LyraDropDown / LyraListBox: a disabled option cannot be parsed in ----

    private static readonly LyraOption<string>[] OptionsWithADisabledOne =
        [new("a", "Alpha"), new("b", "Beta", Disabled: true)];

    [Fact]
    public void DropDown_TheIndexOfADisabledOption_DoesNotParse()
    {
        var value = "a";
        var dropDown = this.RenderBound<ParsingDropDown, string>(value, parameters => parameters
            .Add(component => component.Options, OptionsWithADisabledOne));

        Assert.True(dropDown.Instance.Parse("0", out var enabled));
        Assert.Equal("a", enabled);
        Assert.False(dropDown.Instance.Parse("1", out _));
    }

    [Fact]
    public void ListBox_TheIndexOfADisabledOption_DoesNotParse()
    {
        var value = "a";
        var listBox = this.RenderBound<ParsingListBox, string>(value, parameters => parameters
            .Add(component => component.Options, OptionsWithADisabledOne));

        Assert.True(listBox.Instance.Parse("0", out var enabled));
        Assert.Equal("a", enabled);
        Assert.False(listBox.Instance.Parse("1", out _));
    }

    private sealed class ParsingDropDown : LyraDropDown<string>
    {
        public bool Parse(string text, out string value) => TryParseValueFromString(text, out value, out _);
    }

    private sealed class ParsingListBox : LyraListBox<string, string>
    {
        public bool Parse(string text, out string value) => TryParseValueFromString(text, out value, out _);
    }
}
