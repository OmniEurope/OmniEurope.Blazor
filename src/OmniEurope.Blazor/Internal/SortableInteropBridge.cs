namespace OmniEurope.Blazor.Components;

/// <summary>
/// The only .NET object <c>omni-sortable.js</c> can call: it forwards the keys, presses and pointer drags of an
/// <see cref="OmniSortableList{TItem}"/>. Kept apart from the component so that the callable surface is internal rather
/// than public API.
/// </summary>
internal sealed class SortableInteropBridge(ISortableBridgeHost host)
{
    [JSInvokable]
    public Task OnItemKey(int index, string key, int columns, string[] zoneKeys, string[] zoneLabels) =>
        host.HandleItemKeyAsync(index, key, columns, zoneKeys, zoneLabels);

    [JSInvokable]
    public Task OnItemPress(int index, bool toggle, bool range) => host.HandleItemPressAsync(index, toggle, range);

    [JSInvokable]
    public Task OnDragStart(int index) => host.HandleDragStartAsync(index);

    [JSInvokable]
    public Task OnDragPlace(int place) => host.HandleDragPlaceAsync(place);

    [JSInvokable]
    public Task OnDragZone(string zone, string label) => host.HandleDragZoneAsync(zone, label);

    [JSInvokable]
    public Task OnDragEnd(bool drop) => host.HandleDragEndAsync(drop);
}
