using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Actions;

/// <summary>The Toggle buttons page: the settings of one toggle button, then a toolbar, its states and its sizes.</summary>
public partial class ToggleButtonsPage
{
    [Inject]
    private IStringLocalizer<ActionsStrings> Text { get; set; } = default!;

    /// <summary>The switch of the settings and the button of the preview share this one state.</summary>
    private bool Pinned { get; set; }

    private LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    private bool IconOnly { get; set; }

    private bool Disabled { get; set; }

    private bool Busy { get; set; }

    private IReadOnlyList<LyraOption<LyraControlSize>> SizeOptions =>
    [
        new(LyraControlSize.Small, Text["ToggleButtonsSizeSmall"]),
        new(LyraControlSize.Medium, Text["ToggleButtonsSizeMedium"]),
        new(LyraControlSize.Large, Text["ToggleButtonsSizeLarge"])
    ];

    private IReadOnlyList<LyraOption<bool>> ContentOptions =>
    [
        new(false, Text["ToggleButtonsContentIconAndLabel"]),
        new(true, Text["ToggleButtonsContentIconOnly"])
    ];
}
