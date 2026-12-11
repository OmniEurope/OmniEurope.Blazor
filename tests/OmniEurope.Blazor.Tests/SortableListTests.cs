using Bunit;
using Microsoft.AspNetCore.Components;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// <see cref="OmniSortableList{TItem}"/> and <see cref="OmniDropZone"/> in bUnit. The keys, presses and pointer drags
/// reach .NET through <c>omni-sortable.js</c>; here they are sent through the same bridge interface the script calls, so
/// the keyboard carry, the pointer drag, the selection, the drop zones and the announcements are covered. The script
/// itself (where an item would land, long press, zones under the pointer) is covered by tests/js/sortable.test.mjs.
/// </summary>
public sealed class SortableListTests : OmniBunitContext
{
    private const string ModulePath = OmniModules.Sortable;

    private static readonly IReadOnlyList<string> Letters = ["A", "B", "C", "D"];

    private static readonly string[] Zones = ["album", "archive"];

    private static readonly string[] ZoneLabels = ["Album", "Archive"];

    private readonly List<OmniSortableMove<string>> _moves = [];
    private readonly List<OmniSortableDrop<string>> _drops = [];
    private readonly List<IReadOnlyList<string>> _selections = [];

    [Fact]
    public void List_IsANamedListbox_OfFocusableOptions_DescribedByTheInstructions()
    {
        var list = RenderList();

        var box = list.Find("ul");
        Assert.Equal("listbox", box.GetAttribute("role"));
        Assert.Equal("Liste à réordonner", box.GetAttribute("aria-label"));
        Assert.Equal("vertical", box.GetAttribute("aria-orientation"));
        Assert.Equal("list", list.Find(".omni-sortable").GetAttribute("data-omni-sortable-layout"));
        Assert.Equal("true", list.Find(".omni-sortable").GetAttribute("data-omni-sortable-movable"));
        var options = list.FindAll("li");
        Assert.Equal(["A", "B", "C", "D"], options.Select(option => option.TextContent));
        Assert.All(options, option =>
        {
            Assert.Equal("option", option.GetAttribute("role"));
            Assert.Equal("0", option.GetAttribute("tabindex"));
            Assert.Null(option.GetAttribute("aria-selected"));
        });
        var help = list.Find($"#{options[0].GetAttribute("aria-describedby")}");
        Assert.StartsWith("Espace ou Entrée pour saisir l'élément", help.TextContent, StringComparison.Ordinal);
        Assert.Equal("polite", list.Find("[role=status]").GetAttribute("aria-live"));
        Assert.DoesNotContain("style=", list.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Grid_LaysTilesOut_AndALabelReplacesTheDefaultName()
    {
        var list = RenderList(parameters => parameters
            .Add(component => component.Layout, OmniSortableLayout.Grid)
            .Add(component => component.Label, "Photos")
            .Add(component => component.Group, "pictures"));

        var root = list.Find(".omni-sortable");
        Assert.Contains("omni-sortable--grid", root.ClassList);
        Assert.Equal("grid", root.GetAttribute("data-omni-sortable-layout"));
        Assert.Equal("pictures", root.GetAttribute("data-omni-sortable-group"));
        Assert.Equal("Photos", list.Find("ul").GetAttribute("aria-label"));
        Assert.Null(list.Find("ul").GetAttribute("aria-orientation"));
    }

    [Fact]
    public async Task WithoutHandlers_TheListIsReadOnly_AndAKeyPicksNothingUp()
    {
        var list = Render<OmniSortableList<string>>(parameters => parameters
            .Add(component => component.Items, Letters)
            .Add(component => component.ItemTemplate, Template));

        Assert.Contains("omni-sortable--readonly", list.Find(".omni-sortable").ClassList);
        Assert.Null(list.Find(".omni-sortable").GetAttribute("data-omni-sortable-movable"));
        Assert.Equal(string.Empty, list.Find(".omni-visually-hidden").TextContent);
        await KeyAsync(list, 0, " ");
        Assert.False(list.Instance.IsCarrying);
    }

    [Fact]
    public void ItemTemplate_IsRequired()
    {
        Assert.Throws<ArgumentNullException>(() => Render<OmniSortableList<string>>(parameters => parameters
            .Add(component => component.Items, Letters)));
    }

    [Fact]
    public async Task Keyboard_PicksAnItemUp_CarriesItDown_AndDropsIt_ThroughOnItemsMove()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList();

        await KeyAsync(list, 0, " ");
        Assert.True(list.Instance.IsCarrying);
        Assert.Equal("true", list.Find(".omni-sortable").GetAttribute("data-omni-sortable-carrying"));
        Assert.Contains("omni-sortable__item--grabbed", Item(list, 0).ClassList);
        Assert.Equal("A saisi, position 1 sur 4.", list.Instance.Announcement);

        await KeyAsync(list, 0, "ArrowDown");
        await KeyAsync(list, 0, "ArrowDown");
        Assert.Equal(["B", "C", "A", "D"], Drawn(list));
        Assert.Equal("Position 3 sur 4.", list.Instance.Announcement);

        await KeyAsync(list, 0, "ArrowUp");
        await KeyAsync(list, 0, "Enter");
        Assert.False(list.Instance.IsCarrying);
        Assert.Equal("Déposé, position 2 sur 4.", list.Instance.Announcement);
        var move = Assert.Single(_moves);
        Assert.Equal(["A"], move.Items);
        Assert.Equal(1, move.Index);
        Assert.Equal(["B", "A", "C", "D"], move.ApplyTo(Letters));
    }

    [Fact]
    public async Task Escape_PutsTheItemBack_WithoutAnyEvent()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList();

        await KeyAsync(list, 1, "Enter");
        await KeyAsync(list, 1, "ArrowDown");
        await KeyAsync(list, 1, "Escape");

        Assert.False(list.Instance.IsCarrying);
        Assert.Equal(["A", "B", "C", "D"], Drawn(list));
        Assert.Equal("Déplacement annulé.", list.Instance.Announcement);
        Assert.Empty(_moves);
    }

    [Fact]
    public async Task ADropWhereTheItemWas_RaisesNoMove()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList();

        await KeyAsync(list, 2, " ");
        await KeyAsync(list, 2, "ArrowDown");
        await KeyAsync(list, 2, "ArrowUp");
        await KeyAsync(list, 2, " ");

        Assert.Empty(_moves);
        Assert.Equal("Déposé, position 3 sur 4.", list.Instance.Announcement);
    }

    [Fact]
    public async Task InAGrid_UpAndDown_MoveByARow_AndTheEndsHold()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList(parameters => parameters.Add(component => component.Layout, OmniSortableLayout.Grid));

        await KeyAsync(list, 0, " ");
        await KeyAsync(list, 0, "ArrowDown", columns: 2);
        Assert.Equal(["B", "C", "A", "D"], Drawn(list));
        await KeyAsync(list, 0, "ArrowDown", columns: 2);
        Assert.Equal(["B", "C", "D", "A"], Drawn(list));
        await KeyAsync(list, 0, "ArrowUp", columns: 2);
        await KeyAsync(list, 0, "ArrowLeft", columns: 2);
        Assert.Equal(["A", "B", "C", "D"], Drawn(list));
        await KeyAsync(list, 0, "ArrowLeft", columns: 2);
        Assert.Equal("Position 1 sur 4.", list.Instance.Announcement);
    }

    [Fact]
    public async Task PastTheLastPlace_TheKeyboardReachesTheZones_AndDropsOnOne()
    {
        var module = JSInterop.SetupModule(ModulePath);
        var list = RenderList(parameters => parameters.Add(component => component.Group, "letters"));

        await KeyAsync(list, 3, " ");
        await KeyAsync(list, 3, "ArrowDown", zones: true);
        Assert.Equal("Au-dessus de Album.", list.Instance.Announcement);
        Assert.Equal(["A", "B", "C", "D"], Drawn(list));
        await KeyAsync(list, 3, "ArrowDown", zones: true);
        await KeyAsync(list, 3, "ArrowDown", zones: true);
        Assert.Equal("Au-dessus de Archive.", list.Instance.Announcement);
        await KeyAsync(list, 3, "ArrowUp", zones: true);
        await KeyAsync(list, 3, "Enter", zones: true);

        var drop = Assert.Single(_drops);
        Assert.Equal(["D"], drop.Items);
        Assert.Equal("album", drop.Zone);
        Assert.Empty(_moves);
        Assert.Equal("Déposé sur Album.", list.Instance.Announcement);
        var marks = module.Invocations.Where(call => call.Identifier == "markZone").Select(call => call.Arguments[1] as string).ToList();
        Assert.Equal(["album", "archive", "album", null], marks);
    }

    [Fact]
    public async Task Selection_FollowsClicksControlAndShift_AndIsReported()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList(selectable: true);

        Assert.Equal("true", list.Find("ul").GetAttribute("aria-multiselectable"));
        Assert.All(list.FindAll("li"), option => Assert.Equal("false", option.GetAttribute("aria-selected")));
        Assert.EndsWith("Ctrl et Espace sélectionnent ou désélectionnent l'élément.", list.Find(".omni-visually-hidden").TextContent, StringComparison.Ordinal);

        await PressAsync(list, 1, toggle: false, range: false);
        await PressAsync(list, 3, toggle: true, range: false);
        Assert.Equal(["B", "D"], _selections[^1]);
        Assert.Equal("true", Item(list, 3).GetAttribute("aria-selected"));
        Assert.Contains("omni-sortable__item--selected", Item(list, 1).ClassList);
        Assert.Equal("Éléments sélectionnés : 2.", list.Instance.Announcement);

        await PressAsync(list, 0, toggle: false, range: true);
        Assert.Equal(["A", "B", "C", "D"], _selections[^1]);
        await PressAsync(list, 2, toggle: false, range: false);
        Assert.Equal(["C"], _selections[^1]);
        await KeyAsync(list, 2, "Toggle");
        Assert.Empty(_selections[^1]);
    }

    [Fact]
    public async Task ASelectedItem_CarriesTheWholeSelection_AsOneBlock()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList(selectable: true);
        await PressAsync(list, 0, toggle: true, range: false);
        await PressAsync(list, 2, toggle: true, range: false);

        await KeyAsync(list, 2, " ");
        Assert.Equal("Éléments saisis : 2, position 2 sur 3.", list.Instance.Announcement);
        Assert.Equal(["B", "A", "C", "D"], Drawn(list));
        Assert.Equal("2", list.Find(".omni-sortable__count").TextContent);
        Assert.Contains("omni-sortable__item--carried", Item(list, 0).ClassList);

        await KeyAsync(list, 2, "ArrowDown");
        await KeyAsync(list, 2, "ArrowDown");
        await KeyAsync(list, 2, " ");
        var move = Assert.Single(_moves);
        Assert.Equal(["A", "C"], move.Items);
        Assert.Equal(2, move.Index);
        Assert.Equal(["B", "D", "A", "C"], move.ApplyTo(Letters));
    }

    [Fact]
    public async Task Pointer_DragsAnItem_WhereTheScriptSaysItWouldLand()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList();
        var bridge = (ISortableBridgeHost)list.Instance;

        await list.InvokeAsync(() => bridge.HandleDragStartAsync(1));
        Assert.Contains("omni-sortable__item--lifted", Item(list, 1).ClassList);
        Assert.Null(list.Find(".omni-sortable").GetAttribute("data-omni-sortable-carrying"));
        await list.InvokeAsync(() => bridge.HandleDragPlaceAsync(3));
        Assert.Equal(["A", "C", "D", "B"], Drawn(list));

        // A key while the pointer carries is ignored: the pointer owns the move.
        await KeyAsync(list, 1, "Escape");
        Assert.True(list.Instance.IsCarrying);

        await list.InvokeAsync(() => bridge.HandleDragEndAsync(true));
        var move = Assert.Single(_moves);
        Assert.Equal(["B"], move.Items);
        Assert.Equal(3, move.Index);
    }

    [Fact]
    public async Task Pointer_OverAZone_DrawsTheListAsItWas_AndDropsOnTheZone()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList(parameters => parameters.Add(component => component.Group, "letters"));
        var bridge = (ISortableBridgeHost)list.Instance;

        await list.InvokeAsync(() => bridge.HandleDragStartAsync(0));
        await list.InvokeAsync(() => bridge.HandleDragPlaceAsync(2));
        await list.InvokeAsync(() => bridge.HandleDragZoneAsync("archive", "Archive"));
        Assert.Equal(["A", "B", "C", "D"], Drawn(list));
        await list.InvokeAsync(() => bridge.HandleDragEndAsync(true));

        var drop = Assert.Single(_drops);
        Assert.Equal(["A"], drop.Items);
        Assert.Equal("archive", drop.Zone);
        Assert.Empty(_moves);
    }

    [Fact]
    public async Task Pointer_Cancelled_OrOutOfRange_ChangesNothing()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList();
        var bridge = (ISortableBridgeHost)list.Instance;

        await list.InvokeAsync(() => bridge.HandleDragStartAsync(9));
        Assert.False(list.Instance.IsCarrying);
        await list.InvokeAsync(() => bridge.HandleDragStartAsync(0));
        await list.InvokeAsync(() => bridge.HandleDragPlaceAsync(99));
        Assert.Equal(["B", "C", "D", "A"], Drawn(list));
        await list.InvokeAsync(() => bridge.HandleDragEndAsync(false));

        Assert.False(list.Instance.IsCarrying);
        Assert.Equal(["A", "B", "C", "D"], Drawn(list));
        Assert.Empty(_moves);
        Assert.Equal("Déplacement annulé.", list.Instance.Announcement);
    }

    [Fact]
    public async Task ADropOnAZone_NobodyListensTo_LeavesTheItemsWhereTheyWere()
    {
        JSInterop.SetupModule(ModulePath);
        var list = Render<OmniSortableList<string>>(parameters => parameters
            .Add(component => component.Items, Letters)
            .Add(component => component.ItemTemplate, Template)
            .Add(component => component.OnItemsMove, EventCallback.Factory.Create<OmniSortableMove<string>>(this, _moves.Add)));
        var bridge = (ISortableBridgeHost)list.Instance;

        await list.InvokeAsync(() => bridge.HandleDragStartAsync(0));
        await list.InvokeAsync(() => bridge.HandleDragZoneAsync("album", "Album"));
        await list.InvokeAsync(() => bridge.HandleDragEndAsync(true));

        Assert.Empty(_moves);
        Assert.Equal("Déplacement annulé.", list.Instance.Announcement);
    }

    [Fact]
    public async Task NewItems_EndTheCarry()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList();
        await KeyAsync(list, 0, " ");

        list.Render(parameters => parameters.Add(component => component.Items, ["D", "C", "B", "A"]));

        Assert.False(list.Instance.IsCarrying);
        Assert.Equal(["D", "C", "B", "A"], Drawn(list));
    }

    [Fact]
    public async Task AfterDisposal_NothingIsRaised()
    {
        JSInterop.SetupModule(ModulePath);
        var list = RenderList();
        var bridge = (ISortableBridgeHost)list.Instance;
        await list.Instance.DisposeAsync();

        await list.InvokeAsync(() => bridge.HandleDragStartAsync(0));
        await KeyAsync(list, 0, " ");

        Assert.False(list.Instance.IsCarrying);
    }

    [Fact]
    public void DropZone_CarriesItsGroupKeyAndLabel_AndShowsTheLabelByDefault()
    {
        var zone = Render<OmniDropZone>(parameters => parameters
            .Add(component => component.Group, "letters")
            .Add(component => component.Key, "album")
            .Add(component => component.Label, "Album")
            .Add(component => component.Id, "zone"));

        var root = zone.Find(".omni-drop-zone");
        Assert.Equal("zone", root.Id);
        Assert.Equal("group", root.GetAttribute("role"));
        Assert.Equal("Album", root.GetAttribute("aria-label"));
        Assert.Equal("album", root.GetAttribute("data-omni-drop-zone"));
        Assert.Equal("letters", root.GetAttribute("data-omni-drop-group"));
        Assert.Equal("Album", root.GetAttribute("data-omni-drop-label"));
        Assert.Equal("Album", zone.Find(".omni-drop-zone__label").TextContent);
    }

    [Fact]
    public void DropZone_RefusesAnEmptyGroupKeyOrLabel()
    {
        Assert.Throws<ArgumentException>(() => Render<OmniDropZone>(parameters => parameters
            .Add(component => component.Key, "a").Add(component => component.Label, "A")));
        Assert.Throws<ArgumentException>(() => Render<OmniDropZone>(parameters => parameters
            .Add(component => component.Group, "g").Add(component => component.Label, "A")));
        Assert.Throws<ArgumentException>(() => Render<OmniDropZone>(parameters => parameters
            .Add(component => component.Group, "g").Add(component => component.Key, "a")));
    }

    [Fact]
    public void ApplyTo_PutsTheItemsBackTogether_AtAClampedPlace()
    {
        Assert.Equal(["B", "D", "A", "C"], new OmniSortableMove<string>(["C", "A"], 9).ApplyTo(Letters));
        Assert.Equal(["A", "C", "B", "D"], new OmniSortableMove<string>(["A", "C"], -1).ApplyTo(Letters));
        Assert.Throws<ArgumentNullException>(() => new OmniSortableMove<string>(["A"], 0).ApplyTo(null!));
    }

    private IRenderedComponent<OmniSortableList<string>> RenderList(
        Action<ComponentParameterCollectionBuilder<OmniSortableList<string>>>? extra = null, bool selectable = false) =>
        Render<OmniSortableList<string>>(parameters =>
        {
            parameters
                .Add(component => component.Items, Letters)
                .Add(component => component.ItemTemplate, Template)
                .Add(component => component.OnItemsMove, EventCallback.Factory.Create<OmniSortableMove<string>>(this, _moves.Add))
                .Add(component => component.OnDropToZone, EventCallback.Factory.Create<OmniSortableDrop<string>>(this, _drops.Add));
            if (selectable)
            {
                parameters.Add(component => component.SelectedItemsChanged,
                    EventCallback.Factory.Create<IReadOnlyList<string>>(this, _selections.Add));
            }

            extra?.Invoke(parameters);
        });

    private static RenderFragment Template(string item) => builder => builder.AddContent(0, item);

    private static Task KeyAsync(IRenderedComponent<OmniSortableList<string>> list, int index, string key, int columns = 1, bool zones = false) =>
        list.InvokeAsync(() => ((ISortableBridgeHost)list.Instance).HandleItemKeyAsync(index, key, columns, zones ? Zones : [], zones ? ZoneLabels : []));

    private static Task PressAsync(IRenderedComponent<OmniSortableList<string>> list, int index, bool toggle, bool range) =>
        list.InvokeAsync(() => ((ISortableBridgeHost)list.Instance).HandleItemPressAsync(index, toggle, range));

    private static AngleSharp.Dom.IElement Item(IRenderedComponent<OmniSortableList<string>> list, int index) =>
        list.Find($"[data-omni-sortable-item='{index}']");

    private static List<string> Drawn(IRenderedComponent<OmniSortableList<string>> list) =>
        [.. list.FindAll("li").Select(option => option.TextContent.Trim()).Select(text => text[..1])];
}
