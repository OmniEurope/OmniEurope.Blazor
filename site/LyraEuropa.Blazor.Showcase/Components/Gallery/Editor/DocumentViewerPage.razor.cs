using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Editor;

/// <summary>The document viewer page: a picture page and an HTML page with fields, the fit, the toolbar and the highlight.</summary>
public partial class DocumentViewerPage
{
    [Inject]
    private IStringLocalizer<EditorStrings> Text { get; set; } = default!;

    private LyraDocumentFit Fit { get; set; } = LyraDocumentFit.Width;

    private double Zoom { get; set; } = 1;

    private bool ShowToolbar { get; set; } = true;

    private bool HighlightFields { get; set; } = true;

    private IReadOnlyList<LyraOption<LyraDocumentFit>> FitOptions =>
    [
        new(LyraDocumentFit.Width, Text["DocumentViewerFitWidth"]),
        new(LyraDocumentFit.None, Text["DocumentViewerFitNone"])
    ];
}
