namespace OmniEurope.Blazor.Components;

/// <summary>
/// A place outside an <see cref="OmniSortableList{TItem}"/> where its items can be dropped: an album, a bin, another
/// folder. The zone does nothing on its own: the list whose <see cref="OmniSortableList{TItem}.Group"/> names the same
/// <see cref="Group"/> reports the drop through <see cref="OmniSortableList{TItem}.OnDropToZone"/>, with the
/// <see cref="Key"/> of the zone.
/// </summary>
/// <remarks>
/// While items are carried over it, with the pointer or from the keyboard, the zone takes the
/// <c>data-omni-drop-over</c> attribute, which the package style shows by filling it with the accent colour. From the
/// keyboard, the zones of the group come after the last place of the list, in the order of the page.
/// </remarks>
public partial class OmniDropZone
{
    /// <summary>The group of the lists whose items this zone accepts; the same text as their <c>Group</c>.</summary>
    [Parameter, EditorRequired]
    public string Group { get; set; } = string.Empty;

    /// <summary>What names the zone in the drop event, unique within its group.</summary>
    [Parameter, EditorRequired]
    public string Key { get; set; } = string.Empty;

    /// <summary>The accessible name of the zone, also read when items are carried over it from the keyboard.</summary>
    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    /// <summary>What the zone shows; its <see cref="Label"/> when empty.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Refuses an empty <see cref="Group"/>, <see cref="Key"/> or <see cref="Label"/>.</summary>
    /// <exception cref="ArgumentException">One of the three is empty or white space.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentException.ThrowIfNullOrWhiteSpace(Group);
        ArgumentException.ThrowIfNullOrWhiteSpace(Key);
        ArgumentException.ThrowIfNullOrWhiteSpace(Label);
    }
}
