using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The scripts of LyraDialog: dragging and the frozen scale attached as it opens and detached as it
/// closes, the window without focus sentinels nor close button, and the release on a lost circuit.
/// </summary>
public sealed class DialogScriptTests : LyraBunitContext
{
    private IRenderedComponent<LyraDialog> RenderDialog(Action<ComponentParameterCollectionBuilder<LyraDialog>> parameters) =>
        Render<LyraDialog>(builder =>
        {
            builder.Add(dialog => dialog.Title, "Réglages").Add(dialog => dialog.Open, true);
            parameters(builder);
        });

    [Theory]
    [InlineData(true, false, new[] { "attach" })]
    [InlineData(false, true, new[] { "attach", "freezeScale" })]
    [InlineData(true, true, new[] { "attach", "freezeScale" })]
    public void OpeningDialog_AttachesWhatItAsks_AndClosingDetachesIt(bool draggable, bool freeze, string[] attached)
    {
        var module = JSInterop.SetupModule(LyraModules.Dialog);
        module.Mode = JSRuntimeMode.Loose;
        var dialog = RenderDialog(parameters => parameters.Add(component => component.Draggable, draggable).Add(component => component.FreezeScale, freeze));

        Assert.Equal(attached, module.Invocations.Select(call => call.Identifier));
        dialog.Render(parameters => parameters.Add(component => component.Open, true));
        Assert.Equal(attached.Length, module.Invocations.Count);

        dialog.Render(parameters => parameters.Add(component => component.Open, false));
        Assert.Equal("detach", module.Invocations.Last().Identifier);
        dialog.Render(parameters => parameters.Add(component => component.Open, false));
        Assert.Single(module.Invocations["detach"]);
    }

    [Fact]
    public async Task RenderWhileTheFocusScriptStillLoads_WaitsForIt_ThenTheDialogTakesTheFocus()
    {
        // Blazor Server: the first render awaits the focus module while a second render already runs. That
        // second render has no module and must leave the focus alone instead of failing the circuit (the
        // Server catalog smoke test caught the dialog that no longer closed).
        var runtime = new ManualJSRuntime { HoldImports = true };
        Services.AddSingleton<IJSRuntime>(runtime);
        var dialog = RenderDialog(_ => { });

        dialog.Render(parameters => parameters.Add(component => component.Title, "Préférences"));
        Assert.Empty(runtime.Module.Calls);

        runtime.PendingImport.SetResult(runtime.Module);

        // The first render resumes on the renderer once the import is answered; no render follows it.
        for (var attempt = 0; attempt < 1000 && !runtime.Module.Calls.Contains("activateDialog"); attempt++)
        {
            await dialog.InvokeAsync(() => { });
            await Task.Delay(10, Xunit.TestContext.Current.CancellationToken);
        }

        Assert.Equal(["activateDialog"], runtime.Module.Calls);
    }

    [Fact]
    public void ModelessWindowWithoutCloseButton_HasNoSentinelAndNoCloseControl()
    {
        var dialog = RenderDialog(parameters => parameters.Add(component => component.Modal, false).Add(component => component.ShowClose, false));

        Assert.Empty(dialog.FindAll("[data-focus-sentinel]"));
        Assert.Empty(dialog.FindAll(".lyra-dialog__close"));
    }

    [Fact]
    public void Opening_OnALostCircuit_ThrowsNothing()
    {
        var runtime = new ManualJSRuntime { ImportFailure = new JSDisconnectedException("perdu") };
        Services.AddSingleton<IJSRuntime>(runtime);

        var dialog = RenderDialog(_ => { });

        Assert.Single(dialog.FindAll(".lyra-dialog"));
        Assert.Equal(1, runtime.Imports);
    }

    [Theory]
    [InlineData("activateDialog")]
    [InlineData("attach")]
    public void OpeningCall_OnALostCircuit_ThrowsNothing(string call)
    {
        var runtime = ManualJSRuntime.LosingTheCircuitOn(call);
        Services.AddSingleton<IJSRuntime>(runtime);

        var dialog = RenderDialog(parameters => parameters.Add(component => component.Draggable, true));

        Assert.Contains(call, runtime.Module.Calls);
        Assert.Single(dialog.FindAll(".lyra-dialog"));
    }

    [Fact]
    public async Task ClosingAndFocusSentinel_OnALostCircuit_ThrowNothing()
    {
        var runtime = ManualJSRuntime.LosingTheCircuitOn("focusBoundary", "restoreFocus");
        Services.AddSingleton<IJSRuntime>(runtime);
        var closed = false;
        IRenderedComponent<LyraDialog>? shown = null;
        var dialog = shown = RenderDialog(parameters => parameters.Add(component => component.OpenChanged, (bool open) =>
        {
            closed = !open;
            shown!.Render(changed => changed.Add(component => component.Open, open));
        }));

        await dialog.Find("[data-focus-sentinel]").FocusAsync(new Microsoft.AspNetCore.Components.Web.FocusEventArgs());
        await dialog.Find(".lyra-dialog__close").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        Assert.True(closed);
        Assert.Contains("focusBoundary", runtime.Module.Calls);
        Assert.Contains("restoreFocus", runtime.Module.Calls);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task CloseTheHostRefuses_GivesNoFocusBack_AndAModalKeepsIt(bool modal, int kept)
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        module.Mode = JSRuntimeMode.Loose;
        var asked = 0;
        var dialog = RenderDialog(parameters => parameters
            .Add(component => component.Modal, modal)
            .Add(component => component.OpenChanged, (bool _) => asked++));

        await dialog.Find(".lyra-dialog").KeyDownAsync(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Escape" });

        Assert.Equal(1, asked);
        Assert.Empty(module.Invocations["restoreFocus"]);
        Assert.Equal(kept, module.Invocations["keepFocus"].Count);

        dialog.Render(parameters => parameters.Add(component => component.Title, "Préférences"));
        Assert.Equal(kept, module.Invocations["keepFocus"].Count);

        dialog.Render(parameters => parameters.Add(component => component.Open, false));
        Assert.Single(module.Invocations["restoreFocus"]);
    }

    [Fact]
    public async Task Dispose_ReleasesBothScripts_EvenOnALostCircuit()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        Services.AddSingleton<IJSRuntime>(runtime);
        var dialog = RenderDialog(parameters => parameters.Add(component => component.Draggable, true));
        Assert.Contains("attach", runtime.Module.Calls);

        await dialog.Instance.DisposeAsync();

        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
        Assert.Contains("restoreFocus", runtime.Module.Calls);
        Assert.Contains("detach", runtime.Module.Calls);
    }
}
