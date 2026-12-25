using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Charts family of the gallery: its pages, in menu order.</summary>
internal static class ChartsFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyCharts", LyraIconName.ChartBarHorizontal, typeof(ChartsStrings),
    [
        new("column-charts", "ColumnChartsTitle", "ColumnChartsDescription", LyraIconName.ChartBarHorizontal,
            ["LyraChart", "LyraColumnSeries", "LyraCategoryAxis", "LyraValueAxis", "LyraAxisTitle", "LyraGridLines", "LyraLegend", "LyraSeriesDataLabels"],
            [
                "Charts/ColumnChartExample.razor", "Charts/ColumnChartExample.razor.cs",
                "Charts/ColumnChartKindsExample.razor", "Charts/ColumnChartKindsExample.razor.cs",
                "Charts/ColumnChartMaxHeightExample.razor",
                "Charts/ColumnChartInsideLabelsExample.razor",
                "Charts/ColumnChartStackedBarsExample.razor",
                "Charts/ColumnChartCardExample.razor", "Charts/ColumnChartCardExample.razor.cs",
                "Charts/ColumnChartKind.cs", "Charts/ColumnChartData.cs"
            ]),
        new("line-charts", "LineChartsTitle", "LineChartsDescription", LyraIconName.Path,
            ["LyraLineSeries", "LyraAreaSeries", "LyraMarkers", "LyraRangeNavigator", "LyraChart", "LyraLegend"],
            [
                "Charts/LineChartExample.razor", "Charts/LineChartExample.razor.cs",
                "Charts/LineChartKindsExample.razor",
                "Charts/LineChartMonthlyExample.razor",
                "Charts/LineChartDailyExample.razor", "Charts/LineChartDailyExample.razor.cs",
                "Charts/LineChartBacklogExample.razor",
                "Charts/LineChartPointLabelExample.razor",
                "Charts/LineChartRangeExample.razor", "Charts/LineChartRangeExample.razor.cs",
                "Charts/LineChartKind.cs", "Charts/LineChartData.cs"
            ]),
        new("pie-charts", "PieChartsTitle", "PieChartsDescription", LyraIconName.ThemeSystem,
            ["LyraPieSeries", "LyraChart", "LyraLegend"],
            [
                "Charts/PieChartExample.razor", "Charts/PieChartExample.razor.cs",
                "Charts/PieChartKindsExample.razor",
                "Charts/PieChartLabelsExample.razor",
                "Charts/PieChartKind.cs", "Charts/PieDataset.cs", "Charts/PieChartData.cs"
            ]),
        new("gauges", "GaugesTitle", "GaugesDescription", LyraIconName.Timer,
            ["LyraArcGauge", "LyraArcGaugeScale", "LyraArcGaugeScaleValue"],
            [
                "Charts/GaugeExample.razor", "Charts/GaugeExample.razor.cs",
                "Charts/GaugePaletteExample.razor",
                "Charts/GaugeLimitsExample.razor", "Charts/GaugeLimitsExample.razor.cs",
                "Charts/GaugeScale.cs", "Charts/GaugeFormat.cs", "Charts/GaugeScales.cs"
            ])
    ]);
}
