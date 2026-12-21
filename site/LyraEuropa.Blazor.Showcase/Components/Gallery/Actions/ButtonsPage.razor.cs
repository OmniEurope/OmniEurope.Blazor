using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Actions;

/// <summary>The Buttons page: the settings of one button, then every variant, size and state.</summary>
public partial class ButtonsPage
{
    [Inject]
    private IStringLocalizer<ActionsStrings> Text { get; set; } = default!;

    private LyraButtonVariant Variant { get; set; } = LyraButtonVariant.Primary;

    private LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    private LyraButtonType ButtonType { get; set; } = LyraButtonType.Button;

    private bool IconOnly { get; set; }

    private bool Disabled { get; set; }

    private bool Busy { get; set; }

    private bool BusyOnClick { get; set; } = true;

    private IReadOnlyList<LyraOption<LyraButtonVariant>> VariantOptions => ButtonVariantOptions.For(Text);

    private IReadOnlyList<LyraOption<LyraControlSize>> SizeOptions =>
    [
        new(LyraControlSize.Small, Text["ButtonsSizeSmall"]),
        new(LyraControlSize.Medium, Text["ButtonsSizeMedium"]),
        new(LyraControlSize.Large, Text["ButtonsSizeLarge"])
    ];

    private IReadOnlyList<LyraOption<LyraButtonType>> TypeOptions =>
    [
        new(LyraButtonType.Button, Text["ButtonsTypeButton"]),
        new(LyraButtonType.Submit, Text["ButtonsTypeSubmit"]),
        new(LyraButtonType.Reset, Text["ButtonsTypeReset"])
    ];

    private IReadOnlyList<LyraOption<bool>> ContentOptions =>
    [
        new(false, Text["ButtonsContentIconAndLabel"]),
        new(true, Text["ButtonsContentIconOnly"])
    ];
}
