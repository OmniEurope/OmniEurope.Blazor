using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>A shell whose side menu pushes the content and whose appearance the header button toggles.</summary>
public partial class SidebarShellExample
{
    private bool SidebarOpen { get; set; } = true;

    private LyraAppearance Appearance { get; set; } = LyraAppearance.Light;

    private void ToggleAppearance() =>
        Appearance = Appearance == LyraAppearance.Dark ? LyraAppearance.Light : LyraAppearance.Dark;
}
