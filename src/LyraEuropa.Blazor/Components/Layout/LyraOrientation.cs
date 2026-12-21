namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The direction of the element itself, the ARIA meaning of <c>aria-orientation</c>: an
/// <see cref="LyraStack"/> is <see cref="Horizontal"/> when it lays its children out in a row, an
/// <see cref="LyraDivider"/> is <see cref="Horizontal"/> when its rule runs across the width, an
/// <see cref="LyraAxisTitle"/> is <see cref="Vertical"/> when its text runs up the side of the plot.
/// </summary>
public enum LyraOrientation
{
    /// <summary>Runs along the reading direction: a row of children, a rule across the width.</summary>
    Horizontal,

    /// <summary>Runs from top to bottom: children one under the other, a rule down the height.</summary>
    Vertical
}
