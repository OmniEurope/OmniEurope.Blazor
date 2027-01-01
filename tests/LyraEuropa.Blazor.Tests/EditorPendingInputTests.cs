using System.Linq.Expressions;
using System.Text.Json;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What was typed since the last pause when an editor is removed: the script hands it over as it disposes the
/// editor, and it reaches the bound value of <see cref="LyraHtmlEditor"/> (both faces), <see cref="LyraCodeEditor"/>
/// and <see cref="LyraDiffViewer"/>, once, without breaking a parent removed too nor a lost circuit, and never another
/// record than the one it was typed in.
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

    /// <summary>The first warning or error the package logged; the tests that expect none never complete it.</summary>
    private readonly TaskCompletionSource<(LogLevel Level, string Message, Exception? Exception)> _logged = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public EditorPendingInputTests() => Services.AddSingleton<ILoggerProvider>(new PackageLog((level, message, exception) =>
    {
        if (level >= LogLevel.Warning)
        {
            _logged.TrySetResult((level, message, exception));
        }
    }));

    private Task<(LogLevel Level, string Message, Exception? Exception)> LoggedAsync() =>
        _logged.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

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

    /// <summary>
    /// Two renders import the script of the source face at once, and the editor is removed while the second copy is being
    /// released: nothing is asked of a script already released, which would end the page (<c>ObjectDisposedException</c>).
    /// </summary>
    [Fact]
    public async Task ASourceFaceRemovedWhileItReleasesASecondScript_AsksNothingOfTheFirst()
    {
        var import = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runtime = new ManualJSRuntime { ImportGates = { ["/lyraInterop.js"] = import } };
        runtime.Module.FirstDisposalGate = release;
        Services.AddSingleton<IJSRuntime>(runtime);
        var value = "<p>two</p>";
        var editor = Render<LyraHtmlEditor>(parameters => parameters
            .Bind(component => component.Value, value, changed => value = changed)
            .Add(component => component.Mode, LyraHtmlEditorMode.Source));
        editor.Render();

        import.SetResult();
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        await editor.InvokeAsync(async () => await ((IAsyncDisposable)editor.Instance).DisposeAsync());
        var before = runtime.Module.Calls.Count;
        release.SetResult();

        // Nothing tells that the render held by that release went on: it is given the time to.
        await Task.Delay(TimeSpan.FromMilliseconds(200), Xunit.TestContext.Current.CancellationToken);
        await editor.InvokeAsync(() => { });
        Assert.Equal(2, runtime.Module.Disposals);
        Assert.Equal(before, runtime.Module.Calls.Count);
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

        // Disposed here rather than by the host, so that the end of the disposal is a task to wait for.
        var disposal = host.InvokeAsync(() => editor.DisposeAsync().AsTask());
        await editor.HandleVisualInputAsync(Typed);
        var taken = host.Instance.Text;

        // Released before the assertion: a test that fails would wait for the disposal for ever.
        answer.SetResult();
        Assert.Equal(Typed, taken);
        await disposal.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        await editor.HandleVisualInputAsync("<p>too late</p>");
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

        var taken = host.Instance.Text;
        answer.SetResult();
        Assert.Equal(Typed, taken);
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
    public async Task TheLastTextTheSourceFaceRaised_IsTakenAtTheRemovalOnlyWhenItsEventWasLost()
    {
        var (runtime, host) = await RenderHostAsync(Editor.Source, Typed);
        await host.Find("textarea").InputAsync(Typed);
        Assert.Equal(1, host.Instance.Changes);

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Contains("takeHeldInput", runtime.Module.Calls);
        Assert.Equal(Typed, host.Instance.Text);
        Assert.Equal(1, host.Instance.Changes);
    }

    [Fact]
    public async Task CommitDom_InTheSourceFace_TakesTheTextStillHeld()
    {
        var (_, host) = await RenderHostAsync(Editor.Source, Typed);

        await host.FindComponent<LyraHtmlEditor>().Instance.CommitDomAsync();

        Assert.Equal(Typed, host.Instance.Text);
    }

    [Theory]
    [InlineData(Editor.Code, "takePending")]
    [InlineData(Editor.Diff, "takePendingDiff")]
    public async Task CommitDom_InMonaco_TakesTheTextStillWaiting_Once(Editor kind, string call)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);
        Func<Task> commit = kind == Editor.Code
            ? host.FindComponent<LyraCodeEditor>().Instance.CommitDomAsync
            : host.FindComponent<LyraDiffViewer>().Instance.CommitDomAsync;

        await commit();
        Assert.Equal(0, host.Instance.Changes);

        runtime.Module.Answers[call] = JsonSerializer.SerializeToElement(Typed);
        await commit();

        Assert.Equal(Typed, host.Instance.Text);
        Assert.Equal(1, host.Instance.Changes);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task AHostCallbackThatThrowsAtTheRemoval_DoesNotEndThePage_AndEverythingIsReleased(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, Typed);
        await ToolbarReadyAsync(runtime, kind);
        host.Instance.Failure = new InvalidOperationException("the record is gone");

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));

        await host.Instance.Changed.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        await ReleasedAsync(runtime, kind);
        await AssertLoggedAsync(host.Instance.Failure);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    public async Task AFieldChangedHandlerThatThrowsAtTheRemoval_IsLogged_AndEverythingIsReleased(Editor kind)
    {
        var runtime = Script(kind, Typed);
        var record = new Record(1, "<p>first</p>");
        var form = new EditContext(record);
        var failure = new InvalidOperationException("the form is gone");
        form.OnFieldChanged += (_, _) => throw failure;
        var host = Render<RecordHost>(parameters => parameters
            .Add(component => component.Kind, kind)
            .Add(component => component.Form, form)
            .Add(component => component.Current, record));
        await Mounted(runtime, kind);
        await ToolbarReadyAsync(runtime, kind);

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));

        await AssertLoggedAsync(failure);
        await ReleasedAsync(runtime, kind);
        Assert.Equal(Typed, record.Text);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    private async Task AssertLoggedAsync(Exception failure)
    {
        var (level, message, exception) = await LoggedAsync();
        Assert.Equal(LogLevel.Error, level);
        Assert.Same(failure, exception);
        Assert.DoesNotContain("last words", message, StringComparison.Ordinal);
    }

    /// <summary>The toolbar of the HTML editor asked for its tooltips, so that its release has something to give back.</summary>
    private static Task ToolbarReadyAsync(ManualJSRuntime runtime, Editor kind) => kind is Editor.Visual or Editor.Source
        ? runtime.Module.Called("installPackageTooltips").WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken)
        : Task.CompletedTask;

    /// <summary>The script is released and, for the HTML editor, the toolbar too, which comes after the faces.</summary>
    private static async Task ReleasedAsync(ManualJSRuntime runtime, Editor kind)
    {
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        if (kind is Editor.Visual or Editor.Source)
        {
            await runtime.Module.Called("uninstallPackageTooltips").WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        }
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    public async Task AFieldThatNamesAnotherRecordByThen_DoesNotReceiveTheText(Editor kind)
    {
        var runtime = Script(kind, Typed);
        var first = new Record(1, "<p>first</p>");
        var second = new Record(2, "<p>second</p>");
        var host = Render<RecordHost>(parameters => parameters.Add(component => component.Kind, kind).Add(component => component.Current, first));
        await Mounted(runtime, kind);

        host.Render(parameters => parameters.Add(component => component.Current, second));

        var (level, message, _) = await LoggedAsync();
        Assert.Equal(LogLevel.Warning, level);
        Assert.Contains(nameof(Record.Text), message, StringComparison.Ordinal);
        Assert.DoesNotContain("last words", message, StringComparison.Ordinal);
        Assert.Equal("<p>second</p>", second.Text);
        Assert.Equal("<p>first</p>", first.Text);
        Assert.Equal(0, host.Instance.Changes);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    public async Task AFieldThatNamesNoRecordByThen_DropsTheText_AndThePageGoesOn(Editor kind)
    {
        var runtime = Script(kind, Typed);
        var record = new Record(1, "<p>first</p>");
        var host = Render<RecordHost>(parameters => parameters.Add(component => component.Kind, kind).Add(component => component.Current, record));
        await Mounted(runtime, kind);

        host.Render(parameters => parameters.Add(component => component.Current, null));

        Assert.Equal(LogLevel.Warning, (await LoggedAsync()).Level);
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.Equal("<p>first</p>", record.Text);
        Assert.Equal(0, host.Instance.Changes);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Source)]
    [InlineData(Editor.Code)]
    public async Task AFieldThatStillNamesItsRecord_ReceivesTheText_Once(Editor kind)
    {
        var runtime = Script(kind, Typed);
        var record = new Record(1, "<p>first</p>");
        var host = Render<RecordHost>(parameters => parameters.Add(component => component.Kind, kind).Add(component => component.Current, record));
        await Mounted(runtime, kind);

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));

        await host.Instance.Changed.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(Typed, record.Text);
        Assert.Equal(1, host.Instance.Changes);
        Assert.False(_logged.Task.IsCompleted);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Code)]
    public async Task AnImmutableRecordReplacedByTheCallback_ReceivesTheTextOnItsWay_ThenThePendingOne(Editor kind)
    {
        var runtime = Script(kind, Typed);
        var host = Render<RecordHost>(parameters => parameters
            .Add(component => component.Kind, kind)
            .Add(component => component.Immutable, true)
            .Add(component => component.Current, new Record(1, "<p>first</p>")));
        await Mounted(runtime, kind);
        Func<string, Task> report = kind == Editor.Code
            ? host.FindComponent<LyraCodeEditor>().Instance.CreateInteropBridge().OnCodeChanged
            : host.FindComponent<LyraHtmlEditor>().Instance.HandleVisualInputAsync;
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Module.Gates["dispose"] = answer;

        host.Render(parameters => parameters.Add(component => component.ShowEditor, false));
        await report("<p>last</p>");
        Assert.Equal("<p>last</p>", host.Instance.Edited!.Text);
        answer.SetResult();
        await runtime.Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(Typed, host.Instance.Edited!.Text);
        Assert.False(_logged.Task.IsCompleted);
    }

    [Theory]
    [InlineData(Editor.Code)]
    [InlineData(Editor.Diff)]
    public async Task ALockSetWhileAnotherOptionIsApplied_StillTakesTheTextTypedBeforeIt(Editor kind)
    {
        var (runtime, host) = await RenderHostAsync(kind, pending: null);
        var bridge = runtime.Module.ArgumentsOf(kind == Editor.Code ? "mount" : "mountDiff")[1];
        Func<string, Task> report = kind == Editor.Code
            ? ((DotNetObjectReference<CodeEditorInteropBridge>)bridge!).Value.OnCodeChanged
            : ((DotNetObjectReference<DiffViewerInteropBridge>)bridge!).Value.OnModifiedChanged;
        var option = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Module.Gates[LockCall(kind)] = option;
        host.Render(parameters => parameters.Add(component => component.Language, "sql"));
        await runtime.Module.Called(LockCall(kind)).WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        var locking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Module.Gates[LockCall(kind)] = locking;
        host.Render(parameters => parameters.Add(component => component.Locked, true));

        option.SetResult();

        // The answer to the option reaches the editor on its own dispatcher, at some point of this loop: every report is
        // taken before it and after it, since the lock has not been answered.
        for (var attempt = 1; attempt <= 30; attempt++)
        {
            await report($"word {attempt}");
            Assert.Equal(attempt, host.Instance.Changes);
            await Task.Delay(10, Xunit.TestContext.Current.CancellationToken);
        }

        locking.SetResult();
    }

    private sealed class PackageLog(Action<LogLevel, string, Exception?> record) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) =>
            new CallbackLogger(categoryName.StartsWith("LyraEuropa.", StringComparison.Ordinal) ? record : (_, _, _) => { });

        public void Dispose()
        {
        }
    }

    private sealed record Record(int Id, string Text)
    {
        public string Text { get; set; } = Text;
    }

    /// <summary>A page whose editor is bound to a field of the current record, one editor per record (<c>@key</c>).</summary>
    private sealed class RecordHost : ComponentBase
    {
        [Parameter]
        public Editor Kind { get; set; }

        [Parameter]
        public Record? Current { get; set; }

        [Parameter]
        public bool ShowEditor { get; set; } = true;

        /// <summary>Whether the callback replaces the record instead of writing in it.</summary>
        [Parameter]
        public bool Immutable { get; set; }

        /// <summary>The edit context of the form around the editor, if any.</summary>
        [Parameter]
        public EditContext? Form { get; set; }

        public Record? Edited { get; private set; }

        public int Changes { get; private set; }

        public TaskCompletionSource Changed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override void OnParametersSet() => Edited = Current;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (Form is null)
            {
                BuildEditor(builder);
                return;
            }

            builder.OpenComponent<CascadingValue<EditContext>>(0);
            builder.AddAttribute(1, nameof(CascadingValue<EditContext>.Value), Form);
            builder.AddAttribute(2, nameof(CascadingValue<EditContext>.ChildContent), (RenderFragment)BuildEditor);
            builder.CloseComponent();
        }

        private void BuildEditor(RenderTreeBuilder builder)
        {
            if (!ShowEditor || Edited is null)
            {
                return;
            }

            if (Kind == Editor.Code)
            {
                builder.OpenComponent<LyraCodeEditor>(0);
            }
            else
            {
                builder.OpenComponent<LyraHtmlEditor>(1);
                builder.AddAttribute(2, nameof(LyraHtmlEditor.Mode), Kind == Editor.Source ? LyraHtmlEditorMode.Source : LyraHtmlEditorMode.Visual);
            }

            builder.SetKey(Edited.Id);
            builder.AddAttribute(3, "Value", Edited.Text);
            builder.AddAttribute(4, "ValueChanged", EventCallback.Factory.Create<string>(this, value =>
            {
                Changes++;
                if (Immutable)
                {
                    Edited = Edited! with { Text = value };
                }
                else
                {
                    Edited!.Text = value;
                }

                Changed.TrySetResult();
            }));
            builder.AddAttribute(5, "ValueExpression", (Expression<Func<string>>)(() => Edited!.Text));
            builder.CloseComponent();
        }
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

    /// <summary>A page that edits one record; what only a member of the page is bound to is in <see cref="EditorLateTextRecordTests"/>.</summary>
    private sealed class EditorHost : ComponentBase
    {
        private readonly Record _record = new(1, "<p>first</p>");

        [Parameter]
        public Editor Kind { get; set; }

        [Parameter]
        public bool ShowEditor { get; set; } = true;

        [Parameter]
        public bool Locked { get; set; }

        [Parameter]
        public LyraCodeEditorEngine Engine { get; set; }

        [Parameter]
        public string? Language { get; set; }

        /// <summary>What the callback throws instead of taking the text, as one that writes in a record set to null does.</summary>
        public Exception? Failure { get; set; }

        public string Text => _record.Text;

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
                if (Failure is not null)
                {
                    Changed.TrySetResult();
                    throw Failure;
                }

                Changes++;
                _record.Text = value;
                Changed.TrySetResult();
            });
            if (Kind == Editor.Diff)
            {
                builder.OpenComponent<LyraDiffViewer>(2);
                builder.AddAttribute(3, nameof(LyraDiffViewer.Modified), Text);
                builder.AddAttribute(4, nameof(LyraDiffViewer.ModifiedChanged), changed);
                builder.AddAttribute(17, "ModifiedExpression", (Expression<Func<string>>)(() => _record.Text));
                builder.AddAttribute(5, nameof(LyraDiffViewer.ReadOnly), Locked);
                builder.AddAttribute(6, nameof(LyraDiffViewer.Engine), Engine);
                builder.AddAttribute(15, nameof(LyraDiffViewer.Language), Language);
                builder.CloseComponent();
                return;
            }

            if (Kind == Editor.Code)
            {
                builder.OpenComponent<LyraCodeEditor>(7);
                builder.AddAttribute(8, nameof(LyraCodeEditor.Engine), Engine);
                builder.AddAttribute(16, nameof(LyraCodeEditor.Language), Language);
            }
            else
            {
                builder.OpenComponent<LyraHtmlEditor>(9);
                builder.AddAttribute(10, nameof(LyraHtmlEditor.Mode), Kind == Editor.Source ? LyraHtmlEditorMode.Source : LyraHtmlEditorMode.Visual);
            }

            builder.AddAttribute(11, "Value", Text);
            builder.AddAttribute(12, "ValueChanged", changed);
            builder.AddAttribute(13, "ValueExpression", (Expression<Func<string>>)(() => _record.Text));
            builder.AddAttribute(14, "ReadOnly", Locked);
            builder.CloseComponent();
        }
    }
}
