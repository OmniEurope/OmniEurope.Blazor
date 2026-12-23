using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Card = LyraEuropa.Blazor.Tests.KanbanComponentTests.Card;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// LyraKanban at its edges: no items, a card outside every column, a column removed under the card
/// being carried, cards without a label nor a key, a drag that survives an unrelated render, and the
/// script that arrives late, on a lost circuit, or after the board went.
/// </summary>
public sealed class KanbanEdgeTests : LyraBunitContext
{
    private static readonly IReadOnlyList<LyraKanbanColumn> Columns = KanbanRendering.Columns;

    private static readonly IReadOnlyList<Card> Cards = [new("A", "todo"), new("C", "doing"), new("X", "archived")];

    private readonly List<LyraKanbanMove<Card>> _moves = [];

    private IRenderedComponent<LyraKanban<Card>> RenderBoard(Action<ComponentParameterCollectionBuilder<LyraKanban<Card>>>? configure = null) =>
        this.RenderKanban(Cards, parameters =>
        {
            parameters.Add(component => component.OnItemMove, EventCallback.Factory.Create<LyraKanbanMove<Card>>(this, move => _moves.Add(move)));
            configure?.Invoke(parameters);
        });

    private static Task KeyAsync<T>(IRenderedComponent<LyraKanban<T>> board, int card, string key) =>
        board.InvokeAsync(() => board.Instance.HandleCardKeyAsync(card.ToString(System.Globalization.CultureInfo.InvariantCulture), key));

    [Fact]
    public void NullItems_DrawEmptyColumns()
    {
        var board = RenderBoard();

        board.Render(parameters => parameters.Add(component => component.Items, null));
        Assert.Empty(board.FindAll("[data-lyra-kanban-card]"));
        Assert.Equal(3, board.FindAll("section.lyra-kanban__column").Count);
    }

    [Fact]
    public async Task CardOutsideEveryColumn_CannotBePickedUp()
    {
        JSInterop.SetupModule(LyraModules.Kanban);
        var board = RenderBoard();

        await KeyAsync(board, 2, " ");

        Assert.False(board.Instance.IsGrabbing);
    }

    [Fact]
    public async Task ColumnRemovedUnderTheCarriedCard_IsNamedByItsKey_AndTheArrowsStartFromTheFirstColumn()
    {
        JSInterop.SetupModule(LyraModules.Kanban);
        var board = RenderBoard();
        await KeyAsync(board, 1, " ");

        board.Render(parameters => parameters.Add(component => component.Columns, [Columns[0], Columns[2]]));
        await KeyAsync(board, 1, "ArrowUp");
        Assert.Equal("C : colonne doing, position 1 sur 1.", board.Instance.Announcement);

        await KeyAsync(board, 1, "ArrowRight");
        Assert.Equal("C : colonne Terminé, position 1 sur 1.", board.Instance.Announcement);
    }

    [Fact]
    public async Task CardsWithoutLabelNorKey_AreNamedByTheirTextOrNothing()
    {
        JSInterop.SetupModule(LyraModules.Kanban);
        var moves = new List<LyraKanbanMove<string?>>();
        var board = Render<LyraKanban<string?>>(parameters => parameters
            .Add(component => component.Columns, Columns)
            .Add(component => component.Items, [null, "B"])
            .Add(component => component.ColumnOf, _ => "todo")
            .Add(component => component.KeyOf, _ => null!)
            .Add(component => component.ItemLabel, _ => null!)
            .Add(component => component.CardTemplate, card => builder => builder.AddContent(0, card))
            .Add(component => component.OnItemMove, EventCallback.Factory.Create<LyraKanbanMove<string?>>(this, move => moves.Add(move))));

        await KeyAsync(board, 1, " ");
        Assert.Equal("B saisie, colonne À faire, position 2 sur 2.", board.Instance.Announcement);
        await KeyAsync(board, 1, "Escape");

        await KeyAsync(board, 0, " ");
        // A refresh finds the carried card again by its key: here the card itself, null read as empty.
        board.Render(parameters => parameters.Add(component => component.Items, [null, "B"]));
        Assert.True(board.Instance.IsGrabbing);
        Assert.Equal(" saisie, colonne À faire, position 1 sur 2.", board.Instance.Announcement);
        await KeyAsync(board, 0, "ArrowDown");
        await KeyAsync(board, 0, "Enter");
        Assert.Equal(new LyraKanbanMove<string?>(null, "todo", "todo", 1), Assert.Single(moves));
    }

    [Fact]
    public async Task BoardWithoutKeys_FindsTheCarriedCardByItself()
    {
        JSInterop.SetupModule(LyraModules.Kanban);
        var board = Render<LyraKanban<Card>>(parameters => parameters
            .Add(component => component.Columns, Columns)
            .Add(component => component.Items, Cards)
            .Add(component => component.ColumnOf, card => card.Column)
            .Add(component => component.CardTemplate, card => builder => builder.AddContent(0, card.Name))
            .Add(component => component.OnItemMove, EventCallback.Factory.Create<LyraKanbanMove<Card>>(this, move => _moves.Add(move))));
        await KeyAsync(board, 1, " ");

        board.Render(parameters => parameters.Add(component => component.Items, [Cards[1], Cards[0]]));

        Assert.True(board.Instance.IsGrabbing);
        Assert.Contains("lyra-kanban__card--grabbed", board.Find("[data-lyra-kanban-card='0']").ClassList);
    }

    [Fact]
    public void DragKept_ByARenderWithTheSameItems()
    {
        var board = RenderBoard();
        board.Find("[data-lyra-kanban-card='0']").DragStart();
        board.Find("[data-lyra-kanban-column='doing'] ul").DragEnter();

        board.Render(parameters => parameters.Add(component => component.Label, "Suivi"));
        board.Find("[data-lyra-kanban-column='doing'] ul").Drop();

        Assert.Equal(new LyraKanbanMove<Card>(Cards[0], "todo", "doing", 1), Assert.Single(_moves));
    }

    [Fact]
    public async Task BoardGoneWhileItsScriptLoads_ReleasesItOnArrival_AndARenderAfterItDoesNothing()
    {
        var runtime = new ManualJSRuntime { HoldImports = true };
        Services.AddSingleton<IJSRuntime>(runtime);
        var board = RenderBoard();

        await board.Instance.DisposeAsync();
        await runtime.ReleaseHeldImportAsync();
        board.Render();

        Assert.Empty(runtime.Module.Calls);
    }

    [Fact]
    public async Task LostCircuit_WhileAttachingOrDetaching_IsIgnored()
    {
        var runtime = ManualJSRuntime.LosingTheCircuitOn("attach", "detach");
        Services.AddSingleton<IJSRuntime>(runtime);
        var board = RenderBoard();
        Assert.Equal(["attach"], runtime.Module.Calls);

        await board.Instance.DisposeAsync();

        Assert.Equal(["attach", "detach"], runtime.Module.Calls);
        Assert.False(runtime.Module.Disposal.Task.IsCompleted);
    }
}
