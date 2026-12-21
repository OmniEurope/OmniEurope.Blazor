namespace LyraEuropa.Blazor.Components;

/// <summary>A column of an <see cref="LyraKanban{TItem}"/>.</summary>
/// <param name="Key">The value <see cref="LyraKanban{TItem}.ColumnOf"/> returns for the items of this column.</param>
/// <param name="Title">What the column header shows, and how the announcements name the column.</param>
public sealed record LyraKanbanColumn(string Key, string Title);
