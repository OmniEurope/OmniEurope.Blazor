namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A scene of one large main item and a strip of thumbnails, or of every item at the same size in a grid
/// (<see cref="Layout"/>), for a video call or a shared screen: the items are
/// whatever <see cref="ItemTemplate"/> draws (a video tile, a picture, a card), the stage only places them.
/// </summary>
/// <remarks>
/// <para>
/// The first item is the main one unless <see cref="MainItem"/> names another. A thumbnail becomes the main item
/// with a click on its picture or, from the keyboard, with its own button (named "Show … large", reachable with Tab,
/// activated with Enter or Space); the change is raised through <see cref="MainItemChanged"/> and announced politely.
/// The button is a sibling of the thumbnail's content, never nested in it, and the interactive controls the content
/// draws (buttons, links, fields) keep their own clicks.
/// </para>
/// <para>
/// Every item is a direct child of one element, under a stable key, whatever its role: the main item is placed by
/// the style sheet, not by the markup. Switching the main item therefore moves the existing elements instead of
/// recreating them, and a <c>&lt;video&gt;</c> inside an item keeps playing. That holds as long as an item keeps its
/// key (see <see cref="KeyOf"/>); two items with the same key are an error of Blazor.
/// </para>
/// <para>
/// The layout follows the width of the stage itself (container queries), not that of the window. Wide (from 40rem):
/// the main item on the left at 16:9 (never taller than 40rem, <c>--lyra-media-stage-main-max-height</c>) and the
/// thumbnails in a column on the right, scrolling when they do not fit the height of the main item. Narrow: the main
/// item on top and the thumbnails in a single row below, scrolling sideways. A thumbnail keeps a 16:9 frame; the
/// content of an item fills its frame. With a single item there is no thumbnail strip, and with no item the stage is
/// empty: its element is drawn, with its accessible name, and shows nothing.
/// </para>
/// </remarks>
/// <typeparam name="TItem">The type of the items.</typeparam>
public partial class LyraMediaStage<TItem>
{
    // The style sheet holds a class per row count up to this one (lyra-media-stage--rows-N); beyond, rows-many.
    private const int MaxCappedRows = 6;

    private readonly struct Entry(TItem item, object key)
    {
        public TItem Item { get; } = item;
        public object Key { get; } = key;
    }

    private Entry[] _entries = [];
    // By key, never by position: Blazor captures a reference when it inserts the element and keeps it while the same
    // key keeps the element, so a reference held by position would go stale (or empty) when the list grows, shrinks
    // or is reordered.
    private readonly Dictionary<object, ElementReference> _itemElements = [];
    private static readonly object NullKey = new();
    private bool _focusMain;
    private int _mainIndex = -1;
    private TItem? _selected;
    private TItem? _hostMain;
    private bool _parametersSeen;
    private string _announcement = string.Empty;
    private bool _announceToggle;

    /// <summary>
    /// The items, in the order the keyboard visits them (the main item is where it is in this list, drawn large).
    /// Required; a null list is read as an empty one, and an empty stage is drawn empty.
    /// </summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>Draws an item, whether it is the main one or a thumbnail; it fills the frame the stage gives it. Required.</summary>
    [Parameter, EditorRequired]
    public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>
    /// A stable identity for an item, used as its <c>@key</c>, so an item keeps its element (and what runs in it)
    /// when the main item changes or the items are refreshed. Null uses the item itself. Keys must be unique among
    /// the items.
    /// </summary>
    [Parameter]
    public Func<TItem, object>? KeyOf { get; set; }

    /// <summary>
    /// How the button of a thumbnail and the announcement name an item (a participant's name); null, or a blank
    /// result, names it by its position ("Item 3").
    /// </summary>
    [Parameter]
    public Func<TItem, string>? ItemLabel { get; set; }

    /// <summary>
    /// The item shown large. Null, or an item that is not in <see cref="Items"/> (compared by <see cref="KeyOf"/>
    /// when it is set), leaves the first item as the main one. The stage also keeps the choice a click made: a parent
    /// that does not bind this parameter does not take it back, and a parent that sets it to another value moves the
    /// main item.
    /// </summary>
    [Parameter]
    public TItem? MainItem { get; set; }

    /// <summary>Raised with the item a click or the keyboard made the main one, once it is the main one.</summary>
    [Parameter]
    public EventCallback<TItem> MainItemChanged { get; set; }

    /// <summary>The accessible name of the stage; the localized "Media stage" when empty.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// How the items are placed: <see cref="LyraMediaStageLayout.Spotlight"/> (the default), one large main item and a
    /// strip of thumbnails, or <see cref="LyraMediaStageLayout.Grid"/>, every item at the same size. Switching changes
    /// classes only: every item keeps its element, and a <c>&lt;video&gt;</c> in it keeps playing.
    /// </summary>
    [Parameter]
    public LyraMediaStageLayout Layout { get; set; } = LyraMediaStageLayout.Spotlight;

    /// <summary>
    /// The number of columns of the <see cref="LyraMediaStageLayout.Grid"/> layout, from 1 to 6; the rows follow from the
    /// number of items. Null, the default, chooses from the number of items: as many columns as items up to three, two
    /// for four (two by two), three from five to nine, then four, five and six. Ignored by the spotlight layout.
    /// </summary>
    [Parameter]
    public int? Columns { get; set; }

    private bool IsGrid => Layout == LyraMediaStageLayout.Grid;

    /// <summary>The classes of the root element: the layout, and for the grid its columns and rows.</summary>
    private string RootClass()
    {
        var count = _entries.Length;
        var state = count == 1 ? "lyra-media-stage--single" : count == 0 ? "lyra-media-stage--empty" : null;
        if (!IsGrid)
        {
            return Css("lyra-media-stage", state);
        }

        var columns = GridColumns(count);
        var rows = Math.Max(1, (count + columns - 1) / columns);
        // Up to six rows the frames shrink to fit the height cap; beyond, they keep the width of their column.
        var rowsClass = rows <= MaxCappedRows
            ? "lyra-media-stage--rows-" + rows.ToString(CultureInfo.InvariantCulture)
            : "lyra-media-stage--rows-many";
        return Css(
            "lyra-media-stage",
            state,
            "lyra-media-stage--grid",
            "lyra-media-stage--columns-" + columns.ToString(CultureInfo.InvariantCulture),
            rowsClass);
    }

    // Automatic columns: up to three tiles side by side, then the smallest square that holds them (2 x 2 for 4,
    // 3 x 3 up to 9, 4 x 4 up to 16, 5 x 5 up to 25), never more than the grid's six columns.
    private int GridColumns(int count) => Columns ?? (count <= 3
        ? Math.Max(count, 1)
        : Math.Min((int)Math.Ceiling(Math.Sqrt(count)), LyraTileGrid.MaxColumns));

    /// <summary>
    /// Takes the items and the main item. The main item is the one <see cref="MainItem"/> names, taken again only
    /// when the parent gives it a new value; if it is not among the items, the first one.
    /// </summary>
    /// <exception cref="ArgumentNullException"><see cref="ItemTemplate"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="Columns"/> is set and not between 1 and 6.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentNullException.ThrowIfNull(ItemTemplate);
        if (Columns is < 1 or > LyraTileGrid.MaxColumns)
        {
            throw new ArgumentOutOfRangeException(nameof(Columns), Columns, "A media stage grid has between 1 and 6 columns.");
        }

        var items = Items ?? [];
        _entries = new Entry[items.Count];
        for (var index = 0; index < _entries.Length; index++)
        {
            var item = items[index];
            _entries[index] = new Entry(item, KeyOf is null ? item! : KeyOf(item));
        }

        // An element whose key left the list is gone with it; its reference is dropped.
        if (_itemElements.Count > 0)
        {
            var keys = _entries.Select(entry => ReferenceKey(entry.Key)).ToHashSet();
            foreach (var key in _itemElements.Keys.ToList())
            {
                if (!keys.Contains(key))
                {
                    _itemElements.Remove(key);
                }
            }
        }

        // The host's value is taken when it changes; a choice the stage made stays until the host says otherwise.
        if (!_parametersSeen || !EqualityComparer<TItem>.Default.Equals(MainItem, _hostMain))
        {
            _selected = MainItem;
            _hostMain = MainItem;
            _parametersSeen = true;
        }

        _mainIndex = _entries.Length == 0 ? -1 : Math.Max(0, IndexOf(_selected));
    }

    private int IndexOf(TItem? item)
    {
        if (item is null)
        {
            return -1;
        }

        for (var index = 0; index < _entries.Length; index++)
        {
            var same = KeyOf is null
                ? EqualityComparer<TItem>.Default.Equals(_entries[index].Item, item)
                : Equals(_entries[index].Key, KeyOf(item));
            if (same)
            {
                return index;
            }
        }

        return -1;
    }

    // A null item (or a null key from KeyOf) cannot index a dictionary; it gets a key of its own.
    private static object ReferenceKey(object? key) => key ?? NullKey;

    private string NameOf(int index)
    {
        var name = ItemLabel?.Invoke(_entries[index].Item);
        return string.IsNullOrWhiteSpace(name) ? Localize("MediaStageItem", index + 1) : name;
    }

    /// <summary>
    /// Makes the item at <paramref name="index"/> the main one. A choice that arrives for the item already shown large, or for a
    /// position the list no longer holds (a second click on a thumbnail the browser had not yet seen replaced), changes nothing.
    /// </summary>
    /// <param name="index">The position of the chosen item in <see cref="Items"/>.</param>
    internal async Task SelectAsync(int index)
    {
        if (IsGrid || index == _mainIndex || index < 0 || index >= _entries.Length)
        {
            return;
        }

        var item = _entries[index].Item;
        _selected = item;
        _mainIndex = index;
        _focusMain = true;
        Announce(Localize("MediaStageShownLarge", NameOf(index)));
        await MainItemChanged.InvokeAsync(item);
    }

    /// <summary>
    /// Gives the focus to the new main item once it is drawn: the button that was activated has just left its
    /// thumbnail (the main item has none), and a keyboard user would otherwise lose their place. A lost circuit is
    /// ignored.
    /// </summary>
    /// <param name="firstRender">Whether this is the first render.</param>
    /// <returns>The task of the focus.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusMain)
        {
            return;
        }

        _focusMain = false;
        // A reference not captured yet (the element is not drawn) has no context: there is nothing to focus.
        if (_mainIndex >= 0 && _mainIndex < _entries.Length
            && _itemElements.TryGetValue(ReferenceKey(_entries[_mainIndex].Key), out var element)
            && element.Context is not null)
        {
            try
            {
                // A lost circuit leaves nothing to focus.
                _ = await ScriptCall.RunAsync(() => element.FocusAsync().AsTask());
            }
            catch (TaskCanceledException exception)
            {
                // The page unloading cut the call: there is nothing to focus.
                Log.LogDebug(exception, "The main media item was not focused: the page is unloading.");
            }
        }
    }

    /// <summary>
    /// Sets the live region. A repeated message gets a trailing no-break space in turn, so it is a new text and is
    /// read again.
    /// </summary>
    private void Announce(string message)
    {
        _announceToggle = !_announceToggle;
        _announcement = _announceToggle ? message : message + ' ';
    }
}
