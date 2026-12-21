using System.Globalization;
using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Options added to components other applications already use. Each one is proved twice: left
/// unset, the component renders the markup and runs the behaviour it had before the option
/// existed; set, it does what the option says.
/// </summary>
public sealed class OptInEvolutionTests : LyraBunitContext
{
    private const string FocusModule = LyraModules.Focus;
    private const string GridModule = LyraModules.Grid;

    [Fact]
    public void Tabs_WithoutExternalBinding_SwitchTheirVisiblePanel()
    {
        RenderFragment tabs = builder =>
        {
            builder.OpenComponent<LyraTabsItem>(0);
            builder.AddAttribute(1, nameof(LyraTabsItem.Title), "First");
            builder.AddAttribute(2, nameof(LyraTabsItem.ChildContent), (RenderFragment)(content => content.AddContent(0, "First panel")));
            builder.CloseComponent();
            builder.OpenComponent<LyraTabsItem>(3);
            builder.AddAttribute(4, nameof(LyraTabsItem.Title), "Second");
            builder.AddAttribute(5, nameof(LyraTabsItem.ChildContent), (RenderFragment)(content => content.AddContent(0, "Second panel")));
            builder.CloseComponent();
        };
        var cut = Render<LyraTabs>(parameters => parameters.Add(component => component.ChildContent, tabs));

        cut.WaitForAssertion(() => Assert.Equal("true", cut.FindAll("[role='tab']")[0].GetAttribute("aria-selected")));
        cut.FindAll("[role='tab']")[1].Click();

        Assert.Equal("true", cut.FindAll("[role='tab']")[1].GetAttribute("aria-selected"));
        Assert.Equal("Second panel", cut.FindAll("[role='tabpanel']")[1].TextContent);
        Assert.True(cut.FindAll("[role='tabpanel']")[0].HasAttribute("hidden"));
        Assert.False(cut.FindAll("[role='tabpanel']")[1].HasAttribute("hidden"));
    }

    // ---- dialogs ---------------------------------------------------------------------------------

    [Fact]
    public void Dialog_WithoutDismissible_RendersTheMarkupItAlwaysHad()
    {
        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Id, "confirm")
            .Add(component => component.Open, true)
            .Add(component => component.Title, "Confirmation")
            .Add(component => component.CloseLabel, "Fermer")
            .AddChildContent("Continuer ?"));

        dialog.MarkupMatches("""
            <div class="lyra-overlay" role="presentation">
              <section id="confirm" class="lyra-dialog" role="dialog" aria-modal="true" aria-labelledby="confirm-title">
                <button type="button" class="lyra-visually-hidden" data-focus-sentinel aria-label="Fin du dialogue"></button>
                <header class="lyra-dialog__header">
                  <h2 id="confirm-title" class="lyra-dialog__title">Confirmation</h2>
                  <button type="button" class="lyra-dialog__close" aria-label="Fermer" title="Fermer" autofocus diff:ignoreChildren></button>
                </header>
                <div class="lyra-dialog__content" tabindex="-1">Continuer ?</div>
                <button type="button" class="lyra-visually-hidden" data-focus-sentinel aria-label="Début du dialogue"></button>
              </section>
            </div>
            """);
    }

    [Fact]
    public void DialogRequest_WithoutTheNewOptions_ClosesOnBackdropEscapeAndItsButtonAsBefore()
    {
        var request = new LyraDialogRequest("Confirmation", Content("Continuer ?"));
        Assert.True(request.CloseOnBackdrop);
        Assert.True(request.Dismissible);

        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        service.OpenDialog(request);
        host.WaitForAssertion(() => Assert.Equal("dialog", host.Find(".lyra-dialog").GetAttribute("role")));
        Assert.False(host.Find(".lyra-dialog").HasAttribute("tabindex"));
        Assert.False(host.Find(".lyra-dialog").HasAttribute("aria-describedby"));
        Assert.False(host.Find(".lyra-dialog__content").HasAttribute("id"));
        host.Find(".lyra-overlay").Click();
        Assert.Null(service.Dialog);

        OpenAndWait(service, host, new LyraDialogRequest("Confirmation", Content("Continuer ?")));
        host.Find(".lyra-dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Null(service.Dialog);

        OpenAndWait(service, host, new LyraDialogRequest("Confirmation", Content("Continuer ?")));
        host.Find(".lyra-dialog__close").Click();
        Assert.Null(service.Dialog);
    }

    [Fact]
    public void Dialog_WithABackdropThatCloses_ActivatesTheFocusTrapWithTheCallItAlwaysMade()
    {
        var module = JSInterop.SetupModule(FocusModule);

        var dialog = Render<LyraDialog>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Title, "Confirmation"));

        dialog.WaitForAssertion(() => Assert.Single(module.Invocations["activateDialog"]));
        Assert.Equal(2, module.Invocations["activateDialog"][0].Arguments.Count);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void DialogRequest_WithABackdropThatClosesNothing_AsksTheTrapToHoldFocusOnIt(bool closeOnBackdrop, bool dismissible)
    {
        var module = JSInterop.SetupModule(FocusModule);
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        service.OpenDialog(new LyraDialogRequest("Confirmation", Content("Continuer ?"))
        {
            CloseOnBackdrop = closeOnBackdrop,
            Dismissible = dismissible
        });

        host.WaitForAssertion(() => Assert.Single(module.Invocations["activateDialog"]));
        var arguments = module.Invocations["activateDialog"][0].Arguments;
        Assert.Equal(3, arguments.Count);
        Assert.Equal(true, arguments[2]);
    }

    [Fact]
    public void DialogRequest_CloseOnBackdropFalse_IgnoresTheBackdropOnly()
    {
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        OpenAndWait(service, host, new LyraDialogRequest("Confirmation", Content("Continuer ?")) { CloseOnBackdrop = false });

        host.Find(".lyra-overlay").Click();
        Assert.NotNull(service.Dialog);
        Assert.Single(host.FindAll(".lyra-dialog__close"));
        Assert.Equal("dialog", host.Find(".lyra-dialog").GetAttribute("role"));

        host.Find(".lyra-dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Null(service.Dialog);
    }

    [Fact]
    public async Task DialogRequest_NotDismissible_IsAnAlertDialogThatOnlyItsContentCloses()
    {
        var module = JSInterop.SetupModule(FocusModule);
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        var pending = service.OpenDialogAsync(new LyraDialogRequest("Mise à jour", Content("Installation en cours."))
        {
            Dismissible = false,
            FooterContent = builder =>
            {
                builder.OpenElement(0, "button");
                builder.AddAttribute(1, "type", "button");
                builder.AddAttribute(2, "class", "done");
                builder.AddAttribute(3, "onclick", EventCallback.Factory.Create(this, () => service.CloseDialog("done")));
                builder.AddContent(4, "Terminer");
                builder.CloseElement();
            }
        });

        host.WaitForAssertion(() => Assert.Single(host.FindAll(".lyra-dialog")));
        var dialog = host.Find(".lyra-dialog");
        Assert.Equal("alertdialog", dialog.GetAttribute("role"));
        Assert.Equal("true", dialog.GetAttribute("aria-modal"));
        Assert.Equal("-1", dialog.GetAttribute("tabindex"));
        Assert.Equal(host.Find(".lyra-dialog__content").Id, dialog.GetAttribute("aria-describedby"));
        Assert.Empty(host.FindAll(".lyra-dialog__close"));
        Assert.Equal(2, host.FindAll("[data-focus-sentinel]").Count);
        host.WaitForAssertion(() => Assert.Single(module.Invocations["activateDialog"]));

        host.Find(".lyra-overlay").Click();
        host.Find(".lyra-dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.NotNull(service.Dialog);
        Assert.False(pending.IsCompleted);

        host.Find(".done").Click();

        Assert.Equal("done", await pending);
        Assert.Null(service.Dialog);
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".lyra-dialog")));
    }

    /// <summary>Renders an open dialog that reports its open state to <paramref name="openChanged"/>, plus the parameters <paramref name="more"/> adds.</summary>
    private IRenderedComponent<LyraDialog> RenderOpenDialog(Action<bool> openChanged, Action<ComponentParameterCollectionBuilder<LyraDialog>> more) =>
        Render<LyraDialog>(parameters =>
        {
            parameters
                .Add(component => component.Open, true)
                .Add(component => component.OpenChanged, openChanged);
            more(parameters);
        });

    [Fact]
    public void Dialog_NotDismissible_IgnoresEscapeAndOverridesCloseOnBackdrop()
    {
        var open = true;
        var dialog = RenderOpenDialog(value => open = value, parameters => parameters
            .Add(component => component.Title, "Mise à jour")
            .Add(component => component.CloseOnBackdrop, true)
            .Add(component => component.Dismissible, false)
            .AddChildContent("Installation en cours."));

        dialog.Find(".lyra-overlay").Click();
        dialog.Find(".lyra-dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.True(open);
        Assert.Equal("alertdialog", dialog.Find(".lyra-dialog").GetAttribute("role"));
        // No close button, so no autofocus on a button that is not there: the panel takes the focus.
        Assert.Empty(dialog.FindAll(".lyra-dialog__close"));
        Assert.Empty(dialog.FindAll("[autofocus]"));
        Assert.Equal("-1", dialog.Find(".lyra-dialog").GetAttribute("tabindex"));
    }

    [Fact]
    public void Dialog_ModelessWindow_KeepsItsCloseButtonWithoutAutofocus_AndEscapeStillClosesIt()
    {
        var open = true;
        var dialog = RenderOpenDialog(value => open = value, parameters => parameters
            .Add(component => component.Modal, false)
            .Add(component => component.Title, "Journal")
            .AddChildContent("Lignes"));

        var close = dialog.Find(".lyra-dialog__close");
        Assert.False(close.HasAttribute("autofocus"));
        Assert.Equal(close.GetAttribute("aria-label"), close.GetAttribute("title"));
        Assert.NotNull(close.QuerySelector("svg.lyra-icon"));
        Assert.DoesNotContain("×", close.TextContent, StringComparison.Ordinal);

        dialog.Find(".lyra-dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.False(open);
    }

    // ---- numeric ---------------------------------------------------------------------------------

    [Fact]
    public void Numeric_WithoutClamp_KeepsAValueOutsideItsBoundsAsBefore()
    {
        WithCulture(CultureInfo.InvariantCulture, () =>
        {
            int value = 5;
            var numeric = Render<LyraNumeric<int>>(parameters => parameters
                .BindValue(() => value, next => value = next)
                .Add(component => component.Minimum, 0d)
                .Add(component => component.Maximum, 100d));

            numeric.MarkupMatches("""<input name="value" class="lyra-input lyra-numeric" type="number" value="5" min="0" max="100" />""");

            numeric.Find("input").Change("150");
            Assert.Equal(150, value);
            Assert.Equal("150", numeric.Find("input").GetAttribute("value"));

            numeric.Find("input").Change("-7");
            Assert.Equal(-7, value);
        });
    }

    [Fact]
    public void Numeric_Clamp_BringsAnIntegerBackToTheNearestBound()
    {
        WithCulture(CultureInfo.InvariantCulture, () =>
        {
            var received = new List<int>();
            var value = 5;
            var numeric = Render<LyraNumeric<int>>(parameters => parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueChanged, received.Add)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.Minimum, 0d)
                .Add(component => component.Maximum, 100d)
                .Add(component => component.Clamp, true));

            numeric.Find("input").Change("150");
            Assert.Equal(100, received[^1]);
            Assert.Equal("100", numeric.Find("input").GetAttribute("value"));

            numeric.Find("input").Change("-7");
            Assert.Equal(0, received[^1]);
            Assert.Equal("0", numeric.Find("input").GetAttribute("value"));

            numeric.Find("input").Change("42");
            Assert.Equal(42, received[^1]);
        });
    }

    [Fact]
    public void Numeric_Clamp_RendersTheTypedTextThenTheBoundSoTheBrowserTextIsReplaced()
    {
        WithCulture(CultureInfo.InvariantCulture, () =>
        {
            // The value is already the maximum: without the extra render, the second render would
            // carry the same "20" and the browser would keep the "150" the reader typed.
            var value = 20;
            var numeric = Render<LyraNumeric<int>>(parameters => parameters
                .BindValue(() => value, next => value = next)
                .Add(component => component.Minimum, 0d)
                .Add(component => component.Maximum, 20d)
                .Add(component => component.Clamp, true));

            var before = numeric.RenderCount;
            numeric.Find("input").Change("150");
            numeric.WaitForAssertion(() => Assert.Equal(before + 2, numeric.RenderCount));
            Assert.Equal("20", numeric.Find("input").GetAttribute("value"));
            Assert.Equal(20, value);

            // Within the bounds nothing is clamped: one render, as without the parameter.
            before = numeric.RenderCount;
            numeric.Find("input").Change("7");
            Assert.Equal(before + 1, numeric.RenderCount);
            Assert.Equal(7, value);
        });
    }

    [Fact]
    public void Numeric_WithoutClamp_RendersOnceForAChangeAsBefore()
    {
        WithCulture(CultureInfo.InvariantCulture, () =>
        {
            var value = 20;
            var numeric = Render<LyraNumeric<int>>(parameters => parameters
                .BindValue(() => value, next => value = next)
                .Add(component => component.Minimum, 0d)
                .Add(component => component.Maximum, 20d));

            var before = numeric.RenderCount;
            numeric.Find("input").Change("150");
            Assert.Equal(before + 1, numeric.RenderCount);
            Assert.Equal("150", numeric.Find("input").GetAttribute("value"));
        });
    }

    [Fact]
    public void Numeric_Clamp_WorksForLongDecimalAndDouble()
    {
        WithCulture(CultureInfo.InvariantCulture, () =>
        {
            Assert.Equal(9_000_000_000L, ClampThrough<long>("0", "9000000000", "12000000000", 0L));
            Assert.Equal(10.5m, ClampThrough<decimal>("0.5", "10.5", "12.75", 1m));
            Assert.Equal(0.5m, ClampThrough<decimal>("0.5", "10.5", "0.25", 1m));
            Assert.Equal(-1.25d, ClampThrough<double>("-1.25", "1.25", "-3.5", 0d));
            Assert.Equal(0.75d, ClampThrough<double>("-1.25", "1.25", "0.75", 0d));
        });
    }

    [Fact]
    public void Numeric_Clamp_OnNullableTypesKeepsNullAndClampsValues()
    {
        WithCulture(CultureInfo.InvariantCulture, () =>
        {
            Assert.Equal(100, ClampThrough<int?>("0", "100", "500", null));
            Assert.Null(ClampThrough<int?>("0", "100", string.Empty, initial: 20));
            Assert.Equal(-2L, ClampThrough<long?>("-2", "2", "-9", null));
            Assert.Equal(2.5m, ClampThrough<decimal?>("0", "2.5", "3", null));
            Assert.Null(ClampThrough<decimal?>("0", "2.5", string.Empty, initial: 1m));
            Assert.Equal(1d, ClampThrough<double?>("0", "1", "1.5", null));
        });
    }

    [Fact]
    public void Numeric_Clamp_IgnoresABoundThatIsMissingOrDoesNotConvert()
    {
        WithCulture(CultureInfo.InvariantCulture, () =>
        {
            // 2.5 is no int: the bound is ignored, as an unreadable text bound was.
            Assert.Equal(500, ClampThrough<int>(null, "2.5", "500", 0));
            Assert.Equal(0, ClampThrough<int>("0", null, "-4", 5));
        });
    }

    // The bounds are written as the invariant text the browser reads, then passed as the double the
    // parameters are.
    private TValue ClampThrough<TValue>(string? minimum, string? maximum, string typed, TValue initial)
    {
        var value = initial;
        var numeric = Render<LyraNumeric<TValue>>(parameters => parameters
            .Add(component => component.Value, initial)
            .Add(component => component.ValueChanged, next => value = next)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.Minimum, minimum is null ? null : double.Parse(minimum, CultureInfo.InvariantCulture))
            .Add(component => component.Maximum, maximum is null ? null : double.Parse(maximum, CultureInfo.InvariantCulture))
            .Add(component => component.Clamp, true));

        numeric.Find("input").Change(typed);
        return value;
    }

    // ---- split button ----------------------------------------------------------------------------

    [Fact]
    public void SplitButton_IconOnly_NamesItsMainPartThroughLabel()
    {
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, string.Empty)
            .Add(component => component.Icon, Icon(LyraIconName.Eye))
            .Add(component => component.Label, "Aperçu")
            .Add(component => component.MenuLabel, "Autres actions"));

        var main = split.Find(".lyra-split-button__main");
        Assert.Equal("Aperçu", main.GetAttribute("aria-label"));
        Assert.Equal(string.Empty, main.TextContent.Trim());
        Assert.NotNull(main.QuerySelector("svg"));
    }
    [Fact]
    public void SplitButton_WithoutVariantOrIcon_RendersTheMarkupItAlwaysHad()
    {
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Publier")
            .Add(component => component.MenuLabel, "Autres actions"));

        split.MarkupMatches("""
            <div class="lyra-split-button lyra-split-button--medium">
              <button type="button" class="lyra-split-button__main">Publier</button>
              <button type="button" class="lyra-split-button__toggle" aria-haspopup="menu" aria-expanded="false" aria-label="Autres actions">
                <svg class="lyra-icon lyra-icon--small" viewBox:ignore fill="currentColor" focusable="false" aria-hidden="true"><path d:ignore></path></svg>
              </button>
            </div>
            """);
        Assert.Equal("Publier", split.Find(".lyra-split-button__main").InnerHtml);
        Assert.Equal(LyraButtonVariant.Secondary, new LyraSplitButton().Variant);
    }

    [Theory]
    [InlineData(LyraButtonVariant.Secondary, null)]
    [InlineData(LyraButtonVariant.Primary, "lyra-split-button--primary")]
    [InlineData(LyraButtonVariant.Ghost, "lyra-split-button--ghost")]
    [InlineData(LyraButtonVariant.Danger, "lyra-split-button--danger")]
    [InlineData(LyraButtonVariant.Success, "lyra-split-button--success")]
    [InlineData(LyraButtonVariant.Warning, "lyra-split-button--warning")]
    [InlineData(LyraButtonVariant.GhostDanger, "lyra-split-button--ghostdanger")]
    public void SplitButton_Variant_AddsItsModifierExceptTheOriginalSecondary(LyraButtonVariant variant, string? expected)
    {
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Publier")
            .Add(component => component.Variant, variant));

        var classes = split.Find(".lyra-split-button").ClassList.ToArray();
        var expectedClasses = expected is null
            ? new[] { "lyra-split-button", "lyra-split-button--medium" }
            : new[] { "lyra-split-button", "lyra-split-button--medium", expected };
        Assert.Equal(expectedClasses, classes);
    }

    [Theory]
    [InlineData(LyraControlSize.Small)]
    [InlineData(LyraControlSize.Medium)]
    [InlineData(LyraControlSize.Large)]
    public void SplitButton_Icon_IsDrawnBeforeTheTextOfTheMainPartOnly(LyraControlSize size)
    {
        var split = Render<LyraSplitButton>(parameters => parameters
            .Add(component => component.Text, "Publier")
            .Add(component => component.Size, size)
            .Add(component => component.Icon, Icon(LyraIconName.RocketLaunch)));

        var main = split.Find(".lyra-split-button__main");
        var icon = Assert.Single(main.QuerySelectorAll("svg"));
        Assert.Same(icon, main.FirstElementChild);
        // No size of its own: the split button sizes it (IconContainerSizingTests).
        Assert.Equal(["lyra-icon"], icon.ClassList);
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Equal("Publier", main.TextContent.Trim());
        Assert.EndsWith("Publier", main.InnerHtml, StringComparison.Ordinal);

        var toggleIcon = Assert.Single(split.Find(".lyra-split-button__toggle").QuerySelectorAll("svg"));
        Assert.Contains("lyra-icon--small", toggleIcon.ClassList);
    }

    // ---- fieldset --------------------------------------------------------------------------------

    [Fact]
    public void Fieldset_WithoutExpandedChanged_RendersAsBeforeAndRunsNoScript()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;

        var open = Render<LyraFieldset>(parameters => parameters
            .Add(component => component.Legend, Content("Avancé"))
            .Add(component => component.Collapsible, true)
            .AddChildContent("Champs"));
        var folded = Render<LyraFieldset>(parameters => parameters
            .Add(component => component.Legend, Content("Avancé"))
            .Add(component => component.Collapsible, true)
            .Add(component => component.Expanded, false)
            .AddChildContent("Champs"));
        var plain = Render<LyraFieldset>(parameters => parameters
            .Add(component => component.Legend, Content("Contact"))
            .AddChildContent("Champs"));

        open.MarkupMatches("""
            <fieldset class="lyra-fieldset lyra-fieldset--collapsible">
              <details open>
                <summary class="lyra-fieldset__legend lyra-fieldset__summary">Avancé</summary>
                <div class="lyra-fieldset__content">Champs</div>
              </details>
            </fieldset>
            """);
        folded.MarkupMatches("""
            <fieldset class="lyra-fieldset lyra-fieldset--collapsible">
              <details>
                <summary class="lyra-fieldset__legend lyra-fieldset__summary">Avancé</summary>
                <div class="lyra-fieldset__content">Champs</div>
              </details>
            </fieldset>
            """);
        plain.MarkupMatches("""
            <fieldset class="lyra-fieldset">
              <legend class="lyra-fieldset__legend">Contact</legend>
              <div class="lyra-fieldset__content">Champs</div>
            </fieldset>
            """);
        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public async Task Fieldset_ExpandedChanged_ReportsWhatTheReaderDoesButNotWhatTheHostDid()
    {
        var module = JSInterop.SetupModule(FocusModule);
        var host = Render<FieldsetToggleTestHost>();

        host.WaitForAssertion(() => Assert.Single(module.Invocations["observeFieldsetToggle"]));
        Assert.False(host.Find("details").HasAttribute("open"));
        var reference = module.Invocations["observeFieldsetToggle"][0].Arguments[1]!;

        // The reader opens, then closes the group; the bound value follows.
        await host.InvokeAsync(() => InvokeJsCallback(reference, "LyraFieldset.Toggled", true));
        Assert.True(host.Instance.Expanded);
        await host.InvokeAsync(() => InvokeJsCallback(reference, "LyraFieldset.Toggled", false));
        Assert.False(host.Instance.Expanded);
        Assert.Equal(new[] { true, false }, host.Instance.Reported);

        // The host opens it: the toggle the browser fires for that change is not echoed back.
        await host.InvokeAsync(() => host.Instance.Open(true));
        Assert.True(host.Find("details").HasAttribute("open"));
        await host.InvokeAsync(() => InvokeJsCallback(reference, "LyraFieldset.Toggled", true));
        Assert.Equal(new[] { true, false }, host.Instance.Reported);

        // The listener goes when the callback does, on the same fieldset.
        await host.InvokeAsync(host.Instance.StopListening);
        host.WaitForAssertion(() => Assert.Single(module.Invocations["disposeFieldsetToggle"]));
        Assert.Single(module.Invocations["observeFieldsetToggle"]);
    }

    [Fact]
    public void Fieldset_ExpandedChangedOnANonCollapsibleGroup_RunsNoScript()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;

        Render<LyraFieldset>(parameters => parameters
            .Add(component => component.Legend, Content("Contact"))
            .Add(component => component.ExpandedChanged, (bool _) => { })
            .AddChildContent("Champs"));

        Assert.Empty(JSInterop.Invocations);
    }

    // ---- data grid -------------------------------------------------------------------------------

    [Fact]
    public void Grid_WithoutMaxHeight_KeepsTheViewportAndTheInteropItHadBefore()
    {
        var module = JSInterop.SetupModule(GridModule);

        var virtualized = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, new[] { 1, 2, 3 })
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual));

        virtualized.WaitForAssertion(() => Assert.NotEmpty(module.Invocations["applyLayout"]));
        Assert.Equal(
            new[] { "lyra-data-grid__viewport", "lyra-data-grid__viewport--virtual" },
            virtualized.Find(".lyra-data-grid__viewport").ClassList.ToArray());
        Assert.All(module.Invocations["applyLayout"], invocation => Assert.Equal(5, invocation.Arguments.Count));
        Assert.Empty(module.Invocations["applyMaxHeight"]);
        Assert.DoesNotContain("style=", virtualized.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PlainGrid_WithoutMaxHeight_KeepsItsViewportAndMakesNoCeilingCall()
    {
        var module = JSInterop.SetupModule(GridModule);

        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, new[] { 1, 2, 3 }));

        Assert.Equal(new[] { "lyra-data-grid__viewport" }, grid.Find(".lyra-data-grid__viewport").ClassList.ToArray());
        Assert.Empty(module.Invocations["applyMaxHeight"]);
        Assert.Empty(module.Invocations["applyLayout"]);
    }

    [Fact]
    public void VirtualizedGrid_MaxHeight_CapsTheViewportThroughTheScript()
    {
        var module = JSInterop.SetupModule(GridModule);

        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, Enumerable.Range(0, 10_000).ToArray())
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
            .Add(component => component.MaxHeight, " 20rem "));

        grid.WaitForAssertion(() => Assert.Single(module.Invocations["applyMaxHeight"]));
        Assert.Equal("20rem", module.Invocations["applyMaxHeight"][0].Arguments[1]);
        Assert.Contains("lyra-data-grid__viewport--capped", grid.Find(".lyra-data-grid__viewport").ClassList);
        Assert.Contains("lyra-data-grid__viewport--virtual", grid.Find(".lyra-data-grid__viewport").ClassList);
        Assert.DoesNotContain("style=", grid.Markup, StringComparison.OrdinalIgnoreCase);

        // Removing the ceiling hands the viewport back to the fixed virtual height.
        grid.Render(parameters => parameters.Add(component => component.MaxHeight, null));
        grid.WaitForAssertion(() => Assert.Equal(2, module.Invocations["applyMaxHeight"].Count));
        Assert.Null(module.Invocations["applyMaxHeight"][1].Arguments[1]);
        Assert.DoesNotContain("lyra-data-grid__viewport--capped", grid.Find(".lyra-data-grid__viewport").ClassList);
    }

    [Fact]
    public void PlainGrid_MaxHeight_CapsTheViewportToo()
    {
        var module = JSInterop.SetupModule(GridModule);

        var grid = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, Enumerable.Range(0, 200).ToArray())
            .Add(component => component.MaxHeight, "50vh"));

        grid.WaitForAssertion(() => Assert.Single(module.Invocations["applyMaxHeight"]));
        Assert.Equal("50vh", module.Invocations["applyMaxHeight"][0].Arguments[1]);
        Assert.Contains("lyra-data-grid__viewport--capped", grid.Find(".lyra-data-grid__viewport").ClassList);
    }

    [Fact]
    public void Grid_MaxHeight_GivesWayToAnExplicitHeightOrToFilling()
    {
        var module = JSInterop.SetupModule(GridModule);

        var sized = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, new[] { 1, 2, 3 })
            .Add(component => component.ScrollMode, LyraDataGridScrollMode.Virtual)
            .Add(component => component.Height, "480px")
            .Add(component => component.MaxHeight, "20rem"));
        var filling = Render<LyraDataGrid<int>>(parameters => parameters
            .Add(component => component.Items, new[] { 1, 2, 3 })
            .Add(component => component.FillAvailableHeight, true)
            .Add(component => component.MaxHeight, "20rem"));

        sized.WaitForAssertion(() => Assert.NotEmpty(module.Invocations["applyLayout"]));
        Assert.DoesNotContain("lyra-data-grid__viewport--capped", sized.Find(".lyra-data-grid__viewport").ClassList);
        Assert.DoesNotContain("lyra-data-grid__viewport--capped", filling.Find(".lyra-data-grid__viewport").ClassList);
        Assert.Empty(module.Invocations["applyMaxHeight"]);
    }

    // ---- helpers ---------------------------------------------------------------------------------

    private static RenderFragment Content(string value) => builder => builder.AddContent(0, value);

    /// <summary>Opens <paramref name="request"/> through <paramref name="service"/> and waits until the host draws its dialog.</summary>
    private static void OpenAndWait(LyraOverlayService service, IRenderedComponent<LyraComponentsHost> host, LyraDialogRequest request)
    {
        service.OpenDialog(request);
        host.WaitForAssertion(() => Assert.Single(host.FindAll(".lyra-dialog")));
    }

    private static RenderFragment Icon(LyraIconName name) => builder =>
    {
        builder.OpenComponent<LyraIcon>(0);
        builder.AddComponentParameter(1, nameof(LyraIcon.Name), name);
        builder.CloseComponent();
    };

    private static void WithCulture(CultureInfo culture, Action action)
    {
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    // What the browser does through the DotNetObjectReference the script received.
    private static Task InvokeJsCallback(object reference, string identifier, params object?[] arguments)
    {
        var target = reference.GetType().GetProperty("Value")!.GetValue(reference)!;
        var method = target.GetType()
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Single(candidate => candidate.GetCustomAttribute<JSInvokableAttribute>()?.Identifier == identifier);
        return (Task)method.Invoke(target, arguments)!;
    }
}
