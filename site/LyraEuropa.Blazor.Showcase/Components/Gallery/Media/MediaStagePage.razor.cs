using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Media;

/// <summary>The media stage page: how many participants the scene shows, its layout and the columns of its grid.</summary>
public partial class MediaStagePage
{
    [Inject]
    private IStringLocalizer<MediaStrings> Text { get; set; } = default!;

    private double Count { get; set; } = 7;

    private LyraMediaStageLayout Layout { get; set; } = LyraMediaStageLayout.Spotlight;

    // Zero stands for the automatic choice (Columns left null).
    private int Columns { get; set; }

    private IReadOnlyList<LyraOption<LyraMediaStageLayout>> LayoutOptions =>
    [
        new(LyraMediaStageLayout.Spotlight, Text["MediaStageLayoutSpotlight"]),
        new(LyraMediaStageLayout.Grid, Text["MediaStageLayoutGrid"])
    ];

    private IReadOnlyList<LyraOption<int>> ColumnOptions =>
    [
        new(0, Text["MediaStageColumnsAutomatic"]),
        new(1, "1"),
        new(2, "2"),
        new(3, "3"),
        new(4, "4"),
        new(5, "5"),
        new(6, "6")
    ];

    private void ChooseCount(double value) => Count = Math.Round(value);
}
