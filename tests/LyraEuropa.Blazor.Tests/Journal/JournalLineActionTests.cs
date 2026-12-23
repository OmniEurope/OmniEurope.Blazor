using AngleSharp.Dom;
using Bunit;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>
/// Lines come in while the reader has the menu of a line open or a button of it under the keyboard: what they do next is
/// done to that line, never to the one that took its place, and to none once the line is gone.
/// </summary>
public sealed class JournalLineActionTests : JournalStageContext
{
    private static IElement RowOf(IRenderedComponent<JournalStage> stage, string message) => stage.FindAll("tbody tr[data-lyra-row-index]")
        .First(row => row.QuerySelectorAll("td").Any(cell => cell.TextContent.Trim() == message));

    private async Task<IRenderedComponent<JournalStage>> RenderLinesAsync()
    {
        _journal.With(3);
        var stage = RenderStage();
        await Eventually.UntilAsync(() => Rows(stage).Length == 3 && _journal.Changed is not null);
        return stage;
    }

    private static async Task OpenMenuOfAsync(IRenderedComponent<JournalStage> stage, string message)
    {
        await RowOf(stage, message).QuerySelector(".lyra-overflow-menu button")!.ClickAsync(new());
        await Eventually.UntilAsync(() => stage.FindAll("[role=menuitem]").Count == 3);
    }

    // The new line takes the place of the first one, which goes one place down.
    private async Task ArriveAsync(IRenderedComponent<JournalStage> stage)
    {
        _journal.Lines.Add(JournalTestSource.Line(4, message: "newcomer"));
        _journal.Version = "2";
        _journal.Changed!();
        await Eventually.UntilAsync(() => Rows(stage) is { Length: 4 } rows && rows[0].Contains("newcomer", StringComparison.Ordinal));
    }

    private static Task ChooseInMenuAsync(IRenderedComponent<JournalStage> stage, string entry) =>
        stage.FindAll("[role=menuitem]").First(item => item.TextContent.Trim() == entry).ClickAsync(new());

    [Theory]
    [InlineData("Copy the message", "line 3")]
    [InlineData("Copy the correlation ID", "corr-3")]
    public async Task ALineThatComesIn_LeavesTheCopyToTheLineWhoseMenuIsOpen(string entry, string expected)
    {
        using var culture = CultureScope.Use("en-IE");
        var clipboard = JSInterop.SetupModule(LyraModules.Interop).Setup<bool>("copyText", _ => true).SetResult(true);
        var stage = await RenderLinesAsync();
        await OpenMenuOfAsync(stage, "line 3");

        await ArriveAsync(stage);
        await ChooseInMenuAsync(stage, entry);

        Assert.Equal(expected, Assert.Single(clipboard.Invocations).Arguments[0]);
    }

    [Fact]
    public async Task ALineThatComesIn_LeavesTheExclusionToTheLineWhoseMenuIsOpen()
    {
        using var culture = CultureScope.Use("en-IE");
        var stage = await RenderLinesAsync();
        await OpenMenuOfAsync(stage, "line 3");

        await ArriveAsync(stage);
        var rules = ChooseInMenuAsync(stage, "Exclude lines like this one");
        await Eventually.UntilAsync(() => stage.FindComponents<LyraJournalRules>().Count == 1);

        Assert.Equal("line 3", stage.FindComponent<LyraJournalRules>().Instance.InitialPattern);
        await Button(stage, "Close").ClickAsync(new());
        await rules;
    }

    // The element the keyboard is on is held across the arrival, as the browser holds it.
    [Fact]
    public async Task ALineThatComesIn_LeavesTheButtonsUnderTheKeyboardToTheirLine()
    {
        using var culture = CultureScope.Use("en-IE");
        var stage = await RenderLinesAsync();
        var row = RowOf(stage, "line 3");
        var view = row.QuerySelector("button[aria-label='View the line']")!;
        var menu = row.QuerySelector(".lyra-overflow-menu button")!;

        await ArriveAsync(stage);
        await menu.ClickAsync(new());
        await Eventually.UntilAsync(() => stage.FindAll("[role=menuitem]").Count == 3);
        Assert.Equal("true", RowOf(stage, "line 3").QuerySelector(".lyra-overflow-menu button")!.GetAttribute("aria-expanded"));
        await menu.ClickAsync(new());

        var entry = view.ClickAsync(new());
        await Eventually.UntilAsync(() => stage.FindComponents<LyraJournalEntryView>().Count == 1);
        Assert.Equal("line 3", stage.FindComponent<LyraJournalEntryView>().Instance.Entry.Message);
        await Button(stage, "Close").ClickAsync(new());
        await entry;
    }

    [Fact]
    public async Task TheMenuOfALineThatIsGone_IsClosed_AndNoOtherLineTakesIt()
    {
        using var culture = CultureScope.Use("en-IE");
        var stage = await RenderLinesAsync();
        await OpenMenuOfAsync(stage, "line 3");

        // Purged, with as many lines written since: every place on screen is taken by another line.
        _journal.Lines.Clear();
        _journal.Lines.AddRange(Enumerable.Range(10, 3).Select(sequence => JournalTestSource.Line(sequence)));
        _journal.Version = "2";
        _journal.Changed!();
        await Eventually.UntilAsync(() => Rows(stage) is { Length: 3 } rows && rows[0].Contains("line 12", StringComparison.Ordinal));
        await NothingEscapesAsync(stage);

        Assert.Empty(stage.FindAll("[role=menu]"));
        Assert.All(stage.FindAll(".lyra-journal__actions .lyra-overflow-menu button"), button => Assert.Equal("false", button.GetAttribute("aria-expanded")));
    }
}
