using LyraEuropa.Blazor.Showcase.Examples.Charts;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Charts;

/// <summary>The Pies and donuts page: the kind, data, slice count, labels, legend and data table of a chart, then a gallery and the outside labels.</summary>
public partial class PieChartsPage
{
    [Inject]
    private IStringLocalizer<ChartsStrings> Text { get; set; } = default!;

    private LyraPieLabels OutsideLabels { get; set; } = LyraPieLabels.None;

    private PieChartKind Kind { get; set; } = PieChartKind.Donut;

    private PieDataset Dataset { get; set; } = PieDataset.Channels;

    private double SliceCountValue { get; set; } = 5;

    private bool IncludeZeroSlice { get; set; }

    private bool ShowLegend { get; set; } = true;

    private bool ShowDataTable { get; set; }

    private double MaximumSlices => PieChartData.Of(Dataset).Count;

    /// <summary>Passing to a shorter distribution must not leave the slider past its end.</summary>
    private int SliceCount => Math.Clamp((int)SliceCountValue, 1, PieChartData.Of(Dataset).Count);

    private IReadOnlyList<LyraOption<LyraPieLabels>> OutsideLabelOptions =>
    [
        new(LyraPieLabels.None, Text["PieChartsLabelsNone"]),
        new(LyraPieLabels.Name, Text["PieChartsLabelsName"]),
        new(LyraPieLabels.NameAndValue, Text["PieChartsLabelsNameAndValue"]),
        new(LyraPieLabels.NameAndPercent, Text["PieChartsLabelsNameAndPercent"])
    ];

    private IReadOnlyList<LyraOption<PieChartKind>> KindOptions =>
    [
        new(PieChartKind.Pie, Text["PieChartsKindPie"]),
        new(PieChartKind.Donut, Text["PieChartsKindDonut"])
    ];

    private IReadOnlyList<LyraOption<PieDataset>> DatasetOptions =>
    [
        new(PieDataset.Channels, Text["PieChartsDatasetChannels"]),
        new(PieDataset.Countries, Text["PieChartsDatasetCountries"])
    ];
}
