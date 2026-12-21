namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A horizontal flex row of <see cref="LyraColumn"/> children on a twelve-part grid; the column widths
/// take the gap into account, so twelve twelfths still fit on one line.
/// </summary>
public partial class LyraRow
{
    /// <summary>The columns of the row. Required.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The space between the columns; <see cref="LyraSpacing.Medium"/> by default.</summary>
    [Parameter]
    public LyraSpacing Gap { get; set; } = LyraSpacing.Medium;

    /// <summary>How the columns sit vertically; <see cref="LyraAlignment.Stretch"/> (same height) by default.</summary>
    [Parameter]
    public LyraAlignment Align { get; set; } = LyraAlignment.Stretch;

    /// <summary>How the columns are spread along the row; <see cref="LyraJustification.Start"/> by default.</summary>
    [Parameter]
    public LyraJustification Justify { get; set; } = LyraJustification.Start;

    /// <summary>Whether columns that do not fit move to a new line. On by default.</summary>
    [Parameter]
    public bool Wrap { get; set; } = true;
}
