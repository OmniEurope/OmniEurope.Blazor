namespace OmniEurope.Blazor.Components;

/// <summary>How an <see cref="OmniSortableList{TItem}"/> lays its items out.</summary>
public enum OmniSortableLayout
{
    /// <summary>One item under the other; the up and down arrows move the item carried from the keyboard.</summary>
    List,

    /// <summary>Tiles in rows that wrap with the width; the four arrows move the item carried from the keyboard.</summary>
    Grid
}
