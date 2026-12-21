namespace LyraEuropa.Blazor.Components;

/// <summary>Which rules separate the cells of an <see cref="LyraDataGrid{TItem}"/>.</summary>
public enum LyraDataGridLines
{
    /// <summary>A rule under each row, the default.</summary>
    Horizontal,

    /// <summary>No rule at all.</summary>
    None,

    /// <summary>A rule between columns only.</summary>
    Vertical,

    /// <summary>Rules under rows and between columns.</summary>
    Both
}
