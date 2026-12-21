using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Layout;

/// <summary>The Details page: a detail page in each of its states, a header with a pinned action, and the empty states.</summary>
public partial class DetailsPage
{
    [Inject]
    private IStringLocalizer<LayoutStrings> Text { get; set; } = default!;

    private LyraDetailState State { get; set; } = LyraDetailState.Found;

    private LyraButtonVariant BackVariant { get; set; } = LyraButtonVariant.Primary;

    private bool Framed { get; set; }

    private IReadOnlyList<LyraOption<LyraDetailState>> StateOptions =>
    [
        new(LyraDetailState.Loading, Text["DetailsStateLoading"]),
        new(LyraDetailState.Found, Text["DetailsStateFound"]),
        new(LyraDetailState.NotFound, Text["DetailsStateMissing"])
    ];

    private IReadOnlyList<LyraOption<LyraButtonVariant>> BackVariantOptions =>
    [
        new(LyraButtonVariant.Primary, Text["DetailsBackPrimary"]),
        new(LyraButtonVariant.Ghost, Text["DetailsBackGhost"])
    ];
}
