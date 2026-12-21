using LyraEuropa.Blazor.Showcase.Examples.Foundations;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Foundations;

/// <summary>The Images page: the settings of one image, then the three fits, the two loading modes and the sources.</summary>
public partial class ImagesPage
{
    private static readonly LyraImageFit[] AllFits = Enum.GetValues<LyraImageFit>();

    private static readonly LyraImageLoading[] AllLoadings = Enum.GetValues<LyraImageLoading>();

    [Inject]
    private IStringLocalizer<FoundationsStrings> Text { get; set; } = default!;

    private SampleImage Source { get; set; } = SampleImage.Portrait;

    private ImageBox Box { get; set; } = ImageBox.Landscape;

    private LyraImageFit Fit { get; set; } = LyraImageFit.Cover;

    private LyraImageLoading Loading { get; set; } = LyraImageLoading.Lazy;

    private IReadOnlyList<LyraOption<SampleImage>> SourceOptions =>
        [.. SampleImages.All.Select(sample => new LyraOption<SampleImage>(sample, SourceLabel(sample)))];

    private IReadOnlyList<LyraOption<ImageBox>> BoxOptions =>
        [.. SampleImages.Boxes.Select(box => new LyraOption<ImageBox>(box, BoxLabel(box)))];

    private IReadOnlyList<LyraOption<LyraImageFit>> FitOptions =>
        [.. AllFits.Select(fit => new LyraOption<LyraImageFit>(fit, FitLabel(fit)))];

    private IReadOnlyList<LyraOption<LyraImageLoading>> LoadingOptions =>
        [.. AllLoadings.Select(loading => new LyraOption<LyraImageLoading>(loading, LoadingLabel(loading)))];

    private string SourceLabel(SampleImage sample) => sample switch
    {
        SampleImage.Portrait => Text["ImagesSourcePortrait"],
        SampleImage.Landscape => Text["ImagesSourceLandscape"],
        SampleImage.Vector => Text["ImagesSourceVector"],
        _ => Text["ImagesSourceSquare"]
    };

    private string BoxLabel(ImageBox box) => box switch
    {
        ImageBox.Landscape => Text["ImagesBoxLandscape"],
        ImageBox.Portrait => Text["ImagesBoxPortrait"],
        ImageBox.Square => Text["ImagesBoxSquare"],
        _ => Text["ImagesBoxIntrinsic"]
    };

    private string FitLabel(LyraImageFit fit) => fit switch
    {
        LyraImageFit.Contain => Text["ImagesFitContain"],
        LyraImageFit.Cover => Text["ImagesFitCover"],
        _ => Text["ImagesFitNatural"]
    };

    private string LoadingLabel(LyraImageLoading loading) => loading == LyraImageLoading.Eager
        ? Text["ImagesLoadingEager"]
        : Text["ImagesLoadingLazy"];
}
