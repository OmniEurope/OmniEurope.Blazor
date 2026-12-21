namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The part of an <see cref="LyraLayout"/> under its header: a flex row that holds the
/// <see cref="LyraSidebar"/> and the <see cref="LyraMain"/> side by side and takes the remaining height.
/// </summary>
public partial class LyraBody
{
    /// <summary>The sidebar and the main area. Required.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }
}
