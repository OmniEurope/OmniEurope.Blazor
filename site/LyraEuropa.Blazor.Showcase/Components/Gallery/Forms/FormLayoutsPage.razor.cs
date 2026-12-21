using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Forms;

/// <summary>The Form layouts page: a vertical form with its errors, its summary and its disabled and read-only fields.</summary>
public partial class FormLayoutsPage
{
    [Inject]
    private IStringLocalizer<FormsStrings> Text { get; set; } = default!;

    /// <summary>Where the two forms of the preview show their summary of the errors: just above the actions, by default.</summary>
    private LyraValidationSummaryPosition SummaryPosition { get; set; } = LyraValidationSummaryPosition.Bottom;

    private IReadOnlyList<LyraOption<LyraValidationSummaryPosition>> SummaryPositionOptions =>
    [
        new(LyraValidationSummaryPosition.Top, Text["FormLayoutsSummaryTop"]),
        new(LyraValidationSummaryPosition.Bottom, Text["FormLayoutsSummaryBottom"]),
        new(LyraValidationSummaryPosition.Hidden, Text["FormLayoutsSummaryHidden"])
    ];
}
