namespace OmniEurope.Blazor.Components;

/// <summary>
/// What <see cref="SortableInteropBridge"/> forwards to: the list it belongs to. An interface rather than the generic
/// component itself, so the bridge does not depend on the component type.
/// </summary>
internal interface ISortableBridgeHost
{
    /// <summary>A key pressed on an item: Space, Enter, Escape, an arrow, or <c>Toggle</c> for Control and Space.</summary>
    Task HandleItemKeyAsync(int index, string key, int columns, string[] zoneKeys, string[] zoneLabels);

    /// <summary>An item pressed and released without a drag: <paramref name="toggle"/> for Control or a finger, <paramref name="range"/> for Shift.</summary>
    Task HandleItemPressAsync(int index, bool toggle, bool range);

    /// <summary>A pointer drag started on an item.</summary>
    Task HandleDragStartAsync(int index);

    /// <summary>The pointer is over the list, where the carried items would land, counted among the other items.</summary>
    Task HandleDragPlaceAsync(int place);

    /// <summary>The pointer is over a drop zone of the group.</summary>
    Task HandleDragZoneAsync(string zone, string label);

    /// <summary>The pointer drag ended: dropped where it is, or cancelled.</summary>
    Task HandleDragEndAsync(bool drop);
}
