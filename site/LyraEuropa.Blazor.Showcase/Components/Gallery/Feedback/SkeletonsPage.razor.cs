using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Feedback;

/// <summary>The Skeletons page: the settings of one skeleton, then every shape, line count and composition.</summary>
public partial class SkeletonsPage
{
    [Inject]
    private IStringLocalizer<FeedbackStrings> Text { get; set; } = default!;

    private LyraSkeletonShape Shape { get; set; } = LyraSkeletonShape.Text;

    /// <summary>The slider works in doubles; the skeleton takes an integer.</summary>
    private double LineCountValue { get; set; } = 3;

    private int LineCount => (int)LineCountValue;

    private bool Named { get; set; } = true;

    private bool Loaded { get; set; }

    private IReadOnlyList<LyraOption<LyraSkeletonShape>> ShapeOptions =>
    [
        new(LyraSkeletonShape.Text, Text["SkeletonsShapeText"]),
        new(LyraSkeletonShape.Rectangle, Text["SkeletonsShapeRectangle"]),
        new(LyraSkeletonShape.Circle, Text["SkeletonsShapeCircle"])
    ];
}
