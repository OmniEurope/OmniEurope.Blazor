using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Feedback;

/// <summary>The New version page: a page on an older build than the one deployed, and the banner that offers to reload.</summary>
public partial class NewVersionPage
{
    [Inject]
    private IStringLocalizer<FeedbackStrings> Text { get; set; } = default!;

    private bool UpToDate { get; set; }

    private bool CustomTexts { get; set; }
}
