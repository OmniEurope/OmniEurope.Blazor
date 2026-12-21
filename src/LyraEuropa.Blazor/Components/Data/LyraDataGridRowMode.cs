namespace LyraEuropa.Blazor.Components;

/// <summary>
/// How many rows of an <see cref="LyraDataGrid{TItem}"/> may be in the same state at once: edited
/// (<see cref="LyraDataGrid{TItem}.EditMode"/>) or expanded (<see cref="LyraDataGrid{TItem}.ExpandMode"/>).
/// </summary>
public enum LyraDataGridRowMode
{
    /// <summary>One row at a time: putting a row in that state takes the previous one out of it.</summary>
    Single,

    /// <summary>Several rows can be in that state at the same time.</summary>
    Multiple
}
