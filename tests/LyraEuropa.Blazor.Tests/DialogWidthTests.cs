using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class DialogWidthTests : LyraBunitContext
{
    private BunitJSModuleInterop DialogModule() => JSInterop.SetupModule(LyraModules.Dialog);

    [Fact]
    public void DialogWithoutWidth_KeepsItsClasses_AndLoadsNoDialogScript()
    {
        var module = DialogModule();
        var dialog = RenderDialog(width: null, size: LyraDialogSize.Large);

        var panel = dialog.Find("section.lyra-dialog");
        Assert.DoesNotContain("lyra-dialog--width", panel.ClassList);
        Assert.Contains("lyra-dialog--large", panel.ClassList);
        Assert.Empty(module.Invocations);
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Arguments.Contains(LyraModules.Dialog));
    }

    [Fact]
    public void Width_TakesThePlaceOfTheSize_AndIsWrittenByTheScriptNotAStyleAttribute()
    {
        var module = DialogModule();
        var dialog = RenderDialog(width: "30rem", size: LyraDialogSize.Large);

        var panel = dialog.Find("section.lyra-dialog");
        Assert.Contains("lyra-dialog--width", panel.ClassList);
        Assert.DoesNotContain("lyra-dialog--large", panel.ClassList);
        Assert.Null(panel.GetAttribute("style"));
        dialog.WaitForAssertion(() => Assert.Single(module.Invocations, call => call.Identifier == "setWidth"));
        Assert.Equal("30rem", module.Invocations.Single(call => call.Identifier == "setWidth").Arguments[1]);
    }

    [Fact]
    public void ChangingTheWidth_WritesItAgain_AndRemovingIt_ClearsIt()
    {
        var module = DialogModule();
        var dialog = RenderDialog(width: "30rem", size: null);
        dialog.WaitForAssertion(() => Assert.Single(module.Invocations, call => call.Identifier == "setWidth"));

        dialog.Render(parameters => parameters.Add(component => component.Width, "500px"));
        dialog.WaitForAssertion(() => Assert.Equal(2, module.Invocations.Count(call => call.Identifier == "setWidth")));
        Assert.Equal("500px", module.Invocations.Last(call => call.Identifier == "setWidth").Arguments[1]);

        dialog.Render(parameters => parameters.Add(component => component.Width, (string?)null));
        dialog.WaitForAssertion(() => Assert.Single(module.Invocations, call => call.Identifier == "clearWidth"));
        Assert.DoesNotContain("lyra-dialog--width", dialog.Find("section.lyra-dialog").ClassList);
    }

    [Theory]
    [InlineData("30")]
    [InlineData("30 rem")]
    [InlineData("30REM")]
    [InlineData("-5px")]
    [InlineData("0px")]
    [InlineData("")]
    [InlineData("calc(10px + 2rem)")]
    [InlineData("30rem;color:red")]
    [InlineData("30rem; --x: url(https://example.org)")]
    [InlineData("var(--lyra-x)")]
    [InlineData("100vh")]
    public void Width_RefusesAnythingButANumberAndAUnit(string width)
    {
        Assert.Throws<ArgumentException>(() => RenderDialog(width, size: null));
    }

    [Theory]
    [InlineData("500px")]
    [InlineData("30rem")]
    [InlineData("42.5em")]
    [InlineData("60ch")]
    [InlineData("80vw")]
    [InlineData("90%")]
    [InlineData("0.5rem")]
    public void Width_AcceptsALengthInAnAllowedUnit(string width)
    {
        DialogModule();
        var dialog = RenderDialog(width, size: null);

        Assert.Contains("lyra-dialog--width", dialog.Find("section.lyra-dialog").ClassList);
    }

    [Fact]
    public void RequestWidth_ReachesTheDialogRenderedByTheHost()
    {
        var module = DialogModule();
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        service.OpenDialog(new LyraDialogRequest("Client", Content("Fiche")) { Width = "30rem", CloseOnBackdrop = true });

        host.WaitForAssertion(() => Assert.Contains("lyra-dialog--width", host.Find("section.lyra-dialog").ClassList));
        host.WaitForAssertion(() => Assert.Equal("30rem", module.Invocations.Single(call => call.Identifier == "setWidth").Arguments[1]));
    }

    [Fact]
    public void RequestWithAnInvalidWidth_IsRefusedBeforeAnythingOpens()
    {
        using var service = new LyraOverlayService();

        Assert.Throws<ArgumentException>(() => service.OpenDialog(new LyraDialogRequest("Client", Content("Fiche")) { Width = "30rem;x" }));
        // Thrown at the call itself, not through the returned task: no caller is left waiting.
        Assert.Throws<ArgumentException>(() => { _ = service.OpenDialogAsync(new LyraDialogRequest("Client", Content("Fiche")) { Width = "wide" }); });
        Assert.Null(service.Dialog);
    }

    [Fact]
    public async Task ForComponent_OpensTheComponentWithItsParameters_AtTheRequestedWidth()
    {
        var module = DialogModule();
        using var service = new LyraOverlayService();
        var host = this.RenderOverlayHost(service);

        var request = LyraDialogRequest.ForComponent<LyraText>(
            "Honoraire",
            new Dictionary<string, object?>
            {
                [nameof(LyraText.ChildContent)] = (RenderFragment)(content => content.AddContent(0, "Montant")),
                [nameof(LyraText.Class)] = "width-probe",
            }) with
        { Width = "30rem", CloseOnBackdrop = false };
        var pending = service.OpenDialogAsync(request);

        host.WaitForAssertion(() => Assert.Equal("Montant", host.Find(".width-probe").TextContent));
        Assert.Contains("lyra-dialog--width", host.Find("section.lyra-dialog").ClassList);
        Assert.False(service.Dialog!.CloseOnBackdrop);
        // No close label given: the localized default names the close button.
        Assert.Equal("Fermer", host.Find(".lyra-dialog__close").GetAttribute("aria-label"));
        host.WaitForAssertion(() => Assert.Single(module.Invocations, call => call.Identifier == "setWidth"));

        service.CloseDialog("enregistré");

        Assert.Equal("enregistré", await pending);
    }

    [Fact]
    public void Stylesheet_CapsTheFreeWidthByTheViewport_AndEndsTheWaitWithoutScript()
    {
        var css = StylesheetSource.Read();

        Assert.Contains(".lyra-dialog--width { max-width: min(var(--lyra-dialog-width, 40rem), calc(100vw - 2rem)); }", css, StringComparison.Ordinal);
        Assert.Contains(".lyra-dialog--width:not([data-lyra-dialog-width-ready]) { animation: lyra-dialog-width-wait 1s step-end; }", css, StringComparison.Ordinal);
        Assert.Contains("@keyframes lyra-dialog-width-wait { from { opacity: 0; } }", css, StringComparison.Ordinal);
    }

    private IRenderedComponent<LyraDialog> RenderDialog(string? width, LyraDialogSize? size) => this.RenderFolderDialog(width, size);

    private static RenderFragment Content(string value) => DialogTestSetup.Content(value);
}
