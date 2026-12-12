namespace OmniEurope.Blazor.Components;

/// <summary>
/// Items in a list or a grid of tiles that the reader puts in another order, one at a time or several selected together,
/// with the mouse, a finger, a pen or entirely from the keyboard, and can drop on an <see cref="OmniDropZone"/>.
/// </summary>
/// <remarks>
/// <para>
/// The list never changes <see cref="Items"/>: a move is reported through <see cref="OnItemsMove"/>, a drop on a zone
/// through <see cref="OnDropToZone"/>, and the host applies it (<see cref="OmniSortableMove{TItem}.ApplyTo"/> gives the new
/// order). Without a handler for either, the list is read-only and no item can be picked up.
/// </para>
/// <para>
/// Pointer: the mouse and the pen carry an item as soon as they move it; a finger presses it for a moment first, so a
/// quick swipe still scrolls the page. The items make room where the carried ones would land. With
/// <see cref="SelectedItemsChanged"/>, a click selects one item, Control or Command adds or removes one, Shift selects
/// a range and a tap of a finger adds or removes one; an item carried while selected carries the whole selection.
/// </para>
/// <para>
/// Keyboard: an item takes the focus and the arrows move the focus between items. Space or Enter picks the item up (with
/// its selection), the arrows carry it (up and down in a list, the four arrows in a grid), past the last place onto the
/// drop zones of the <see cref="Group"/>, Space or Enter drops it and Escape puts it back; every step is announced.
/// Control and Space select or deselect the focused item.
/// </para>
/// </remarks>
/// <typeparam name="TItem">The type of the items.</typeparam>
public partial class OmniSortableList<TItem>
{
    private const string ModulePath = OmniModules.Sortable;

    private readonly string _generatedId = $"omni-sortable-{Guid.NewGuid():N}";
    private readonly List<int> _carried = [];
    private readonly HashSet<object> _selected = [];
    private ElementReference _root;
    private IJSObjectReference? _module;
    private DotNetObjectReference<SortableInteropBridge>? _bridge;
    private IReadOnlyList<TItem> _rendered = [];
    private IReadOnlyList<TItem>? _seenSelection;
    private string _announcement = string.Empty;
    private bool _announceToggle;
    private bool _disposed;

    // The carry in progress: the item held, whether the keyboard holds it, where it would land among the other items,
    // and the drop zone it is over instead (null over the list).
    private int _primary = -1;
    private bool _keyboard;
    private int _place;
    private string? _zone;
    private string? _zoneLabel;
    private int? _focusIndex;
    private string? _markedZone;
    private bool _markZone;
    private int _anchor = -1;

    /// <summary>The items, in their current order.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>Draws an item.</summary>
    [Parameter, EditorRequired]
    public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>A stable identity for an item, so it keeps its element and its selection when the items are refreshed. Null uses the item itself.</summary>
    [Parameter]
    public Func<TItem, object>? KeyOf { get; set; }

    /// <summary>How the announcements name an item; null uses the text of the item.</summary>
    [Parameter]
    public Func<TItem, string>? ItemLabel { get; set; }

    /// <summary>A list, one item under the other (the default), or a grid of tiles that wraps with the width.</summary>
    [Parameter]
    public OmniSortableLayout Layout { get; set; } = OmniSortableLayout.List;

    /// <summary>Accessible name of the list; the localized "sortable list" when empty.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>The group of the <see cref="OmniDropZone"/> components the items can be dropped on; none when null.</summary>
    [Parameter]
    public string? Group { get; set; }

    /// <summary>The items selected, in any order; matched to <see cref="Items"/> by <see cref="KeyOf"/>.</summary>
    [Parameter]
    public IReadOnlyList<TItem> SelectedItems { get; set; } = [];

    /// <summary>Raised with the new selection, in the order of <see cref="Items"/>. Items can be selected only when it has a handler.</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<TItem>> SelectedItemsChanged { get; set; }

    /// <summary>Raised when items are dropped somewhere else in the list than where they were.</summary>
    [Parameter]
    public EventCallback<OmniSortableMove<TItem>> OnItemsMove { get; set; }

    /// <summary>Raised when items are dropped on an <see cref="OmniDropZone"/> of the <see cref="Group"/>.</summary>
    [Parameter]
    public EventCallback<OmniSortableDrop<TItem>> OnDropToZone { get; set; }

    internal string Announcement => _announcement.TrimEnd(' ');

    internal bool IsCarrying => _primary >= 0;

    private bool IsKeyboardCarry => _primary >= 0 && _keyboard;

    private bool CanMove => OnItemsMove.HasDelegate || OnDropToZone.HasDelegate;

    private bool Selectable => SelectedItemsChanged.HasDelegate;

    private string BaseId => Id ?? _generatedId;

    private string HelpId => $"{BaseId}-help";

    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Localize("SortableLabel") : Label;

    private string HelpText => (CanMove ? Localize("SortableInstructions") : string.Empty)
        + (CanMove && Selectable ? " " : string.Empty)
        + (Selectable ? Localize("SortableSelectHelp") : string.Empty);

    /// <summary>
    /// Refuses a missing <see cref="ItemTemplate"/>, takes the new items (none when <see cref="Items"/> is null) and the
    /// new selection. A refresh of the items, or a list left without handlers, ends the carry in progress.
    /// </summary>
    /// <exception cref="ArgumentNullException"><see cref="ItemTemplate"/> is null.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentNullException.ThrowIfNull(ItemTemplate);
        var items = Items ?? [];
        if (!ReferenceEquals(items, _rendered) || !CanMove)
        {
            EndCarry();
        }

        _rendered = items;
        if (!ReferenceEquals(SelectedItems, _seenSelection))
        {
            _seenSelection = SelectedItems;
            _selected.Clear();
            foreach (var item in SelectedItems ?? [])
            {
                _selected.Add(ItemKey(item));
            }
        }
    }

    /// <summary>
    /// On the first render, loads the list script and attaches it; afterwards, puts the focus back on the item the
    /// keyboard carries and marks the drop zone it is over. Does nothing once disposed, and ignores a lost circuit.
    /// </summary>
    /// <param name="firstRender">True on the first render, when the script is attached.</param>
    /// <returns>A task that completes when the script calls are done.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
        {
            return;
        }

        _ = await ScriptCall.RunAsync(async () =>
        {
            if (firstRender)
            {
                var module = await OmniScriptModule.ImportAsync(JavaScript, ModulePath);
                if (_disposed)
                {
                    await module.DisposeAsync();
                    return;
                }

                _module = module;
                _bridge = DotNetObjectReference.Create(new SortableInteropBridge(this));
                await _module.InvokeVoidAsync("attach", _root, _bridge);
            }

            if (_module is null)
            {
                return;
            }

            if (_markZone)
            {
                _markZone = false;
                await _module.InvokeVoidAsync("markZone", _root, _markedZone);
            }

            if (_focusIndex is { } index)
            {
                _focusIndex = null;
                await _module.InvokeVoidAsync("focusItem", _root, index);
            }
        });
    }

    /// <summary>Detaches and releases the list script and its .NET reference.</summary>
    /// <returns>A task that completes when the script is released.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is not null)
        {
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _module.InvokeVoidAsync("detach", _root);
                await _module.DisposeAsync();
            });
        }

        _bridge?.Dispose();
        GC.SuppressFinalize(this);
    }

    // ----- Bridge --------------------------------------------------------------------------

    Task ISortableBridgeHost.HandleItemKeyAsync(int index, string key, int columns, string[] zoneKeys, string[] zoneLabels) =>
        InvokeAsync(() => ApplyKeyAsync(index, key, columns, zoneKeys ?? [], zoneLabels ?? []));

    Task ISortableBridgeHost.HandleItemPressAsync(int index, bool toggle, bool range) => InvokeAsync(() => PressAsync(index, toggle, range));

    Task ISortableBridgeHost.HandleDragStartAsync(int index) => InvokeAsync(() => StartDrag(index));

    Task ISortableBridgeHost.HandleDragPlaceAsync(int place) => InvokeAsync(() => DragOver(place, null, null));

    Task ISortableBridgeHost.HandleDragZoneAsync(string zone, string label) => InvokeAsync(() => DragOver(_place, zone, label));

    Task ISortableBridgeHost.HandleDragEndAsync(bool drop) => InvokeAsync(() => EndDragAsync(drop));

    // ----- Keyboard ------------------------------------------------------------------------

    internal async Task ApplyKeyAsync(int index, string key, int columns, string[] zoneKeys, string[] zoneLabels)
    {
        if (_disposed || index < 0 || index >= _rendered.Count || (_primary >= 0 && !_keyboard))
        {
            return;
        }

        if (key == "Toggle")
        {
            await PressAsync(index, toggle: true, range: false);
            return;
        }

        if (!CanMove)
        {
            return;
        }

        if (_primary < 0 ? PickUp(index, key) : await MoveCarryAsync(key, columns, zoneKeys, zoneLabels))
        {
            _focusIndex = index;
            StateHasChanged();
        }
    }

    /// <summary>Space or Enter picks the item up; any other key leaves it. True when the item was picked up.</summary>
    private bool PickUp(int index, string key)
    {
        if (key is not (" " or "Enter"))
        {
            return false;
        }

        Carry(index, keyboard: true);
        return true;
    }

    /// <summary>Drops, cancels or steps the keyboard carry. False for a key the carry does not know.</summary>
    private async Task<bool> MoveCarryAsync(string key, int columns, string[] zoneKeys, string[] zoneLabels)
    {
        switch (key)
        {
            case " " or "Enter":
                await DropAsync();
                return true;
            case "Escape":
                Cancel();
                return true;
            case "ArrowUp" or "ArrowDown" or "ArrowLeft" or "ArrowRight":
                Step(key, Math.Max(1, columns), zoneKeys, zoneLabels);
                return true;
            default:
                return false;
        }
    }

    /// <summary>Moves the carried items one place, or one row in a grid; past the last place come the zones of the group.</summary>
    private void Step(string key, int columns, string[] zoneKeys, string[] zoneLabels)
    {
        var zones = Math.Min(zoneKeys.Length, zoneLabels.Length);
        var others = _rendered.Count - _carried.Count;
        var zoneAt = _zone is null ? -1 : Array.IndexOf(zoneKeys, _zone);
        var position = zoneAt >= 0 ? others + 1 + zoneAt : _place;
        var forward = key is "ArrowDown" or "ArrowRight";
        var stride = Layout == OmniSortableLayout.Grid && key is "ArrowUp" or "ArrowDown" ? columns : 1;
        position = Math.Clamp(position + (forward ? stride : -stride), 0, others + zones);
        if (position > others)
        {
            SetZone(zoneKeys[position - others - 1], zoneLabels[position - others - 1]);
            Announce(Localize("SortableOverZone", _zoneLabel!));
            return;
        }

        SetZone(null, null);
        _place = position;
        Announce(Localize("SortableMoved", _place + 1, others + 1));
    }

    // ----- Pointer -------------------------------------------------------------------------

    private void StartDrag(int index)
    {
        if (_disposed || !CanMove || _primary >= 0 || index < 0 || index >= _rendered.Count)
        {
            return;
        }

        Carry(index, keyboard: false);
        StateHasChanged();
    }

    private void DragOver(int place, string? zone, string? label)
    {
        if (_primary < 0 || _keyboard)
        {
            return;
        }

        var bounded = Math.Clamp(place, 0, _rendered.Count - _carried.Count);
        if (bounded == _place && string.Equals(zone, _zone, StringComparison.Ordinal))
        {
            return;
        }

        _place = bounded;
        SetZone(zone, label);
        StateHasChanged();
    }

    private async Task EndDragAsync(bool drop)
    {
        if (_primary < 0 || _keyboard)
        {
            return;
        }

        if (drop)
        {
            await DropAsync();
        }
        else
        {
            Cancel();
        }

        StateHasChanged();
    }

    // ----- Carry ---------------------------------------------------------------------------

    /// <summary>Picks up the item, with the selection when it belongs to one of several items.</summary>
    private void Carry(int index, bool keyboard)
    {
        _carried.Clear();
        if (Selectable && IsSelected(index) && SelectedCount() > 1)
        {
            _carried.AddRange(Enumerable.Range(0, _rendered.Count).Where(IsSelected));
        }
        else
        {
            _carried.Add(index);
        }

        _primary = index;
        _keyboard = keyboard;
        _place = Enumerable.Range(0, index).Count(other => !_carried.Contains(other));
        SetZone(null, null);
        var total = _rendered.Count - _carried.Count + 1;
        Announce(_carried.Count > 1
            ? Localize("SortableGrabbedMany", _carried.Count, _place + 1, total)
            : Localize("SortableGrabbed", LabelOf(_rendered[index]), _place + 1, total));
    }

    private async Task DropAsync()
    {
        var items = _carried.Select(index => _rendered[index]).ToList();
        var (zone, zoneLabel, place, unchanged) = (_zone, _zoneLabel, _place, IsUnchanged());
        var others = _rendered.Count - _carried.Count;
        EndCarry();
        if (zone is not null && OnDropToZone.HasDelegate)
        {
            Announce(Localize("SortableDroppedZone", zoneLabel ?? zone));
            await OnDropToZone.InvokeAsync(new OmniSortableDrop<TItem>(items, zone));
            return;
        }

        if (zone is not null || (!unchanged && !OnItemsMove.HasDelegate))
        {
            // Over a zone nobody listens to, or a reorder nobody applies: the items stay where they were.
            Announce(Localize("SortableCancelled"));
            return;
        }

        Announce(Localize("SortableDropped", place + 1, others + 1));
        if (!unchanged)
        {
            await OnItemsMove.InvokeAsync(new OmniSortableMove<TItem>(items, place));
        }
    }

    private void Cancel()
    {
        EndCarry();
        Announce(Localize("SortableCancelled"));
    }

    private void EndCarry()
    {
        _carried.Clear();
        _primary = -1;
        _keyboard = false;
        SetZone(null, null);
    }

    private void SetZone(string? zone, string? label)
    {
        _zone = zone;
        _zoneLabel = label;
        if (!string.Equals(zone, _markedZone, StringComparison.Ordinal))
        {
            _markedZone = zone;
            _markZone = true;
        }
    }

    /// <summary>Whether dropping at the current place keeps the order: the carried items already together, at that place.</summary>
    private bool IsUnchanged()
    {
        for (var at = 1; at < _carried.Count; at++)
        {
            if (_carried[at] != _carried[at - 1] + 1)
            {
                return false;
            }
        }

        return _carried.Count > 0 && Enumerable.Range(0, _carried[0]).Count(other => !_carried.Contains(other)) == _place;
    }

    // ----- Selection -----------------------------------------------------------------------

    private async Task PressAsync(int index, bool toggle, bool range)
    {
        if (_disposed || !Selectable || _primary >= 0 || index < 0 || index >= _rendered.Count)
        {
            return;
        }

        var key = ItemKey(_rendered[index]);
        if (range && _anchor >= 0 && _anchor < _rendered.Count)
        {
            _selected.Clear();
            for (var at = Math.Min(_anchor, index); at <= Math.Max(_anchor, index); at++)
            {
                _selected.Add(ItemKey(_rendered[at]));
            }
        }
        else
        {
            if (toggle)
            {
                _ = _selected.Remove(key) || _selected.Add(key);
            }
            else
            {
                _selected.Clear();
                _selected.Add(key);
            }

            _anchor = index;
        }

        var selection = _rendered.Where(item => _selected.Contains(ItemKey(item))).ToList();
        _seenSelection = selection;
        Announce(Localize("SortableSelected", selection.Count));
        StateHasChanged();
        await SelectedItemsChanged.InvokeAsync(selection);
    }

    private bool IsSelected(int index) => _selected.Contains(ItemKey(_rendered[index]));

    private int SelectedCount() => _rendered.Count(item => _selected.Contains(ItemKey(item)));

    // ----- Layout --------------------------------------------------------------------------

    /// <summary>The indexes in drawing order: the carried items drawn together where they would land, unless over a zone.</summary>
    internal List<int> Order()
    {
        var others = Enumerable.Range(0, _rendered.Count).Where(index => !_carried.Contains(index)).ToList();
        if (_primary >= 0 && _zone is null)
        {
            others.InsertRange(Math.Clamp(_place, 0, others.Count), _carried);
            return others;
        }

        return [.. Enumerable.Range(0, _rendered.Count)];
    }

    private string ItemCss(int index) => CssClassBuilder.Combine(
    [
        "omni-sortable__item",
        Selectable && IsSelected(index) ? "omni-sortable__item--selected" : null,
        _carried.Contains(index) && index != _primary ? "omni-sortable__item--carried" : null,
        index == _primary && !_keyboard ? "omni-sortable__item--lifted" : null,
        index == _primary && _keyboard ? "omni-sortable__item--grabbed" : null
    ]);

    private string LabelOf(TItem item) => ItemLabel?.Invoke(item) ?? item?.ToString() ?? string.Empty;

    private object ItemKey(TItem item) => KeyOf?.Invoke(item) ?? (object?)item ?? string.Empty;

    /// <summary>Sets the live region; a repeated message gets a trailing no-break space in turn, so it is read again.</summary>
    private void Announce(string message)
    {
        _announceToggle = !_announceToggle;
        _announcement = _announceToggle ? message : message + ' ';
    }
}
