using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Text.Json;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Which record the text typed just before the removal of an editor may be written to, by the way the page bound it: a
/// page edits its record 2, the reader types, and the page shows its record 1 before the text reached .NET. Losing that
/// text is accepted, writing it in the record 1 is not. The same pages are driven by typed keys in a real browser by
/// <c>eng/Test-LateTextProbe.mjs</c>.
/// </summary>
public sealed class EditorLateTextRecordTests : LyraBunitContext
{
    public enum Editor
    {
        Visual,
        Source,
        Code,
        Diff,
        Mail
    }

    public enum Binding
    {
        /// <summary>A member of the page, loaded from the record shown and saved in it on each change.</summary>
        PageField,

        /// <summary><c>current.Text</c>: the member of whatever record the page shows.</summary>
        Current,

        /// <summary><c>var edited = current;</c> then <c>edited.Text</c>.</summary>
        Edited,

        /// <summary>One form model for every record, loaded again each time.</summary>
        ReusedForm,

        /// <summary>The callback alone, for the components that do not ask for the expression.</summary>
        CallbackOnly,

        /// <summary>A member of an immutable record, replaced by a copy on each change and each render.</summary>
        Immutable,

        /// <summary>
        /// A member of a structure of the page: another object each time it is read. The fields of Blazor refuse one in their
        /// expression, so theirs names a copy made at each reading.
        /// </summary>
        Structure
    }

    public enum FailingHandler
    {
        WithoutParameter,

        /// <summary>As <c>@bind-Value</c> writes it.</summary>
        TakesTheValue,

        /// <summary>A save that fails later.</summary>
        Asynchronous
    }

    private const string Typed = "<p>two last words</p>";

    private readonly List<(LogLevel Level, string Message, Exception? Exception)> _log = [];
    private readonly ConcurrentQueue<string> _aboveDebug = new();
    private readonly TaskCompletionSource _logged = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ManualJSRuntime _runtime = new();

    public EditorLateTextRecordTests()
    {
        Services.AddSingleton<ILoggerProvider>(new PackageLog((level, message, exception) =>
        {
            if (level > LogLevel.Debug)
            {
                _aboveDebug.Enqueue(message);
            }

            if (level < LogLevel.Warning)
            {
                return;
            }

            lock (_log)
            {
                _log.Add((level, message, exception));
            }

            _logged.TrySetResult();
        }));
        Services.AddSingleton<IJSRuntime>(_runtime);
    }

    public static TheoryData<Editor> Editors => [Editor.Visual, Editor.Source, Editor.Code, Editor.Diff, Editor.Mail];

    public static TheoryData<Editor, string, bool> RecordChanges
    {
        get
        {
            var data = new TheoryData<Editor, string, bool>();
            foreach (var kind in Enum.GetValues<Editor>())
            {
                foreach (var text in new[] { "<p>one</p>", "<p>two</p>", "" })
                {
                    data.Add(kind, text, true);
                    data.Add(kind, text, false);
                }
            }

            return data;
        }
    }

    public static TheoryData<Editor, string> SharedTexts
    {
        get
        {
            var data = new TheoryData<Editor, string>();
            foreach (var kind in Enum.GetValues<Editor>())
            {
                data.Add(kind, "<p>two</p>");
                data.Add(kind, "");
            }

            return data;
        }
    }

    private static string ReleaseCall(Editor kind) => kind switch
    {
        Editor.Source => "takeHeldInput",
        Editor.Diff => "disposeDiff",
        _ => "dispose"
    };

    /// <summary>The page on its record 2, whose editor still holds <see cref="Typed"/> in its script.</summary>
    private async Task<IRenderedComponent<RecordPage>> OpenAsync(Editor kind, Binding binding, params Entry[] records)
    {
        _runtime.Module.Answers["load"] = true;
        _runtime.Module.Answers["mount"] = kind == Editor.Code ? true : null;
        _runtime.Module.Answers["mountDiff"] = true;
        _runtime.Module.Answers["attachTokens"] = 0;
        _runtime.Module.Answers[ReleaseCall(kind)] = kind is Editor.Code or Editor.Diff ? JsonSerializer.SerializeToElement(Typed) : Typed;
        var page = Render<RecordPage>(parameters => parameters
            .Add(component => component.Kind, kind)
            .Add(component => component.Bound, binding)
            .Add(component => component.Records, records)
            .Add(component => component.Id, 2));
        await InTimeAsync(_runtime.Module.Called(kind switch
        {
            Editor.Source => "holdInputBursts",
            Editor.Diff => "mountDiff",
            _ => "mount"
        }));
        return page;
    }

    private static Task InTimeAsync(Task task) => task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);

    private static void ShowRecordOne(IRenderedComponent<RecordPage> page) => page.Render(parameters => parameters.Add(component => component.Id, 1));

    /// <summary>One warning, that never carries what was typed, and no text raised to the page.</summary>
    private async Task AssertDroppedAsync(IRenderedComponent<RecordPage> page)
    {
        await Task.WhenAny(_logged.Task, page.Instance.Changed.Task).WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
        Assert.Equal(0, page.Instance.Changes);
        var (level, message, _) = Assert.Single(_log);
        Assert.Equal(LogLevel.Warning, level);
        Assert.Contains("dropped", message, StringComparison.Ordinal);
        Assert.DoesNotContain("last words", message, StringComparison.Ordinal);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    [Theory]
    [MemberData(nameof(RecordChanges))]
    public async Task AMemberOfThePage_NeverWritesTheTextInTheRecordShownNext(Editor kind, string firstText, bool editorOnTheNext)
    {
        var (first, second) = (new Entry(1, firstText), new Entry(2, firstText.Length == 0 ? "" : "<p>two</p>"));
        var before = second.Text;
        var page = await OpenAsync(kind, Binding.PageField, first, second);
        page.Instance.OnlyRecordTwoIsEdited = !editorOnTheNext;

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal(firstText, first.Text);
        Assert.Equal(before, second.Text);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task AMemberOfThePage_NeverWritesTheTextWhileTheNextRecordIsLoading(Editor kind)
    {
        // The address already names the record 1, and the field still holds the text of the record 2.
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.PageField, first, second);
        page.Instance.Loading = true;

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>one</p>", first.Text);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task TheCurrentRecord_OnceItIsAnother_DoesNotReceiveTheText(Editor kind)
    {
        // The two hold the same string: the record tells them apart, not the text.
        var (first, second) = (new Entry(1, "<p>two</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.Current, first, second);

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>two</p>", first.Text);
        Assert.Equal("<p>two</p>", second.Text);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task AVariableThatStillNamesTheRecord_BringsItTheText_Once(Editor kind)
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.Edited, first, second);

        ShowRecordOne(page);

        await InTimeAsync(page.Instance.Changed.Task);
        Assert.Equal(Typed, second.Text);
        Assert.Equal("<p>one</p>", first.Text);
        Assert.Equal(1, page.Instance.Changes);
        Assert.Empty(_log);
    }

    /// <summary>
    /// The disposal stops waiting for the page after its limit, since a page that is gone never answers; a page that was only
    /// slow answers later, and its text is neither lost nor dropped.
    /// </summary>
    [Theory]
    [MemberData(nameof(Editors))]
    public async Task ASlowPage_ThatGivesTheTextAfterTheLimitOfTheDisposal_StillBringsItToItsRecord(Editor kind)
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.Edited, first, second);
        var answer = _runtime.Module.Gates[ReleaseCall(kind)] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IAsyncDisposable editor = kind switch
        {
            Editor.Code => page.FindComponent<LyraCodeEditor>().Instance,
            Editor.Diff => page.FindComponent<LyraDiffViewer>().Instance,
            _ => page.FindComponent<LyraHtmlEditor>().Instance
        };

        await InTimeAsync(page.InvokeAsync(async () => await editor.DisposeAsync()));
        Assert.Equal(0, page.Instance.Changes);
        answer.SetResult();

        await InTimeAsync(page.Instance.Changed.Task);
        Assert.Equal(Typed, second.Text);
        Assert.Equal("<p>one</p>", first.Text);
        Assert.Equal(1, page.Instance.Changes);
        Assert.Empty(_log);
        await InTimeAsync(_runtime.Module.Disposal.Task);
    }

    [Theory]
    [InlineData(Editor.Diff)]
    [InlineData(Editor.Mail)]
    public async Task ACallbackAlone_ProvesNothing(Editor kind)
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.CallbackOnly, first, second);

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>one</p>", first.Text);
        Assert.Equal("<p>two</p>", second.Text);
    }

    [Theory]
    [MemberData(nameof(SharedTexts))]
    public async Task AFormModelReusedForTheNextRecordWithTheSameText_DoesNotReceiveTheText(Editor kind, string text)
    {
        var (first, second) = (new Entry(1, text), new Entry(2, text));
        var page = await OpenAsync(kind, Binding.ReusedForm, first, second);

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal(text, first.Text);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task AFormModelReusedForTheNextRecord_DoesNotReceiveTheText_ThoughNoEditorShowsIt(Editor kind)
    {
        // Equal texts, as two rows read from a database: two strings.
        var (first, second) = (new Entry(1, new string("<p>two</p>")), new Entry(2, new string("<p>two</p>")));
        var page = await OpenAsync(kind, Binding.ReusedForm, first, second);
        page.Instance.OnlyRecordTwoIsEdited = true;

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>two</p>", first.Text);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task ARecordChangedBySomethingElse_KeepsThatChange(Editor kind)
    {
        var second = new Entry(2, "<p>two</p>");
        var page = await OpenAsync(kind, Binding.Edited, new Entry(1, "<p>one</p>"), second);
        second.Text = "<p>from the server</p>";

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>from the server</p>", second.Text);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task ARecordReplacedByAnEqualOne_AsTheEditorIsRemoved_DoesNotReceiveTheText(Editor kind)
    {
        var second = new Entry(2, "<p>two</p>");
        var page = await OpenAsync(kind, Binding.Current, new Entry(1, "<p>one</p>"), second);
        var copy = second with { };
        Assert.Equal(second, copy);
        page.Instance.OnlyRecordTwoIsEdited = true;
        page.Instance.Hidden = true;

        page.Render(parameters => parameters.Add(component => component.Records, [new Entry(1, "<p>one</p>"), copy]));

        await AssertDroppedAsync(page);
        Assert.Equal("<p>two</p>", copy.Text);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Code)]
    public async Task AHostThatNormalisesTheValue_StillReceivesTheText(Editor kind)
    {
        var second = new Entry(2, "<p>two</p>", text => text.Replace("two", "deux", StringComparison.Ordinal));
        var page = await OpenAsync(kind, Binding.Edited, new Entry(1, "<p>one</p>"), second);
        await ReportOf(page, kind)("<p>two and more</p>");
        Assert.Equal("<p>deux and more</p>", second.Text);

        ShowRecordOne(page);

        page.WaitForAssertion(() => Assert.Equal("<p>deux last words</p>", second.Text));
        Assert.Empty(_log);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Code)]
    public async Task TwoLateTexts_AreDroppedWithOneWarning(Editor kind)
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.PageField, first, second);
        var report = ReportOf(page, kind);
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.Module.Gates["dispose"] = answer;

        ShowRecordOne(page);
        await report("<p>on its way</p>");
        answer.SetResult();
        await InTimeAsync(_runtime.Module.Disposal.Task);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>one</p>", first.Text);
    }

    [Theory]
    [InlineData(Editor.Visual)]
    [InlineData(Editor.Code)]
    public async Task ACallbackThatMovesToTheNextRecord_DoesNotTakeTheTextThatFollowsWithIt(Editor kind)
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.Current, first, second);
        var report = ReportOf(page, kind);
        page.Instance.NextAfterAChange = 1;
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.Module.Gates["dispose"] = answer;

        await report("<p>saved</p>");
        answer.SetResult();
        await InTimeAsync(_logged.Task);

        Assert.Equal("<p>one</p>", first.Text);
        Assert.Equal("<p>saved</p>", second.Text);
        Assert.Equal(LogLevel.Warning, Assert.Single(_log).Level);
    }

    private static string ShowCall(Editor kind) => kind switch
    {
        Editor.Source => "dropFormerInput",
        Editor.Code => "setValue",
        Editor.Diff => "setDiff",
        _ => "setHtml"
    };

    /// <summary>The text of a record as it is read from a database: its own string, never one of the constants of a test.</summary>
    private static string Loaded(string text) => new([.. text]);

    /// <summary>Has the page receive <paramref name="text"/> from the editor on screen, as its script reports it.</summary>
    private async Task ReportAsync(IRenderedComponent<RecordPage> page, Editor kind, string text)
    {
        if (kind == Editor.Source)
        {
            await page.Find("textarea.lyra-html-editor__source").InputAsync(new ChangeEventArgs { Value = text });
        }
        else if (kind == Editor.Diff)
        {
            await ((DotNetObjectReference<DiffViewerInteropBridge>)_runtime.Module.ArgumentsOf("mountDiff")[1]!).Value.OnModifiedChanged(text);
        }
        else
        {
            await ReportOf(page, kind)(text);
        }
    }

    /// <summary>
    /// The same, for a text typed before the page showed another one. In the source face, Blazor draws the next text and the
    /// event names the render whose text area it was typed in; in the others, whatever comes before the script answered is one.
    /// </summary>
    private Task ReportOverTheFormerAsync(IRenderedComponent<RecordPage> page, Editor kind, string text, int former = 0) =>
        kind == Editor.Source
            ? page.InvokeAsync(() => page.FindComponent<LyraHtmlEditor>().Instance.HandleSourceInputAsync(former, text))
            : ReportAsync(page, kind, text);

    public static TheoryData<Editor, Binding, string> KeptEditors
    {
        get
        {
            var data = new TheoryData<Editor, Binding, string>();
            foreach (var kind in Enum.GetValues<Editor>())
            {
                data.Add(kind, Binding.PageField, "<p>one</p>");
                if (kind is Editor.Diff or Editor.Mail)
                {
                    data.Add(kind, Binding.CallbackOnly, "<p>one</p>");
                }

                data.Add(kind, Binding.Current, "<p>one</p>");
                data.Add(kind, Binding.Edited, "<p>one</p>");
            }

            return data;
        }
    }

    public static TheoryData<Editor, Binding, string> SameTexts
    {
        get
        {
            var data = new TheoryData<Editor, Binding, string>();
            foreach (var kind in Enum.GetValues<Editor>())
            {
                foreach (var binding in new[] { Binding.Current, Binding.Edited, Binding.Immutable, Binding.Structure })
                {
                    data.Add(kind, binding, "<p>two</p>");
                    data.Add(kind, binding, "");
                }
            }

            return data;
        }
    }

    /// <summary>The faces whose history is kept by the package; the browser or Monaco keeps that of the others.</summary>
    public static TheoryData<Editor> EditorsWithAHistory => [Editor.Visual, Editor.Source, Editor.Mail];

    [Theory]
    [MemberData(nameof(KeptEditors))]
    public async Task AnEditorKeptForTheNextRecord_DropsTheTextTypedInTheFormerOne(Editor kind, Binding binding, string firstText)
    {
        const string secondText = "<p>two</p>";
        var (first, second) = (new Entry(1, Loaded(firstText)), new Entry(2, Loaded(secondText)));
        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.Module.Gates[ShowCall(kind)] = shown;
        var page = await OpenAsync(kind, binding, first, second);

        page.Instance.KeepsTheEditor = true;
        page.Render();
        ShowRecordOne(page);
        await InTimeAsync(_runtime.Module.Called(ShowCall(kind)));
        await ReportOverTheFormerAsync(page, kind, Typed);

        Assert.Equal(firstText, first.Text);
        Assert.Equal(secondText, second.Text);
        await AssertDroppedAsync(page);

        // Under WebAssembly, what the script reports as it shows the value renders the editor before that answer.
        page.Render();
        Assert.Single(_runtime.Module.Calls, call => call == ShowCall(kind));

        // Nothing tells when the answer of the script is taken in: no render follows it.
        shown.SetResult();
        const string next = "<p>typed in the first</p>";
        for (var start = TimeProvider.System.GetTimestamp(); first.Text != next && TimeProvider.System.GetElapsedTime(start) < TimeSpan.FromSeconds(10);)
        {
            await ReportAsync(page, kind, next);
            await Task.Yield();
        }

        Assert.Equal(next, first.Text);
        Assert.Equal(secondText, second.Text);
        Assert.Single(_log);
    }

    [Theory]
    [MemberData(nameof(Editors))]
    public async Task ACopyOfTheRecordThatHoldsItsText_LeavesTheEditorAlone(Editor kind)
    {
        var second = new Entry(2, Loaded("<p>two</p>"));
        var page = await OpenAsync(kind, Binding.Current, new Entry(1, "<p>one</p>"), second);
        page.Instance.KeepsTheEditor = true;
        page.Render();

        var copy = second with { };
        page.Render(parameters => parameters.Add(component => component.Records, [copy]));
        await ReportAsync(page, kind, Typed);

        Assert.Equal(Typed, copy.Text);
        Assert.DoesNotContain(ShowCall(kind), _runtime.Module.Calls);
        Assert.Empty(_log);
    }

    /// <summary>The server answers a save with the same record, in a new object, while the reader types on.</summary>
    [Theory]
    [MemberData(nameof(SameTexts))]
    public async Task ARecordReplacedByAnEqualOne_IsTheSameRecord_AndReceivesTheTextBeingTyped(Editor kind, Binding binding, string text)
    {
        var second = new Entry(2, Loaded(text));
        var page = await OpenAsync(kind, binding, new Entry(1, "<p>one</p>"), second);

        var answer = new Entry(2, Loaded(text));
        page.Render(parameters => parameters.Add(component => component.Records, [answer]));
        await ReportAsync(page, kind, Typed);

        Assert.Equal(Typed, answer.Text);
        Assert.Equal(text, second.Text);
        Assert.Equal(1, page.Instance.Changes);
        Assert.DoesNotContain(ShowCall(kind), _runtime.Module.Calls);
        Assert.Empty(_log);
    }

    /// <summary>The limit of the rule above: without a <c>@key</c>, nothing tells such a record from the former one.</summary>
    [Theory]
    [MemberData(nameof(SameTexts))]
    public async Task AnEditorKeptForANextRecordOfTheSameText_TakesItForTheSameRecord(Editor kind, Binding binding, string text)
    {
        var (first, second) = (new Entry(1, Loaded(text)), new Entry(2, Loaded(text)));
        var page = await OpenAsync(kind, binding, first, second);
        page.Instance.KeepsTheEditor = true;
        page.Render();

        ShowRecordOne(page);
        await ReportAsync(page, kind, Typed);

        Assert.Equal(Typed, first.Text);
        Assert.Equal(text, second.Text);
        Assert.Equal(1, page.Instance.Changes);
        Assert.DoesNotContain(ShowCall(kind), _runtime.Module.Calls);
        Assert.Empty(_log);
    }

    private static LyraHtmlEditor HistoryOf(IRenderedComponent<RecordPage> page) => page.FindComponent<LyraHtmlEditor>().Instance;

    [Theory]
    [MemberData(nameof(EditorsWithAHistory))]
    public async Task AnotherRecordInTheSameEditor_ForgetsTheHistoryOfTheFormerOne(Editor kind)
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.Current, first, second);
        _runtime.Module.Answers["takeHeldInput"] = null;
        page.Instance.KeepsTheEditor = true;
        page.Render();
        await ReportAsync(page, kind, "<p>two more</p>");
        await ReportAsync(page, kind, "<p>two more words</p>");
        await page.InvokeAsync(HistoryOf(page).UndoAsync);
        Assert.Equal("<p>two more</p>", second.Text);

        ShowRecordOne(page);
        await page.InvokeAsync(HistoryOf(page).UndoAsync);
        await page.InvokeAsync(HistoryOf(page).RedoAsync);

        Assert.Equal("<p>one</p>", first.Text);
        Assert.Equal("<p>two more</p>", second.Text);
        Assert.Equal(3, page.Instance.Changes);
    }

    public static TheoryData<Editor, Binding> Histories
    {
        get
        {
            var data = new TheoryData<Editor, Binding>();
            foreach (var kind in EditorsWithAHistory)
            {
                foreach (var binding in new[] { Binding.Current, Binding.Immutable, Binding.Structure })
                {
                    data.Add(kind, binding);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Histories))]
    public async Task TheSameRecordInAnotherObject_KeepsItsHistory(Editor kind, Binding binding)
    {
        var page = await OpenAsync(kind, binding, new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        _runtime.Module.Answers["takeHeldInput"] = null;
        Entry record;
        Reload("<p>two</p>");
        await ReportAsync(page, kind, "<p>two more</p>");
        Reload("<p>two more</p>");
        await ReportAsync(page, kind, "<p>two more words</p>");
        Reload("<p>two more words</p>");

        await page.InvokeAsync(HistoryOf(page).UndoAsync);
        Assert.Equal("<p>two more</p>", record.Text);
        Reload("<p>two more</p>");
        await page.InvokeAsync(HistoryOf(page).UndoAsync);
        Assert.Equal("<p>two</p>", record.Text);
        Reload("<p>two</p>");
        await page.InvokeAsync(HistoryOf(page).RedoAsync);
        Assert.Equal("<p>two more</p>", record.Text);

        void Reload(string text)
        {
            record = new Entry(2, Loaded(text));
            page.Render(parameters => parameters.Add(component => component.Records, [record]));
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheScriptOfTheCodeEditor_IsToldWhetherTheTextIsOfAnotherRecord(bool another)
    {
        var second = new Entry(2, "<p>two</p>");
        var page = await OpenAsync(Editor.Code, Binding.Current, new Entry(1, "<p>one</p>"), second);
        page.Instance.KeepsTheEditor = true;
        page.Render();

        if (another)
        {
            ShowRecordOne(page);
        }
        else
        {
            second.Text = "<p>from the page</p>";
            page.Render();
        }

        await InTimeAsync(_runtime.Module.Called("setValue"));
        Assert.Equal(another, _runtime.Module.ArgumentsOf("setValue")[2]);
    }

    private static string AnswerCall(Editor kind) => kind == Editor.Source ? "answerInput" : ShowCall(kind);

    /// <summary>
    /// The server answers a save with the text it stored (a new line at the end, an upper case letter): the same record. The
    /// script hears which text is answered, keeps the history, and what is typed before it answers reaches the record.
    /// </summary>
    [Theory]
    [MemberData(nameof(Editors))]
    public async Task ASaveThatCorrectsTheText_IsTheSameRecord_AndWhatIsTypedMeanwhileReachesIt(Editor kind)
    {
        var page = await OpenAsync(kind, Binding.Current, new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        await ReportAsync(page, kind, Typed);
        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.Module.Gates[AnswerCall(kind)] = shown;

        var answer = new Entry(2, "<p>Two last words</p>\n");
        page.Render(parameters => parameters.Add(component => component.Records, [answer]));
        await InTimeAsync(_runtime.Module.Called(AnswerCall(kind)));
        const string next = "<p>two last words, and more</p>";
        await ReportAsync(page, kind, next);
        shown.SetResult();

        Assert.Equal(next, answer.Text);
        Assert.Empty(_log);

        var arguments = _runtime.Module.ArgumentsOf(AnswerCall(kind));
        Assert.Equal(Typed, arguments[kind == Editor.Source ? 2 : 3]);
        if (kind == Editor.Code)
        {
            Assert.Equal(false, arguments[2]);
        }
    }

    /// <summary>
    /// Over a slow connection, the server answers a text the reader has typed over twice since: it is that of this record all
    /// the same, nothing typed is refused, and the script hears that the record lost the last ones (the text answers itself).
    /// </summary>
    [Theory]
    [MemberData(nameof(Editors))]
    public async Task TheAnswerToAnOlderText_LosesNothingTypedSince(Editor kind)
    {
        var page = await OpenAsync(kind, Binding.Current, new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        foreach (var text in new[] { "<p>twoa</p>", "<p>twoab</p>", "<p>twoabc</p>" })
        {
            await ReportAsync(page, kind, text);
        }

        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.Module.Gates[AnswerCall(kind)] = shown;
        var answer = new Entry(2, Loaded("<p>twoa</p>"));
        page.Render(parameters => parameters.Add(component => component.Records, [answer]));
        await InTimeAsync(_runtime.Module.Called(AnswerCall(kind)));
        await ReportAsync(page, kind, "<p>twoabcd</p>");
        shown.SetResult();

        Assert.Equal("<p>twoabcd</p>", answer.Text);
        Assert.Empty(_log);
        Assert.Equal("<p>twoa</p>", _runtime.Module.ArgumentsOf(AnswerCall(kind))[kind == Editor.Source ? 2 : 3]);
    }

    /// <summary>The same when the older text came from a command of the editor (bold, a table), not from the keyboard.</summary>
    [Fact]
    public async Task TheAnswerToTheTextOfACommand_LosesNothingTypedSince()
    {
        var page = await OpenAsync(Editor.Source, Binding.Current, new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        await page.InvokeAsync(() => page.FindComponent<LyraHtmlEditor>().Instance.CommitAsync("<p><strong>two</strong></p>"));
        await ReportAsync(page, Editor.Source, "<p><strong>two</strong>a</p>");

        var answer = new Entry(2, Loaded("<p><strong>two</strong></p>"));
        page.Render(parameters => parameters.Add(component => component.Records, [answer]));
        await InTimeAsync(_runtime.Module.Called("answerInput"));
        await ReportAsync(page, Editor.Source, "<p><strong>two</strong>ab</p>");

        Assert.Equal("<p><strong>two</strong>ab</p>", answer.Text);
        Assert.Empty(_log);
    }

    /// <summary>
    /// The text the page showed first, which an undo brought back for a moment, is not one of those: the page puts it back to
    /// cancel, or shows another record that holds it. It takes the place of what is on screen, whatever was typed since.
    /// </summary>
    [Theory]
    [MemberData(nameof(Editors))]
    public async Task TheFirstTextPutBack_AfterAnUndoToIt_IsAnotherText(Editor kind)
    {
        var page = await OpenAsync(kind, Binding.Current, new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        foreach (var text in new[] { "<p>twoab</p>", "<p>two</p>", "<p>twoabc</p>" })
        {
            await ReportAsync(page, kind, text);
        }

        page.Render(parameters => parameters.Add(component => component.Records, [new Entry(2, Loaded("<p>two</p>"))]));
        await InTimeAsync(_runtime.Module.Called(ShowCall(kind)));

        var arguments = _runtime.Module.ArgumentsOf(ShowCall(kind));
        if (kind == Editor.Source)
        {
            Assert.DoesNotContain("answerInput", _runtime.Module.Calls);
        }
        else
        {
            Assert.Null(arguments.ElementAtOrDefault(3));
        }

        if (kind == Editor.Code)
        {
            Assert.Equal(true, arguments[2]);
        }
    }

    /// <summary>
    /// The same for the first text once the page showed another one since: with a member of the page, Monaco keeps the undo
    /// steps of the former record, whose text a Ctrl+Z then types in the next one.
    /// </summary>
    [Theory]
    [MemberData(nameof(Editors))]
    public async Task AFormerTextOfThePage_BroughtBackByAnUndo_IsAnotherText(Editor kind)
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(kind, Binding.PageField, first, second);
        page.Instance.KeepsTheEditor = true;
        page.Render();
        ShowRecordOne(page);
        await InTimeAsync(_runtime.Module.Called(ShowCall(kind)));

        foreach (var text in new[] { "<p>two</p>", "<p>onex</p>" })
        {
            await ReportAsync(page, kind, text);
        }

        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.Module.Gates[ShowCall(kind)] = shown;
        page.Render(parameters => parameters.Add(component => component.Id, 2));
        await ReportOverTheFormerAsync(page, kind, "<p>oney</p>", former: 1);
        shown.SetResult();

        Assert.Equal("<p>two</p>", second.Text);
        Assert.Equal("<p>onex</p>", first.Text);
    }

    /// <summary>
    /// The next record is on screen as soon as Blazor draws it: what the reader types there is taken at once, and nothing
    /// the script is asked afterwards carries a text that could take its place.
    /// </summary>
    [Fact]
    public async Task TheSourceFace_WritesTheNextRecordOnlyOnce()
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(Editor.Source, Binding.Current, first, second);
        page.Instance.KeepsTheEditor = true;
        page.Render();
        var late = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runtime.Module.Gates["dropFormerInput"] = late;

        ShowRecordOne(page);
        await InTimeAsync(_runtime.Module.Called("dropFormerInput"));
        await ReportAsync(page, Editor.Source, "<p>onex</p>");
        late.SetResult();

        Assert.Equal("<p>onex</p>", first.Text);
        Assert.Equal("<p>two</p>", second.Text);
        Assert.Single(_runtime.Module.ArgumentsOf("dropFormerInput"));
        Assert.DoesNotContain("answerInput", _runtime.Module.Calls);
        Assert.Empty(_log);
    }

    [Fact]
    public async Task TheSourceFace_SaysThatTheScriptDroppedTextTypedOverTheFormerOne()
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(Editor.Source, Binding.Current, first, second);
        page.Instance.KeepsTheEditor = true;
        page.Render();
        _runtime.Module.Answers["dropFormerInput"] = true;

        ShowRecordOne(page);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>one</p>", first.Text);
        Assert.Equal("<p>two</p>", second.Text);
    }

    [Fact]
    public async Task TheSourceFace_RefusesTheHeldText_WhenThePageShowsAnotherWhileItIsAskedFor()
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(Editor.Source, Binding.Current, first, second);
        page.Instance.KeepsTheEditor = true;
        page.Render();
        var held = _runtime.Module.Gates["takeHeldInput"] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var committing = page.InvokeAsync(() => page.FindComponent<LyraHtmlEditor>().Instance.CommitDomAsync());
        await InTimeAsync(_runtime.Module.Called("takeHeldInput"));

        ShowRecordOne(page);
        held.SetResult();
        await InTimeAsync(committing);

        await AssertDroppedAsync(page);
        Assert.Equal("<p>one</p>", first.Text);
        Assert.Equal("<p>two</p>", second.Text);
    }

    /// <summary>
    /// The page removes the editor while the script has not yet said whether it dropped what was typed over the former
    /// record. The removal hands over what was typed since and releases the script, which the late answer must not use again.
    /// </summary>
    [Fact]
    public async Task TheSourceFace_RemovedWhileTheScriptDropsFormerText_AsksItNothingMore()
    {
        var (first, second) = (new Entry(1, "<p>one</p>"), new Entry(2, "<p>two</p>"));
        var page = await OpenAsync(Editor.Source, Binding.Current, first, second);
        page.Instance.KeepsTheEditor = true;
        page.Render();
        // No option to run the continuations asynchronously: completed on the dispatcher, the editor goes on within the call.
        var dropping = new TaskCompletionSource<bool>();
        _runtime.Module.Pending["dropFormerInput"] = dropping.Task;
        ShowRecordOne(page);
        await InTimeAsync(_runtime.Module.Called("dropFormerInput"));

        page.Instance.Hidden = true;
        page.Render();
        await InTimeAsync(page.Instance.Changed.Task);
        await InTimeAsync(_runtime.Module.Disposal.Task);
        var atRemoval = _runtime.Module.Calls;

        await InTimeAsync(page.InvokeAsync(() => dropping.SetResult(false)));

        Assert.Equal(atRemoval, _runtime.Module.Calls);
        Assert.Equal(Typed, first.Text);
        Assert.Equal("<p>two</p>", second.Text);
        Assert.Equal(1, page.Instance.Changes);
        Assert.Empty(_aboveDebug);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    public static TheoryData<Editor, FailingHandler> Failures
    {
        get
        {
            var data = new TheoryData<Editor, FailingHandler>();
            foreach (var kind in Enum.GetValues<Editor>())
            {
                foreach (var handler in Enum.GetValues<FailingHandler>())
                {
                    data.Add(kind, handler);
                }
            }

            return data;
        }
    }

    [Fact]
    public async Task CommitDom_OfTheMailTemplate_TakesTheBody()
    {
        var second = new Entry(2, "<p>two</p>");
        var page = await OpenAsync(Editor.Mail, Binding.PageField, new Entry(1, "<p>one</p>"), second);
        _runtime.Module.Answers["read"] = Typed;

        await page.FindComponent<LyraMailTemplateEditor>().Instance.CommitDomAsync();

        Assert.Equal(Typed, second.Text);
        Assert.Equal(1, page.Instance.Changes);
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task AHandlerThatFailsAtTheRemoval_IsLoggedOnce_AndThePageGoesOn(Editor kind, FailingHandler handler)
    {
        var second = new Entry(2, "<p>two</p>");
        var page = await OpenAsync(kind, Binding.Edited, new Entry(1, "<p>one</p>"), second);
        var failure = new InvalidOperationException("the record is gone");
        page.Instance.Failure = failure;
        page.Instance.Failing = handler;
        page.Render();

        ShowRecordOne(page);

        await InTimeAsync(_logged.Task);
        var (level, _, exception) = Assert.Single(_log);
        Assert.Equal(LogLevel.Error, level);
        Assert.Same(failure, exception);
        Assert.False(Renderer.UnhandledException.IsCompleted);
    }

    /// <summary>What the script of the editor shown now calls with a text of the page.</summary>
    private static Func<string, Task> ReportOf(IRenderedComponent<RecordPage> page, Editor kind) => kind == Editor.Code
        ? page.FindComponent<LyraCodeEditor>().Instance.CreateInteropBridge().OnCodeChanged
        : page.FindComponent<LyraHtmlEditor>().Instance.HandleVisualInputAsync;

    public sealed record Entry(int Id, string Text, Func<string, string>? Normalise = null)
    {
        public string Text { get; set => field = Normalise is null ? value : Normalise(value); } = Text;
    }

    private sealed class Form
    {
        public string Text { get; set; } = "";
    }

    private struct Structure
    {
        public string Text { get; set; }
    }

    private sealed class PackageLog(Action<LogLevel, string, Exception?> record) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) =>
            new CallbackLogger(categoryName.StartsWith("LyraEuropa.", StringComparison.Ordinal) ? record : (_, _, _) => { });

        public void Dispose()
        {
        }
    }

    /// <summary>A page at <c>/records/{Id}</c>, with one editor per record (<c>@key="Id"</c>).</summary>
    private sealed class RecordPage : ComponentBase
    {
        private readonly Form _form = new();
        private Entry _frozen = new(0, "");
        private Structure _structure;

        private Entry Copy => new(Id, _structure.Text);
        private string _text = "";

        [Parameter]
        public Editor Kind { get; set; }

        [Parameter]
        public Binding Bound { get; set; }

        [Parameter]
        public IReadOnlyList<Entry> Records { get; set; } = [];

        [Parameter]
        public int Id { get; set; }

        /// <summary>Whether another record is shown without any editor, as a page that opens on a reading view.</summary>
        public bool OnlyRecordTwoIsEdited { get; set; }

        /// <summary>Whether the next record is still being read: no editor, and the field is not loaded again.</summary>
        public bool Loading { get; set; }

        public bool Hidden { get; set; }

        /// <summary>Whether the same editor goes from one record to the next, without a key.</summary>
        public bool KeepsTheEditor { get; set; }

        /// <summary>The record the page shows as soon as a change is saved.</summary>
        public int? NextAfterAChange { get; set; }

        /// <summary>Thrown by the handler of the page, written as <see cref="Failing"/> says.</summary>
        public Exception? Failure { get; set; }

        public FailingHandler Failing { get; set; }

        public int Changes { get; private set; }

        public TaskCompletionSource Changed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private Entry Current => Records.Single(record => record.Id == Id);

        protected override void OnParametersSet()
        {
            if (!Loading)
            {
                _text = Current.Text;
                _form.Text = Current.Text;
                _frozen = new(Id, Current.Text);
                _structure.Text = Current.Text;
            }
        }

        /// <summary>Whether the page shows no editor: it reads, loads or hides it, or edits the record 2 alone.</summary>
        private bool ShowsNoEditor => Loading || Hidden || (OnlyRecordTwoIsEdited && Id != 2);

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            if (ShowsNoEditor)
            {
                return;
            }

            var edited = Current;
            var (field, write) = BindingOf(edited);
            var changed = Failure is { } failure ? FailingWith(failure) : Writing(write);
            BuildEditor(builder, edited.Text, field, changed);
        }

        /// <summary>The field the editor names and what a change writes, as <see cref="Bound"/> says.</summary>
        private (Expression<Func<string>>? Field, Action<string> Write) BindingOf(Entry edited) => Bound switch
        {
            Binding.PageField => (() => _text, value => Save(_text = value)),
            Binding.ReusedForm => (() => _form.Text, value => Save(_form.Text = value)),
            Binding.Edited => (() => edited.Text, value => edited.Text = value),
            Binding.Current => (() => Current.Text, value => Current.Text = value),
            Binding.Immutable => (() => _frozen.Text, value =>
            {
                _frozen = _frozen with { Text = value };
                Save(value);
            }),
            Binding.Structure when Kind is Editor.Diff or Editor.Mail => (() => _structure.Text, value => Save(_structure.Text = value)),
            Binding.Structure => (() => Copy.Text, value => Save(_structure.Text = value)),
            _ => (null, Save)
        };

        /// <summary>The handler of the page that throws <paramref name="failure"/>, written as <see cref="Failing"/> says.</summary>
        private EventCallback<string> FailingWith(Exception failure) => new(this, Failing switch
        {
            FailingHandler.WithoutParameter => (Action)(() => throw failure),
            FailingHandler.TakesTheValue => (Action<string>)(_ => throw failure),
            _ => (Func<string, Task>)(async _ =>
            {
                await Task.Yield();
                throw failure;
            })
        });

        /// <summary>The handler of a page that saves each change, then shows the record of <see cref="NextAfterAChange"/>.</summary>
        private EventCallback<string> Writing(Action<string> write) => EventCallback.Factory.Create<string>(this, value =>
        {
            Changes++;
            write(value);
            Id = NextAfterAChange ?? Id;
            Changed.TrySetResult();
        });

        private void Save(string value) => Current.Text = value;

        private void BuildEditor(RenderTreeBuilder builder, string text, Expression<Func<string>>? field, EventCallback<string> changed)
        {
            var name = Kind == Editor.Diff ? "Modified" : "Value";
            switch (Kind)
            {
                case Editor.Code:
                    builder.OpenComponent<LyraCodeEditor>(0);
                    break;
                case Editor.Diff:
                    builder.OpenComponent<LyraDiffViewer>(1);
                    builder.AddAttribute(2, nameof(LyraDiffViewer.ReadOnly), false);
                    break;
                case Editor.Mail:
                    builder.OpenComponent<LyraMailTemplateEditor>(3);
                    break;
                default:
                    builder.OpenComponent<LyraHtmlEditor>(4);
                    builder.AddAttribute(5, nameof(LyraHtmlEditor.Mode), Kind == Editor.Source ? LyraHtmlEditorMode.Source : LyraHtmlEditorMode.Visual);
                    break;
            }

            builder.SetKey(KeepsTheEditor ? 2 : Id);
            builder.AddAttribute(6, name, text);
            // The callback type of the mail template is that of a nullable string, the same one at run time.
            builder.AddAttribute(7, name + "Changed", changed);
            if (field is not null)
            {
                builder.AddAttribute(8, name + "Expression", field);
            }

            builder.CloseComponent();
        }
    }
}
