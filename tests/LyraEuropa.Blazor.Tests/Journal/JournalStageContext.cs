using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// The journal page inside an application (<see cref="JournalStage"/>), over a source whose answers the test holds back,
/// with what a reader does there.
/// </summary>
public abstract class JournalStageContext : LyraBunitContext
{
    private protected readonly JournalTestSource _journal = new();
    private protected readonly HeldJournalSource _source;
    private protected readonly BunitJSModuleInterop _script;

    protected JournalStageContext()
    {
        _source = new HeldJournalSource(_journal);
        Services.AddSingleton<TimeProvider>(new FixedTimeProvider(JournalTestSource.Now));
        _script = JSInterop.SetupModule(LyraModules.SystemJournal);
        _script.Mode = JSRuntimeMode.Loose;
    }

    private protected IRenderedComponent<JournalStage> RenderStage(Dictionary<string, object>? more = null) => Render<JournalStage>(stage => stage
        .Add(component => component.Source, _source)
        .Add(component => component.More, more ?? []));

    private protected static string[] Rows(IRenderedComponent<JournalStage> stage) =>
        [.. stage.FindAll("tbody tr[data-lyra-row-index]").Select(row => row.TextContent)];

    /// <summary>
    /// Waits for that many lines, by turns of the dispatcher and not by the clock: every answer of a source that only
    /// yields takes one, so a slow machine takes longer over the same number of them.
    /// </summary>
    private protected static async Task RowsAsync(IRenderedComponent<JournalStage> stage, int count)
    {
        var shown = Rows(stage).Length;
        for (var turn = 0; turn < 100 && shown != count; turn++)
        {
            await stage.InvokeAsync(async () =>
            {
                await Task.Yield();
                shown = Rows(stage).Length;
            });
        }

        Assert.Equal(count, shown);
    }

    private protected Task TellAsync(IRenderedComponent<JournalStage> stage, bool atTop)
    {
        var browser = (DotNetObjectReference<JournalBrowser>)_script.Invocations["attach"][0].Arguments[1]!;
        return stage.InvokeAsync(() => browser.Value.OnBrowserChangedAsync(true, atTop));
    }

    private protected static AngleSharp.Dom.IElement Button(IRenderedComponent<JournalStage> stage, string name) => stage.FindAll("button")
        .First(button => button.TextContent.Trim() == name || button.GetAttribute("aria-label") == name);

    /// <summary>Chooses an entry of the menu of the page; the task it gives completes with what the entry started.</summary>
    private protected static async Task<Task> ChooseAsync(IRenderedComponent<JournalStage> stage, string entry)
    {
        await stage.Find(".lyra-page-header__menu button").ClickAsync(new());
        stage.WaitForAssertion(() => Assert.Contains(stage.FindAll("[role=menuitem]"), item => item.TextContent.Trim() == entry));
        return stage.FindAll("[role=menuitem]").First(item => item.TextContent.Trim() == entry).ClickAsync(new());
    }

    private protected static Task ChooseLevelAsync(IRenderedComponent<JournalStage> stage, LyraLogLevel level) =>
        stage.InvokeAsync(() => stage.FindComponent<LyraDropDown<LyraLogLevel?>>().Instance.ValueChanged.InvokeAsync(level));

    /// <summary>Lets what waits for the dispatcher run, then checks that nothing reached the renderer.</summary>
    private protected async Task NothingEscapesAsync(IRenderedComponent<JournalStage> stage)
    {
        for (var pass = 0; pass < 10; pass++)
        {
            await stage.InvokeAsync(async () => await Task.Yield());
        }

        Assert.False(Renderer.UnhandledException.IsCompleted, Renderer.UnhandledException.IsCompleted ? (await Renderer.UnhandledException).ToString() : null);
    }
}
