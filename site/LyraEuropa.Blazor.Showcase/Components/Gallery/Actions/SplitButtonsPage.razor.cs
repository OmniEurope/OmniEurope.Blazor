using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Actions;

/// <summary>The Split buttons page: the settings of one split button, then its states, variants and sizes.</summary>
public partial class SplitButtonsPage
{
    [Inject]
    private IStringLocalizer<ActionsStrings> Text { get; set; } = default!;

    private LyraButtonVariant Variant { get; set; } = LyraButtonVariant.Secondary;

    private LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    private bool Disabled { get; set; }

    private bool Busy { get; set; }

    private bool BusyOnClick { get; set; } = true;

    private bool DeleteDisabled { get; set; } = true;

    /// <summary>The main text is one of the three option values, which are the English words the example shows.</summary>
    private string MainText { get; set; } = "Publish";

    private IReadOnlyList<LyraOption<LyraButtonVariant>> VariantOptions => ButtonVariantOptions.For(Text);

    private IReadOnlyList<LyraOption<LyraControlSize>> SizeOptions =>
    [
        new(LyraControlSize.Small, Text["SplitButtonsSizeSmall"]),
        new(LyraControlSize.Medium, Text["SplitButtonsSizeMedium"]),
        new(LyraControlSize.Large, Text["SplitButtonsSizeLarge"])
    ];

    private IReadOnlyList<LyraOption<string>> MainOptions =>
    [
        new("Publish", Text["SplitButtonsMainPublish"]),
        new("Save", Text["SplitButtonsMainSave"]),
        new("Send", Text["SplitButtonsMainSend"])
    ];
}
