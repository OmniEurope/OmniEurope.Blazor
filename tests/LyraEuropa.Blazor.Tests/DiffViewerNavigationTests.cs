using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The change navigation of <see cref="LyraDiffViewer"/> (the two public methods and the ShowNavigation bar) and
/// its FillAvailableHeight option. The .NET side only: that Monaco's <c>goToDiff</c> moves the editor, and that the
/// box follows its parent, is a browser matter.
/// </summary>
public sealed class DiffViewerNavigationTests : LyraBunitContext
{
    private const string ModulePath = LyraModules.CodeEditor;

    private BunitJSModuleInterop SetupMonaco()
    {
        var module = JSInterop.SetupMonacoLoad(loaded: true);
        module.Setup<bool>("mountDiff", _ => true).SetResult(true);
        module.SetupVoid("goToDiff", _ => true).SetVoidResult();
        module.Setup<System.Text.Json.JsonElement>("disposeDiff", _ => true).SetResult(default);
        return module;
    }

    [Fact]
    public async Task GoToNextAndPrevious_OnAMountedEditor_CallTheScriptWithTheHostAndTheDirection()
    {
        var module = SetupMonaco();
        var viewer = this.RenderMountedDiff(module);
        var host = module.Invocations["mountDiff"][0].Arguments[0];

        await viewer.InvokeAsync(viewer.Instance.GoToNextChangeAsync);
        await viewer.InvokeAsync(viewer.Instance.GoToPreviousChangeAsync);

        var calls = module.Invocations["goToDiff"];
        Assert.Equal(["next", "previous"], calls.Select(call => call.Arguments[1]));
        Assert.All(calls, call => Assert.Equal(host, call.Arguments[0]));
    }

    [Fact]
    public async Task GoToNextAndPrevious_WhileMonacoLoads_DoNothing()
    {
        var module = JSInterop.SetupMonacoLoad(loaded: null);
        var viewer = this.RenderDiffOf("a");

        await viewer.InvokeAsync(viewer.Instance.GoToNextChangeAsync);
        await viewer.InvokeAsync(viewer.Instance.GoToPreviousChangeAsync);

        Assert.Contains("lyra-diff-viewer--loading", viewer.Find(".lyra-diff-viewer").ClassList);
        Assert.Empty(module.Invocations["goToDiff"]);
    }

    [Fact]
    public async Task GoToNextAndPrevious_WithThePlainTextEngine_DoNothing_AndLoadNoScript()
    {
        var viewer = Render<LyraDiffViewer>(parameters => parameters.Add(component => component.Engine, LyraCodeEditorEngine.PlainText));

        await viewer.InvokeAsync(viewer.Instance.GoToNextChangeAsync);
        await viewer.InvokeAsync(viewer.Instance.GoToPreviousChangeAsync);

        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public async Task GoToNextAndPrevious_WhenMonacoFailedToLoad_DoNothing()
    {
        var module = JSInterop.SetupMonacoLoad(loaded: false);
        var viewer = this.RenderDiffOf("a");
        viewer.WaitForAssertion(() => Assert.Contains("lyra-diff-viewer--failed", viewer.Find(".lyra-diff-viewer").ClassList));

        await viewer.InvokeAsync(viewer.Instance.GoToNextChangeAsync);

        Assert.Empty(module.Invocations["goToDiff"]);
    }

    [Fact]
    public async Task GoToNextAndPrevious_AfterTheViewerIsDisposed_DoNothing()
    {
        var module = SetupMonaco();
        var viewer = this.RenderMountedDiff(module);
        await viewer.Instance.DisposeAsync();

        await viewer.Instance.GoToNextChangeAsync();
        await viewer.Instance.GoToPreviousChangeAsync();

        Assert.Empty(module.Invocations["goToDiff"]);
    }

    [Fact]
    public async Task GoToNext_OnALostCircuit_IsQuiet()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.Answers["load"] = true;
        runtime.Module.Answers["mountDiff"] = true;
        runtime.Module.CallFailures["goToDiff"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);
        var viewer = this.RenderDiffOf("a");
        viewer.WaitForAssertion(() => Assert.Contains("mountDiff", runtime.Module.Calls));

        await viewer.InvokeAsync(viewer.Instance.GoToNextChangeAsync);

        Assert.Contains("goToDiff", runtime.Module.Calls);
    }

    [Fact]
    public void ShowNavigation_IsOffByDefault_AndDrawsNoBar()
    {
        var viewer = Render<LyraDiffViewer>(parameters => parameters.Add(component => component.Engine, LyraCodeEditorEngine.PlainText));

        Assert.False(viewer.Instance.ShowNavigation);
        Assert.Empty(viewer.FindAll(".lyra-diff-viewer__bar"));
        Assert.Empty(viewer.FindAll("button"));
    }

    [Fact]
    public void ShowNavigation_DrawsTwoIconOnlyButtons_NamedAndTitled_BeforeTheComparison()
    {
        var viewer = Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Engine, LyraCodeEditorEngine.PlainText)
            .Add(component => component.ShowNavigation, true));

        var bar = viewer.Find(".lyra-diff-viewer__bar");
        Assert.Contains("lyra-diff-viewer__bar", viewer.Find(".lyra-diff-viewer").FirstElementChild!.ClassList);
        var buttons = bar.QuerySelectorAll("button").ToList();
        Assert.Equal(["lyra-diff-viewer__previous", "lyra-diff-viewer__next"], buttons.Select(button => button.ClassList.First(name => name.StartsWith("lyra-diff-viewer__", StringComparison.Ordinal))));
        Assert.Equal(["Modification précédente", "Modification suivante"], buttons.Select(button => button.GetAttribute("aria-label")));
        Assert.Equal(["Modification précédente", "Modification suivante"], buttons.Select(button => button.GetAttribute("title")));
        Assert.All(buttons, button =>
        {
            Assert.Contains("lyra-button--icon", button.ClassList);
            Assert.Equal("button", button.GetAttribute("type"));
            Assert.Empty(button.TextContent.Trim());
            Assert.NotNull(button.QuerySelector("svg, .lyra-icon"));
        });
        Assert.DoesNotContain("style=", viewer.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ShowNavigation_ButtonsAreDisabledUntilMonacoIsMounted_ThenCallTheScript()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var load = module.Setup<bool>("load", _ => true);
        var mount = module.Setup<bool>("mountDiff", _ => true);
        module.SetupVoid("goToDiff", _ => true).SetVoidResult();
        var viewer = Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Original, "a")
            .Add(component => component.ShowNavigation, true));

        Assert.All(viewer.FindAll(".lyra-diff-viewer__bar button"), button => Assert.True(button.HasAttribute("disabled")));

        // The call is answered once it is made: a result set before it would leave a later call pending.
        await viewer.WaitForAssertionAsync(() => Assert.Single(module.Invocations["load"]));
        load.SetResult(true);
        // Yield the test worker while the renderer resumes the deliberately pending interop.
        await viewer.WaitForAssertionAsync(() => Assert.Single(module.Invocations["mountDiff"]));
        mount.SetResult(true);
        await viewer.WaitForAssertionAsync(() => Assert.All(viewer.FindAll(".lyra-diff-viewer__bar button"), button => Assert.False(button.HasAttribute("disabled"))));

        await viewer.Find(".lyra-diff-viewer__next").ClickAsync();
        await viewer.Find(".lyra-diff-viewer__previous").ClickAsync();

        await viewer.WaitForAssertionAsync(() => Assert.Equal(["next", "previous"], module.Invocations["goToDiff"].Select(call => call.Arguments[1])));
    }

    [Fact]
    public void ShowNavigation_WithThePlainTextEngine_KeepsTheButtonsDisabled()
    {
        var viewer = Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Engine, LyraCodeEditorEngine.PlainText)
            .Add(component => component.ShowNavigation, true));

        Assert.All(viewer.FindAll(".lyra-diff-viewer__bar button"), button => Assert.True(button.HasAttribute("disabled")));
        Assert.Empty(JSInterop.Invocations);
    }

    [Fact]
    public void ShowNavigation_ButtonsFollowTheEngine_WhenItIsSwitchedToPlainText()
    {
        var module = SetupMonaco();
        var viewer = Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Original, "a")
            .Add(component => component.ShowNavigation, true));
        viewer.WaitForAssertion(() => Assert.All(viewer.FindAll(".lyra-diff-viewer__bar button"), button => Assert.False(button.HasAttribute("disabled"))));

        viewer.Render(parameters => parameters.Add(component => component.Engine, LyraCodeEditorEngine.PlainText));

        Assert.All(viewer.FindAll(".lyra-diff-viewer__bar button"), button => Assert.True(button.HasAttribute("disabled")));
        Assert.Single(module.Invocations["disposeDiff"]);
    }

    [Fact]
    public void FillAvailableHeight_IsOffByDefault_AndAddsTheFillClassWhenOn()
    {
        var plain = Render<LyraDiffViewer>(parameters => parameters.Add(component => component.Engine, LyraCodeEditorEngine.PlainText));
        var filling = Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Engine, LyraCodeEditorEngine.PlainText)
            .Add(component => component.FillAvailableHeight, true));

        Assert.False(plain.Instance.FillAvailableHeight);
        Assert.DoesNotContain("lyra-diff-viewer--fill", plain.Find(".lyra-diff-viewer").ClassList);
        Assert.Contains("lyra-diff-viewer--fill", filling.Find(".lyra-diff-viewer").ClassList);
        Assert.Equal(2, filling.FindAll("section.lyra-diff-viewer__pane").Count);
        Assert.DoesNotContain("style=", filling.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FillAvailableHeight_KeepsHeightAsTheMinimum_SetThroughTheScript()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var viewer = Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Engine, LyraCodeEditorEngine.PlainText)
            .Add(component => component.FillAvailableHeight, true)
            .Add(component => component.Height, "12rem"));

        var height = Assert.Single(module.Invocations["setHeight"]);
        Assert.Equal("12rem", height.Arguments[1]);
        Assert.Contains("lyra-diff-viewer--fill", viewer.Find(".lyra-diff-viewer").ClassList);
        Assert.DoesNotContain("style=", viewer.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FillAvailableHeight_StillRefusesAnInvalidHeight()
    {
        Assert.Throws<ArgumentException>(() => Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Engine, LyraCodeEditorEngine.PlainText)
            .Add(component => component.FillAvailableHeight, true)
            .Add(component => component.Height, "calc(1px)")));
    }

    [Fact]
    public void FillAvailableHeight_WithMonaco_MountsTheSameWay_AndKeepsTheBarOnTop()
    {
        var module = SetupMonaco();
        var viewer = Render<LyraDiffViewer>(parameters => parameters
            .Add(component => component.Original, "a")
            .Add(component => component.FillAvailableHeight, true)
            .Add(component => component.ShowNavigation, true));

        viewer.WaitForAssertion(() => Assert.Single(module.Invocations["mountDiff"]));
        var children = viewer.Find(".lyra-diff-viewer").Children.Select(child => child.ClassList.First()).ToList();
        Assert.Equal(["lyra-diff-viewer__bar", "lyra-diff-viewer__host"], children);
    }
}
