using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Navigation;

/// <summary>The App menu page: the rows of the standard application menu, each switched on or off.</summary>
public partial class AppMenuPage
{
    [Inject]
    private IStringLocalizer<NavigationStrings> Text { get; set; } = default!;

    private bool WithAccount { get; set; } = true;

    private LyraAppMenuUserDisplay UserDisplay { get; set; } = LyraAppMenuUserDisplay.Name;

    private IReadOnlyList<LyraOption<LyraAppMenuUserDisplay>> UserDisplayOptions =>
    [
        new(LyraAppMenuUserDisplay.Name, Text["AppMenuUserDisplayName"]),
        new(LyraAppMenuUserDisplay.Initials, Text["AppMenuUserDisplayInitials"]),
        new(LyraAppMenuUserDisplay.Icon, Text["AppMenuUserDisplayIcon"])
    ];

    private bool WithLanguages { get; set; } = true;

    private bool ShowFlags { get; set; }

    private bool WithSettings { get; set; } = true;

    private bool WithSignOut { get; set; } = true;
}
