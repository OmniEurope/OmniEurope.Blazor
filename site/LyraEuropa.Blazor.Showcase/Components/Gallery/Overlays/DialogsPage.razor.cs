using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Overlays;

/// <summary>The Dialogs page: the settings of one dialog, then dialogs opened from code, their variants, sizes and intentions.</summary>
public partial class DialogsPage
{
    [Inject]
    private IStringLocalizer<OverlaysStrings> Text { get; set; } = default!;

    private bool Dismissible { get; set; } = true;

    private bool CloseOnBackdrop { get; set; } = true;

    private bool ShowFooter { get; set; } = true;

    private LyraDialogSize Size { get; set; } = LyraDialogSize.Medium;

    private LyraTone Intent { get; set; } = LyraTone.Neutral;

    private bool Draggable { get; set; }

    private LyraDialogInitialFocus InitialFocus { get; set; } = LyraDialogInitialFocus.CloseButton;

    private IReadOnlyList<LyraOption<LyraDialogInitialFocus>> InitialFocusOptions =>
    [
        new(LyraDialogInitialFocus.CloseButton, Text["DialogsFocusClose"]),
        new(LyraDialogInitialFocus.Panel, Text["DialogsFocusPanel"]),
        new(LyraDialogInitialFocus.FirstFocusable, Text["DialogsFocusField"])
    ];

    private IReadOnlyList<LyraOption<LyraDialogSize>> SizeOptions =>
    [
        new(LyraDialogSize.Small, Text["DialogsSizeSmall"]),
        new(LyraDialogSize.Medium, Text["DialogsSizeMedium"]),
        new(LyraDialogSize.Large, Text["DialogsSizeLarge"]),
        new(LyraDialogSize.ExtraLarge, Text["DialogsSizeExtraLarge"]),
        new(LyraDialogSize.FullWidth, Text["DialogsSizeFullWidth"])
    ];

    private IReadOnlyList<LyraOption<LyraTone>> IntentOptions =>
    [
        new(LyraTone.Neutral, Text["DialogsIntentNeutral"]),
        new(LyraTone.Accent, Text["DialogsIntentAccent"]),
        new(LyraTone.Info, Text["DialogsIntentInfo"]),
        new(LyraTone.Success, Text["DialogsIntentSuccess"]),
        new(LyraTone.Warning, Text["DialogsIntentWarning"]),
        new(LyraTone.Danger, Text["DialogsIntentDanger"])
    ];
}
