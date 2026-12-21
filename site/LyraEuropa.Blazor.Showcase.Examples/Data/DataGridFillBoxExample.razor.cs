using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>A grid that fills a fixed-height frame, with its pager and its lines chosen above it.</summary>
public partial class DataGridFillBoxExample
{
    // « none » scrolls the grid virtually, a position pages it with the pager there.
    private readonly IReadOnlyList<LyraOption<string>> _pagerOptions =
    [
        new("none", "None"),
        new("bottom", "Bottom"),
        new("top", "Top"),
        new("both", "Top and bottom")
    ];

    private string _pager = "none";

    private LyraDataGridLines _lines = LyraDataGridLines.Horizontal;

    private bool Paged => _pager != "none";

    private LyraDataGridPlacement PagerPlacement => _pager switch
    {
        "top" => LyraDataGridPlacement.Top,
        "both" => LyraDataGridPlacement.TopAndBottom,
        _ => LyraDataGridPlacement.Bottom
    };
}
