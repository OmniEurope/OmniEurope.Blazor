using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Layout;

/// <summary>The Accordion page: a list of quality gates driven by its settings, then a compact accordion with free headers.</summary>
public partial class AccordionPage
{
    [Inject]
    private IStringLocalizer<LayoutStrings> Text { get; set; } = default!;

    private bool Multiple { get; set; }

    private bool KeepContent { get; set; }

    private LyraHeadingLevel Level { get; set; } = LyraHeadingLevel.H3;

    private bool ShowHelp { get; set; } = true;

    private bool FirstOpen { get; set; } = true;

    private static IReadOnlyList<LyraOption<LyraHeadingLevel>> LevelOptions { get; } =
    [
        new(LyraHeadingLevel.H2, "H2"),
        new(LyraHeadingLevel.H3, "H3"),
        new(LyraHeadingLevel.H4, "H4")
    ];
}
