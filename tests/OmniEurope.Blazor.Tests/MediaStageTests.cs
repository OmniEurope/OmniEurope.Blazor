using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// <see cref="OmniMediaStage{TItem}"/> in bUnit: which item is the main one, how a click or the keyboard changes it, and the
/// markup guarantee the stage exists for (every item a direct child of one element, under a stable key, so the browser
/// keeps the elements, and what plays in them, when the main item changes). The placement itself is the style sheet's and is
/// proved in a real browser by the <c>mediastage</c> part of the scripts probe.
/// </summary>
public sealed class MediaStageTests : OmniBunitContext
{
    private static readonly string[] Names = ["Ada", "Grace", "Linus", "Margaret"];

    private readonly List<string> _raised = [];

    // Each item is a span, the stand-in for a video; the "Mute" button is the interactive content a real tile has.
    private static RenderFragment<string> Template { get; } = item => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "probe");
        builder.AddContent(2, item);
        builder.OpenElement(3, "button");
        builder.AddAttribute(4, "type", "button");
        builder.AddAttribute(5, "class", "probe-mute");
        builder.AddContent(6, "Mute");
        builder.CloseElement();
        builder.CloseElement();
    };

    private IRenderedComponent<OmniMediaStage<string>> RenderStage(IReadOnlyList<string>? items = null, Action<ComponentParameterCollectionBuilder<OmniMediaStage<string>>>? configure = null, RenderFragment<string>? template = null)
        => Render<OmniMediaStage<string>>(parameters =>
        {
            parameters.Add(stage => stage.Items, items ?? Names);
            parameters.Add(stage => stage.ItemTemplate, template ?? Template);
            parameters.Add(stage => stage.MainItemChanged, EventCallback.Factory.Create<string>(this, item => _raised.Add(item)));
            configure?.Invoke(parameters);
        });

    private static IReadOnlyList<IElement> ItemElements(IRenderedComponent<OmniMediaStage<string>> stage) => stage.FindAll(".omni-media-stage__item");

    private static string MainName(IRenderedComponent<OmniMediaStage<string>> stage) =>
        stage.Find(".omni-media-stage__item--main .probe").TextContent.Replace("Mute", string.Empty, StringComparison.Ordinal).Trim();

    private static IElement ItemOf(IRenderedComponent<OmniMediaStage<string>> stage, string name) =>
        ItemElements(stage).Single(element => element.QuerySelector(".probe")!.FirstChild!.TextContent == name);

    /// <summary>Chooses the tile <paramref name="name"/> with its select button, on the renderer's thread.</summary>
    private static Task ChooseAsync(IRenderedComponent<OmniMediaStage<string>> stage, string name) =>
        stage.InvokeAsync(() => SelectOf(stage, name).Click());

    private static IElement SelectOf(IRenderedComponent<OmniMediaStage<string>> stage, string name) =>
        ItemOf(stage, name).QuerySelector("button.omni-media-stage__select")!;

    // ----- Which item is the main one --------------------------------------------------------------------

    [Fact]
    public void TheFirstItemIsTheMainOne_AndEveryOtherItemHasAButtonToMakeItLarge()
    {
        var stage = RenderStage();

        Assert.Equal(Names.Length, ItemElements(stage).Count);
        Assert.Equal("Ada", MainName(stage));
        Assert.Single(stage.FindAll(".omni-media-stage__item--main"));
        Assert.Equal(Names.Length - 1, stage.FindAll("button.omni-media-stage__select").Count);
        Assert.Empty(stage.Find(".omni-media-stage__item--main").QuerySelectorAll(".omni-media-stage__select"));
    }

    [Fact]
    public void TheItemsStayInTheirOwnOrder_Whatever_TheMainOne()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.MainItem, "Linus"));

        Assert.Equal("Linus", MainName(stage));
        Assert.Equal(Names, ItemElements(stage).Select(element => element.QuerySelector(".probe")!.FirstChild!.TextContent).ToArray());
    }

    [Fact]
    public void MainItem_NamesTheMainItem_AndFollowsTheParentWhenItChanges()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.MainItem, "Grace"));
        Assert.Equal("Grace", MainName(stage));

        stage.Render(parameters => parameters.Add(component => component.MainItem, "Margaret"));
        Assert.Equal("Margaret", MainName(stage));
        Assert.Empty(_raised);
    }

    [Fact]
    public void AMainItemThatIsNotInTheItems_LeavesTheFirstOne()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.MainItem, "Nobody"));

        Assert.Equal("Ada", MainName(stage));
        Assert.Single(stage.FindAll(".omni-media-stage__item--main"));
    }

    [Fact]
    public void WithAKeyOf_TheMainItemIsFoundByItsKey_NotByItsReference()
    {
        var items = new[] { new Person(1, "Ada"), new Person(2, "Grace"), new Person(3, "Linus") };
        var stage = Render<OmniMediaStage<Person>>(parameters => parameters
            .Add(component => component.Items, items)
            .Add(component => component.KeyOf, person => person.Id)
            .Add(component => component.MainItem, new Person(3, "A copy of Linus"))
            .Add(component => component.ItemTemplate, person => builder => builder.AddContent(0, person.Name)));

        Assert.Equal("Linus", stage.Find(".omni-media-stage__item--main").TextContent);
    }

    // ----- Changing the main item ------------------------------------------------------------------------

    [Fact]
    public async Task ClickingAThumbnailButton_MakesItTheMainItem_AndRaisesMainItemChanged()
    {
        var stage = RenderStage();

        await ChooseAsync(stage, "Linus");

        Assert.Equal("Linus", MainName(stage));
        Assert.Equal(["Linus"], _raised);
        Assert.Empty(ItemOf(stage, "Linus").QuerySelectorAll(".omni-media-stage__select"));
        Assert.Single(ItemOf(stage, "Ada").QuerySelectorAll(".omni-media-stage__select"));
        Assert.Equal(Names.Length - 1, stage.FindAll("button.omni-media-stage__select").Count);
    }

    [Fact]
    public async Task TheChange_IsAnnouncedPolitely_WithTheNameOfTheItem()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.ItemLabel, name => $"{name} Lovelace"));

        var live = stage.Find("[role=status]");
        Assert.Equal("polite", live.GetAttribute("aria-live"));
        Assert.Equal(string.Empty, live.TextContent.Trim());

        await ChooseAsync(stage, "Grace");

        Assert.Equal("Grace Lovelace est affiché en grand", stage.Find("[role=status]").TextContent.Trim(' ', ' '));
    }

    [Fact]
    public async Task APickedMainItem_IsKept_WhenTheParentRendersAgainWithTheSameMainItem()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.MainItem, "Ada"));
        await ChooseAsync(stage, "Margaret");

        stage.Render(parameters => parameters.Add(component => component.MainItem, "Ada").Add(component => component.Label, "Call"));

        Assert.Equal("Margaret", MainName(stage));
    }

    [Fact]
    public async Task TheMainItemBinds_InBothDirections()
    {
        string? main = "Grace";
        var stage = Render<OmniMediaStage<string>>(parameters => parameters
            .Add(component => component.Items, Names)
            .Add(component => component.ItemTemplate, Template)
            .Bind(component => component.MainItem, main, value => main = value));

        Assert.Equal("Grace", MainName(stage));
        await ChooseAsync(stage, "Ada");

        Assert.Equal("Ada", main);
        Assert.Equal("Ada", MainName(stage));
    }

    // ----- Keyboard ---------------------------------------------------------------------------------------

    [Fact]
    public void EachThumbnailHasARealButton_Named_InTheTabOrder_AndNeverNestedInAnotherControl()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.ItemLabel, name => name));

        foreach (var name in Names.Skip(1))
        {
            var button = SelectOf(stage, name);
            Assert.Equal("button", button.GetAttribute("type"));
            Assert.Equal($"Afficher {name} en grand", button.GetAttribute("aria-label"));
            Assert.Null(button.GetAttribute("tabindex"));
            Assert.Null(button.GetAttribute("disabled"));
            Assert.Equal(0, button.QuerySelectorAll("button, a, input, select, textarea").Length);
            // A sibling of the content, which holds the interactive controls of the item: never one inside the other.
            Assert.Null(button.ParentElement!.QuerySelector(".omni-media-stage__content button.omni-media-stage__select"));
            Assert.Null(button.Closest(".omni-media-stage__content"));
        }

        // The controls of the content are all still there, one per item, outside the selecting buttons.
        Assert.Equal(Names.Length, stage.FindAll(".omni-media-stage__content button.probe-mute").Count);
    }

    [Fact]
    public async Task AfterAKeyboardChoice_TheFocusMovesToTheNewMainItem_WhoseButtonHasJustGone()
    {
        var stage = RenderStage();
        Assert.Equal("-1", ItemOf(stage, "Ada").GetAttribute("tabindex"));
        Assert.Null(ItemOf(stage, "Grace").GetAttribute("tabindex"));

        await ChooseAsync(stage, "Grace");

        JSInterop.VerifyFocusAsyncInvoke();
        Assert.Equal("-1", ItemOf(stage, "Grace").GetAttribute("tabindex"));
        Assert.Null(ItemOf(stage, "Ada").GetAttribute("tabindex"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4)]
    public async Task AChoiceOfTheMainItemOrOfAPositionTheListDoesNotHold_ChangesAndRaisesNothing(int index)
    {
        var stage = RenderStage();

        await stage.InvokeAsync(() => stage.Instance.SelectAsync(index));

        Assert.Equal("Ada", MainName(stage));
        Assert.Empty(_raised);
        Assert.Empty(stage.Find("[role=status]").TextContent);
        Assert.Empty(JSInterop.Invocations);
    }

    public static TheoryData<Exception> LostCircuitFailures() =>
    [
        new Microsoft.JSInterop.JSDisconnectedException("circuit perdu"),
        new TaskCanceledException("circuit perdu"),
    ];

    [Theory]
    [MemberData(nameof(LostCircuitFailures))]
    public async Task AFocusThatTheLostCircuitRefuses_DoesNotFailTheChoice(Exception failure)
    {
        JSInterop.SetupVoid("Blazor._internal.domWrapper.focus", _ => true).SetException(failure);
        var stage = RenderStage();

        await ChooseAsync(stage, "Grace");

        Assert.Equal("Grace", MainName(stage));
        Assert.Equal(["Grace"], _raised);
        Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "Blazor._internal.domWrapper.focus");
    }

    // ----- Element references when the list changes --------------------------------------------------

    private string LastFocusTarget()
    {
        var focus = JSInterop.Invocations.Where(call => call.Identifier == "Blazor._internal.domWrapper.focus").ToList();
        Assert.NotEmpty(focus);
        return ((ElementReference)focus[^1].Arguments[0]!).Id;
    }

    // bUnit writes the id of a captured reference on the element when it inserts it; read it right after that render.
    private static string ReferenceOf(IRenderedComponent<OmniMediaStage<string>> stage, string name)
    {
        var id = ItemOf(stage, name).GetAttribute("blazor:elementReference");
        Assert.False(string.IsNullOrEmpty(id));
        return id;
    }

    [Fact]
    public async Task AfterATileArrives_ChoosingTheFirstAgain_FocusesItWithoutFailing()
    {
        var stage = RenderStage(["Ada"]);
        var ada = ReferenceOf(stage, "Ada");
        stage.Render(parameters => parameters.Add(component => component.Items, ["Ada", "Grace"]));
        var grace = ReferenceOf(stage, "Grace");

        await ChooseAsync(stage, "Grace");
        Assert.Equal(grace, LastFocusTarget());
        await ChooseAsync(stage, "Ada");

        Assert.Equal("Ada", MainName(stage));
        Assert.Equal(ada, LastFocusTarget());
    }

    [Fact]
    public async Task AfterATileLeaves_ChoosingAnother_FocusesIt()
    {
        var stage = RenderStage(["Ada", "Grace", "Linus"]);
        var linus = ReferenceOf(stage, "Linus");
        stage.Render(parameters => parameters.Add(component => component.Items, ["Ada", "Linus"]));

        await ChooseAsync(stage, "Linus");

        Assert.Equal("Linus", MainName(stage));
        Assert.Equal(linus, LastFocusTarget());
    }

    [Fact]
    public async Task AnItemWithoutAKey_HasAReferenceOfItsOwn_AndTakesTheFocusWhenChosen()
    {
        var stage = RenderStage(["Ada", "Grace"], parameters => parameters.Add(component => component.KeyOf, name => name == "Grace" ? null! : name));
        var grace = ReferenceOf(stage, "Grace");

        await ChooseAsync(stage, "Grace");

        Assert.Equal("Grace", MainName(stage));
        Assert.Equal(grace, LastFocusTarget());
    }

    [Fact]
    public async Task AfterEveryTileLeft_TheNewTiles_TakeTheFocus()
    {
        var stage = RenderStage(["Ada", "Grace"]);
        stage.Render(parameters => parameters.Add(component => component.Items, Array.Empty<string>()));
        Assert.Empty(ItemElements(stage));
        stage.Render(parameters => parameters.Add(component => component.Items, ["Linus", "Margaret"]));
        var margaret = ReferenceOf(stage, "Margaret");

        await ChooseAsync(stage, "Margaret");

        Assert.Equal(margaret, LastFocusTarget());
    }

    [Fact]
    public async Task AfterTheTilesAreReordered_TheFocusGoesToTheChosenTile_NotToTheOneThatWasAtItsPlace()
    {
        var stage = RenderStage(["Ada", "Grace"]);
        var ada = ReferenceOf(stage, "Ada");
        await ChooseAsync(stage, "Grace");
        stage.Render(parameters => parameters.Add(component => component.Items, ["Grace", "Ada"]));

        await ChooseAsync(stage, "Ada");

        Assert.Equal("Ada", MainName(stage));
        Assert.Equal(ada, LastFocusTarget());
    }

    [Fact]
    public void WithoutAnItemLabel_TheButtonNamesTheItemByItsPosition()
    {
        var stage = RenderStage();

        Assert.Equal("Afficher Élément 3 en grand", SelectOf(stage, "Linus").GetAttribute("aria-label"));
    }

    // ----- Keys: the elements are kept ---------------------------------------------------------------------
    // bUnit rebuilds its own copy of the DOM at every render, so the identity of an element cannot be read from it. What is
    // observable is the component the item draws (a <video> host in a real tile): Blazor keeps it when it keeps the element
    // that carries it, and disposes it, then creates a new one, when it recreates that element.

    private static RenderFragment<string> ProbeTemplate(List<string> log) => item => builder =>
    {
        builder.OpenComponent<LifetimeProbe>(0);
        builder.AddAttribute(1, nameof(LifetimeProbe.Name), item);
        builder.AddAttribute(2, nameof(LifetimeProbe.Log), log);
        builder.CloseComponent();
    };

    [Fact]
    public async Task SwitchingTheMainItem_KeepsEveryItemsComponent_NoneIsDisposedOrCreatedAgain()
    {
        var log = new List<string>();
        var stage = RenderStage(template: ProbeTemplate(log));
        Assert.Equal(["init:Ada", "init:Grace", "init:Linus", "init:Margaret"], log);

        await ChooseAsync(stage, "Margaret");
        await ChooseAsync(stage, "Ada");
        await ChooseAsync(stage, "Grace");

        Assert.Equal("Grace", MainName(stage));
        Assert.Equal(["init:Ada", "init:Grace", "init:Linus", "init:Margaret"], log);
        // All the items are children of one element and stay in the order of the items: the role is a class, not a place.
        Assert.Equal(Names, ItemElements(stage).Select(element => element.QuerySelector(".probe")!.TextContent).ToArray());
        Assert.Single(ItemElements(stage).Select(element => element.ParentElement).Distinct());
    }

    [Fact]
    public void AnItemKeepsItsComponent_WhenTheHostReordersTheItems_AsLongAsItKeepsItsKey()
    {
        var log = new List<string>();
        var people = new[] { new Person(1, "Ada"), new Person(2, "Grace"), new Person(3, "Linus") };
        var stage = Render<OmniMediaStage<Person>>(parameters => parameters
            .Add(component => component.Items, people)
            .Add(component => component.KeyOf, person => person.Id)
            .Add(component => component.ItemTemplate, person => builder =>
            {
                builder.OpenComponent<LifetimeProbe>(0);
                builder.AddAttribute(1, nameof(LifetimeProbe.Name), person.Name);
                builder.AddAttribute(2, nameof(LifetimeProbe.Log), log);
                builder.CloseComponent();
            }));
        Assert.Equal(["init:Ada", "init:Grace", "init:Linus"], log);

        stage.Render(parameters => parameters
            .Add(component => component.Items, new[] { people[2], people[1], people[0] })
            .Add(component => component.KeyOf, person => person.Id));

        Assert.Equal(["init:Ada", "init:Grace", "init:Linus"], log);
        Assert.Equal(["Linus", "Grace", "Ada"], stage.FindAll(".omni-media-stage__item").Select(element => element.TextContent.Trim()).ToArray());
    }

    // ----- Few items ---------------------------------------------------------------------------------------

    [Fact]
    public void AloneItem_IsTheMainOne_WithNoThumbnailStrip_AndNoButton()
    {
        var stage = RenderStage(["Ada"]);

        Assert.Equal("Ada", MainName(stage));
        Assert.Contains("omni-media-stage--single", stage.Find(".omni-media-stage").ClassName, StringComparison.Ordinal);
        Assert.Empty(stage.FindAll(".omni-media-stage__select"));
        Assert.Single(ItemElements(stage));
    }

    [Fact]
    public void AStageWithoutItems_IsEmpty_ButNamed_AndRaisesNothing()
    {
        var stage = RenderStage([]);

        var root = stage.Find(".omni-media-stage");
        Assert.Contains("omni-media-stage--empty", root.ClassName, StringComparison.Ordinal);
        Assert.Equal("group", root.GetAttribute("role"));
        Assert.Equal("Scène média", root.GetAttribute("aria-label"));
        Assert.Empty(stage.FindAll(".omni-media-stage__item"));
        Assert.Empty(stage.FindAll("button"));
        Assert.Empty(_raised);
    }

    [Fact]
    public void ANullListOfItems_IsReadAsAnEmptyOne()
    {
        var stage = Render<OmniMediaStage<string>>(parameters => parameters
            .Add(component => component.Items, null!)
            .Add(component => component.ItemTemplate, Template));

        Assert.Empty(stage.FindAll(".omni-media-stage__item"));
    }

    [Fact]
    public void ARemovedMainItem_LeavesTheFirstOneAsTheMainOne()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.MainItem, "Margaret"));

        stage.Render(parameters => parameters.Add(component => component.Items, ["Ada", "Grace"]).Add(component => component.MainItem, "Margaret"));

        Assert.Equal("Ada", MainName(stage));
    }

    // ----- Grid layout -------------------------------------------------------------------------------------

    [Fact]
    public void TheSpotlight_IsTheDefaultLayout_AndCarriesNoGridClass()
    {
        var stage = RenderStage();

        Assert.Equal(OmniMediaStageLayout.Spotlight, stage.Instance.Layout);
        Assert.DoesNotContain("omni-media-stage--grid", stage.Find(".omni-media-stage").ClassName, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(2, 2, 1)]
    [InlineData(3, 3, 1)]
    [InlineData(4, 2, 2)]
    [InlineData(5, 3, 2)]
    [InlineData(6, 3, 2)]
    [InlineData(9, 3, 3)]
    [InlineData(10, 4, 3)]
    [InlineData(16, 4, 4)]
    [InlineData(17, 5, 4)]
    [InlineData(25, 5, 5)]
    [InlineData(26, 6, 5)]
    [InlineData(36, 6, 6)]
    public void InTheGrid_TheColumnsFollowTheNumberOfItems_AndNoItemIsMainOrHasAButton(int count, int columns, int rows)
    {
        var items = Enumerable.Range(1, count).Select(index => $"P{index}").ToArray();
        var stage = RenderStage(items, parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Grid));

        var root = stage.Find(".omni-media-stage");
        Assert.Contains("omni-media-stage--grid", root.ClassName, StringComparison.Ordinal);
        Assert.Contains($"omni-media-stage--columns-{columns}", root.ClassList);
        Assert.Contains($"omni-media-stage--rows-{rows}", root.ClassList);
        Assert.Equal(count, ItemElements(stage).Count);
        Assert.Empty(stage.FindAll(".omni-media-stage__item--main"));
        Assert.Empty(stage.FindAll(".omni-media-stage__select"));
        Assert.Empty(stage.FindAll(".omni-media-stage__badge"));
        Assert.All(ItemElements(stage), item => Assert.False(item.HasAttribute("tabindex")));
        // The content keeps its own controls, in the tab order.
        Assert.Equal(count, stage.FindAll("button.probe-mute").Count);
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(3, 2)]
    [InlineData(6, 1)]
    public void Columns_ChoosesTheColumnsOfTheGrid_AndTheRowsFollow(int columns, int rows)
    {
        var stage = RenderStage(configure: parameters => parameters
            .Add(component => component.Layout, OmniMediaStageLayout.Grid)
            .Add(component => component.Columns, columns));

        var classes = stage.Find(".omni-media-stage").ClassList;
        Assert.Contains($"omni-media-stage--columns-{columns}", classes);
        Assert.Contains($"omni-media-stage--rows-{rows}", classes);
    }

    [Fact]
    public void BeyondSixRows_TheGridSaysSo_SoThatTheFramesKeepTheWidthOfTheirColumn()
    {
        var items = Enumerable.Range(1, 7).Select(index => $"P{index}").ToArray();
        var stage = RenderStage(items, parameters => parameters
            .Add(component => component.Layout, OmniMediaStageLayout.Grid)
            .Add(component => component.Columns, 1));

        Assert.Contains("omni-media-stage--rows-many", stage.Find(".omni-media-stage").ClassList);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public void ColumnsOutsideOneToSix_AreRefused(int columns)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderStage(configure: parameters => parameters
            .Add(component => component.Layout, OmniMediaStageLayout.Grid)
            .Add(component => component.Columns, columns)));
    }

    [Fact]
    public void Columns_IsIgnoredByTheSpotlight()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.Columns, 3));

        Assert.DoesNotContain("omni-media-stage--columns-", stage.Find(".omni-media-stage").ClassName, StringComparison.Ordinal);
        Assert.Equal("Ada", MainName(stage));
    }

    [Fact]
    public async Task SwitchingSpotlightAndGrid_KeepsEveryItemsComponent_AndTheMainItem()
    {
        var log = new List<string>();
        var stage = RenderStage(template: ProbeTemplate(log));
        await ChooseAsync(stage, "Linus");

        stage.Render(parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Grid));
        Assert.Empty(stage.FindAll(".omni-media-stage__item--main"));
        Assert.Empty(stage.FindAll(".omni-media-stage__select"));

        stage.Render(parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Spotlight));
        Assert.Equal("Linus", MainName(stage));
        Assert.Equal(Names.Length - 1, stage.FindAll("button.omni-media-stage__select").Count);

        stage.Render(parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Grid));
        stage.Render(parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Spotlight));

        // No item component was disposed or created again, and the items stay children of one element, in their order
        // (the identity of the DOM elements is the browser probe's).
        Assert.Equal(["init:Ada", "init:Grace", "init:Linus", "init:Margaret"], log);
        Assert.Equal(Names, ItemElements(stage).Select(element => element.QuerySelector(".probe")!.TextContent).ToArray());
        Assert.Single(ItemElements(stage).Select(element => element.ParentElement).Distinct());
        Assert.Equal(["Linus"], _raised);
    }

    [Fact]
    public async Task InTheGrid_AChoiceThatArrivesLate_ChangesAndRaisesNothing()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Grid));

        await stage.InvokeAsync(() => stage.Instance.SelectAsync(2));

        Assert.Empty(_raised);
        stage.Render(parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Spotlight));
        Assert.Equal("Ada", MainName(stage));
    }

    [Fact]
    public void TheGridMarkup_HasNoInlineStyle()
    {
        var stage = RenderStage(configure: parameters => parameters.Add(component => component.Layout, OmniMediaStageLayout.Grid));

        Assert.DoesNotContain("style=", stage.Markup, StringComparison.OrdinalIgnoreCase);
    }

    // ----- Markup ------------------------------------------------------------------------------------------

    [Fact]
    public void Label_NamesTheStage_AndTheClassAndTheAdditionalAttributesLandOnTheRootElement()
    {
        var stage = RenderStage(configure: parameters => parameters
            .Add(component => component.Label, "Standup")
            .Add(component => component.Id, "call")
            .Add(component => component.Class, "mine")
            .AddUnmatched("data-probe", "yes"));

        var root = stage.Find("#call");
        Assert.Equal("Standup", root.GetAttribute("aria-label"));
        Assert.Contains("mine", root.ClassName, StringComparison.Ordinal);
        Assert.Contains("omni-media-stage", root.ClassName, StringComparison.Ordinal);
        Assert.Equal("yes", root.GetAttribute("data-probe"));
    }

    [Fact]
    public void TheMarkup_HasNoInlineStyle()
    {
        var stage = RenderStage();

        Assert.DoesNotContain("style=", stage.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WithoutAnItemTemplate_TheStageRefusesToRender()
    {
        Assert.Throws<ArgumentNullException>(() => Render<OmniMediaStage<string>>(parameters => parameters.Add(component => component.Items, Names)));
    }

    private sealed record Person(int Id, string Name);

    /// <summary>Stands for the component of a real tile that owns a video: it logs its creation and its disposal.</summary>
    private sealed class LifetimeProbe : ComponentBase, IDisposable
    {
        [Parameter]
        public string Name { get; set; } = string.Empty;

        private string _born = string.Empty;

        [Parameter]
        public List<string> Log { get; set; } = [];

        public void Dispose() => Log.Add($"dispose:{Name}");

        protected override void OnInitialized()
        {
            // Like a stream attached once to a video: what it shows is what it was created with, whatever it is given later.
            _born = Name;
            Log.Add($"init:{Name}");
        }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "probe");
            builder.AddContent(2, _born);
            builder.CloseElement();
        }
    }
}
