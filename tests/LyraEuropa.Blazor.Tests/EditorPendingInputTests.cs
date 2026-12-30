using System.Linq.Expressions;
using System.Text.Json;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What was typed since the last pause when an editor is removed: the script hands it over as it disposes the
/// editor, and it reaches the bound value of <see cref="LyraHtmlEditor"/> (both faces), <see cref="LyraCodeEditor"/>
/// and <see cref="LyraDiffViewer"/>, once, without breaking a parent removed too nor a lost circuit.
/// </summary>
public sealed class EditorPendingInputTests : LyraBunitContext
{
    public enum Editor
    {
        Visual,
        Source,
        Code,
        Diff
    }

    private const string Typed = "<p>last words</p>";

    private static string ReleaseCall(Editor kind) => kind switch
    {
        Editor.Source => "takeHeldInput",
        Editor.Diff => "disposeDiff",
        _ => "dispose"
    };

    /// <summary>The call that ends a lock: the script gives what was typed before it, or sent it ahead of the answer.</summary>
    private static string LockCall(Editor kind) => kind switch
    {
        Editor.Visual => "read",
        Editor.Source => "takeHeldInput",
        Editor.Code => "configure",
        _ => "configureDiff"
    };

    /// <summary>A script that holds <paramref name="pending"/> for the editor when it is removed.</summary>
    private ManualJSRuntime Script(Editor kind, string? pending)
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.Answers["load"] = true;
        runtime.Module.Answers["mount"] = kind == Editor.Code ? true : null;
        runtime.Module.Answers["mountDiff"] = true;
        if (pending is not null)
        {
            runtime.Module.Answers[ReleaseCall(kind)] = kind is Editor.Code or Editor.Diff ? JsonSerializer.SerializeToElement(pending) : pending;
        }

        Services.AddSingleton<IJSRuntime>(runtime);
        return runtime;
    }

    private static Task Mounted(ManualJSRuntime runtime, Editor kind) => runtime.Module.Called(kind switch
    {
        Editor.Source => "holdInputBursts",
        Editor.Diff => "mountDiff",
        _ => "mount"
    }).WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

    private async Task<(ManualJSRuntime Runtime, IRenderedComponent<EditorHost> Host)> RenderHostAsync(Editor kind, string? pending)
    {
        var runtime = Script(kind, pending);
        var host = Render<EditorHost>(parameters => parameters.Add(component => component.Kind, kind));
        await Mounted(runtime, kind);
        return (runtime, host);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task AnEditorRemovedBeforeThePause_HandsItsTextToTheBoundValue_Once(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, Typed);

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));

        host.WaitForAssertion(() => Assert.Equal(Typed, host.Find("output").TextContent));
        Assert.Equal(1, host.Instance.Changes);
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task AnEditorRemovedWithNothingPending_RaisesNothing(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Contains(ReleaseCall(kind), runtime.Module.Calls);
        Assert.Equal(0, host.Instance.Changes);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task ALockedEditorRemoved_RaisesNothing(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);
        host.Render(parameters => parameters.Add(component => component.Locked, true));
        await runtime.Module.Called(LockCall(kind)).WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        // The lock is complete: a script that still reports a text is not the reader typing.
        runtime.Module.Answers[ReleaseCall(kind)] = kind is Editor.Code or Editor.Diff ? JsonSerializer.SerializeToElement(Typed) : Typed;

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(0, host.Instance.Changes);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task AnEditorRemovedWithItsParent_StillHandsItsText_WhenThePageAnswersLate(Editor kind)
    {
        var runtime = Script(kind, Typed);
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var outer = Render<OuterHost>(parameters => parameters.Add(component => component.Kind, kind));
        await Mounted(runtime, kind);
        var parent = outer.FindComponent<EditorHost>().Instance;
        runtime.Module.Gates[ReleaseCall(kind)] = answer;

        outer.Render(parameters => parameters.Add(component => component.ShowHost, false));
        Assert.Equal(0, parent.Changes);
        answer.SetResult();
        await parent.Changed.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(Typed, parent.Text);
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task ALostCircuit_RaisesNothing_AndIsNoError(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);
        runtime.Module.CallFailures[ReleaseCall(kind)] = new JSDisconnectedException("perdu");

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(0, host.Instance.Changes);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    public async Task TextTypedBeforeALock_IsTakenInByTheLock_Once(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);
        runtime.Module.Answers[LockCall(kind)] = Typed;

        host.Render(parameters => parameters.Add(component => component.Locked, true));

        host.WaitForAssertion(() => Assert.Equal(Typed, host.Find("output").TextContent));
        Assert.Equal(1, host.Instance.Changes);
        runtime.Module.Answers[LockCall(kind)] = "<p>later</p>";
        await host.FindComponent<LyraHtmlEditor>().Instance.CommitDomAsync();
        Assert.Equal(Typed, host.Instance.Text);
    }

    [Fact]
    public async Task ACodeEditorBeingLocked_TakesTheTextOnItsWay_ThenNothingMore()
    {
        var (runtime, host) = await RenderHostAsync(Editor.Code, pending: null);
        var bridge = host.FindComponent<LyraCodeEditor>().Instance.CreateInteropBridge();
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Module.Gates["configure"] = answer;

        host.Render(parameters => parameters.Add(component => component.Locked, true));
        await bridge.OnCodeChanged(Typed);
        Assert.Equal(Typed, host.Instance.Text);

        answer.SetResult();
        // The answer reaches the editor on its own dispatcher: a report is refused from then on.
        var refused = false;
        for (var attempt = 0; attempt < 500 && !refused; attempt++)
        {
            var changes = host.Instance.Changes;
            await bridge.OnCodeChanged($"later {attempt}");
            refused = changes == host.Instance.Changes;
            await Task.Delay(10, Xunit.TestContext.Current.CancellationToken);
        }

        Assert.True(refused);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    public async Task CommitDom_WhileTheEditorIsBeingLocked_StillTakesTheText(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);
        var editor = host.FindComponent<LyraHtmlEditor>().Instance;
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Module.Answers[LockCall(kind)] = Typed;
        runtime.Module.Gates[LockCall(kind)] = answer;
        host.Render(parameters => parameters.Add(component => component.Locked, true));

        var flush = editor.CommitDomAsync();
        answer.SetResult();
        await flush;

        Assert.Equal(Typed, host.Instance.Text);
        Assert.Equal(1, host.Instance.Changes);
    }

    [Fact]
    public async Task TheVisualFace_TextAlreadyOnItsWayWhenTheEditorIsRemoved_IsTaken_AndNothingAfterTheRelease()
    {
        var (runtime, host) = await RenderHostAsync(Editor.Visual, pending: null);
        var editor = host.FindComponent<LyraHtmlEditor>().Instance;
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Module.Gates["dispose"] = answer;

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await editor.HandleVisualInputAsync(Typed);
        Assert.Equal(Typed, host.Instance.Text);

        answer.SetResult();
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        host.WaitForState(() => editor.HandleVisualInputAsync("<p>too late</p>").IsCompletedSuccessfully);
        Assert.Equal(Typed, host.Instance.Text);
    }

    [Fact]
    public async Task TheCodeEditor_TextAlreadyOnItsWayWhenTheEditorIsRemoved_IsTaken()
    {
        var (runtime, host) = await RenderHostAsync(Editor.Code, pending: null);
        var bridge = host.FindComponent<LyraCodeEditor>().Instance.CreateInteropBridge();
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Module.Gates["dispose"] = answer;

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await bridge.OnCodeChanged(Typed);

        Assert.Equal(Typed, host.Instance.Text);
        answer.SetResult();
    }

    [Fact]
    public async Task TheTextHandedOver_IsSanitised()
    {
        var (_, host) = await RenderHostAsync(Editor.Visual, "<p>words</p><script>alert(1)</script>");

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));

        host.WaitForAssertion(() => Assert.Equal("<p>words</p>", host.Instance.Text));
    }

    [Theory]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task AModuleOfTheHostThatReturnsSomethingElse_IsIgnored(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);
        runtime.Module.Answers[ReleaseCall(kind)] = JsonSerializer.SerializeToElement(true);

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(0, host.Instance.Changes);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    [Theory]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task AnEngineSwitchedToPlainText_KeepsWhatWasTypedInMonaco(Editor kind)
    {
        var (_, host) = await RenderHostAsync(kind, Typed);

        host.Render(parameters => parameters.Add(component => component.Engine, LyraCodeEditorEngine.PlainText));

        host.WaitForAssertion(() => Assert.Equal(Typed, host.Instance.Text));
        Assert.Equal(1, host.Instance.Changes);
    }

    [Fact]
    public async Task TheVisualFace_LeftForTheSource_KeepsWhatWasTypedSinceItWasRead()
    {
        var (_, host) = await RenderHostAsync(Editor.Visual, Typed);

        host.Render(parameters => parameters.Add(component => component.Kind, Editor.Source));

        host.WaitForAssertion(() => Assert.Equal(Typed, host.Instance.Text));
    }

    [Fact]
    public async Task CommitDom_InTheSourceFace_TakesTheTextStillHeld()
    {
        var (_, host) = await RenderHostAsync(Editor.Source, Typed);

        await host.FindComponent<LyraHtmlEditor>().Instance.CommitDomAsync();

        Assert.Equal(Typed, host.Instance.Text);
    }

    private sealed class OuterHost : ComponentBase
    {
        [Parameter]
        public Editor Kind { get; set; }

        [Parameter]
        public bool ShowHost { get; set; } = true;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (ShowHost)
            {
                builder.OpenComponent<EditorHost>(0);
                builder.AddAttribute(1, nameof(EditorHost.Kind), Kind);
                builder.CloseComponent();
            }
        }
    }

    private sealed class EditorHost : ComponentBase
    {
        [Parameter]
        public Editor Kind { get; set; }

        [Parameter]
        public bool ShowEditor { get; set; } = true;

        [Parameter]
        public bool Locked { get; set; }

        [Parameter]
        public LyraCodeEditorEngine Engine { get; set; }

        public string Text { get; private set; } = "<p>first</p>";

        public int Changes { get; private set; }

        public TaskCompletionSource Changed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "output");
            builder.AddContent(1, Text);
            builder.CloseElement();
            if (!ShowEditor)
            {
                return;
            }

            var changed = EventCallback.Factory.Create<string>(this, value =>
            {
                Changes++;
                Text = value;
                Changed.TrySetResult();
            });
            if (Kind == Editor.Diff)
            {
                builder.OpenComponent<LyraDiffViewer>(2);
                builder.AddAttribute(3, nameof(LyraDiffViewer.Modified), Text);
                builder.AddAttribute(4, nameof(LyraDiffViewer.ModifiedChanged), changed);
                builder.AddAttribute(5, nameof(LyraDiffViewer.ReadOnly), Locked);
                builder.AddAttribute(6, nameof(LyraDiffViewer.Engine), Engine);
                builder.CloseComponent();
                return;
            }

            if (Kind == Editor.Code)
            {
                builder.OpenComponent<LyraCodeEditor>(7);
                builder.AddAttribute(8, nameof(LyraCodeEditor.Engine), Engine);
            }
            else
            {
                builder.OpenComponent<LyraHtmlEditor>(9);
                builder.AddAttribute(10, nameof(LyraHtmlEditor.Mode), Kind == Editor.Source ? LyraHtmlEditorMode.Source : LyraHtmlEditorMode.Visual);
            }

            builder.AddAttribute(11, "Value", Text);
            builder.AddAttribute(12, "ValueChanged", changed);
            builder.AddAttribute(13, "ValueExpression", (Expression<Func<string>>)(() => Text));
            builder.AddAttribute(14, "ReadOnly", Locked);
            builder.CloseComponent();
        }
    }
}
