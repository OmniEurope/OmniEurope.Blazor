using LyraEuropa.Blazor.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The legend of a chart: a swatch and a name for each series, or for each slice of a pie. Built from
/// the series of the chart by default (every series with a <c>Title</c>, in its own colour), so titles
/// and colours are written once, on the series.
/// </summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraLegend
{
    private bool _keysEnabled;

    [Inject] private IStringLocalizer<AppStrings> StringLocalizer { get; set; } = default!;
    [Inject] private IJSRuntime JavaScript { get; set; } = default!;
    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>Accessible name of the legend; null (the default) takes the localized "Legend".</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>
    /// Entries written by the host instead of the names of the series. Entry <c>i</c> takes the colour
    /// of series <c>i</c> of the chart (colour <c>i</c> of the palette past the last series, or in a pie
    /// chart). Empty by default: the legend lists the series of the chart.
    /// </summary>
    [Parameter] public IReadOnlyList<string> Items { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Right of the plot, below the chart, above it, or <see cref="LyraLegendPlacement.Auto"/> (the
    /// default): right while the longest entry fits a narrow column, below otherwise. Outside a chart
    /// the legend is always drawn on the right.
    /// </summary>
    [Parameter] public LyraLegendPlacement Placement { get; set; } = LyraLegendPlacement.Auto;

    /// <summary>
    /// Whether a click on an entry that names a series hides that series, or shows it again: the chart
    /// redraws without it (axis, stacks and columns), the entry stays, dimmed and struck through. True by
    /// default; false keeps the legend a plain key. Each entry is a button of the pointer
    /// and of the keyboard (Tab, Enter or Space, <c>aria-pressed</c>): an HTML button below or above the
    /// chart, a focusable entry of the drawing on the right, where assistive technologies read the chart
    /// as one image and its data table. Pie slices and entries past the last series never toggle.
    /// </summary>
    [Parameter] public bool AllowToggle { get; set; } = true;

    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? StringLocalizer["LegendLabel"].Value : Label;

    private LegendRegistration Registration => new(EffectiveLabel, Items, Placement, AllowToggle);

    /// <summary>What the legend draws: from the chart, or its own items in palette order outside one.</summary>
    private IReadOnlyList<LyraChartContext.LegendEntry> Entries =>
        ChartContext?.LegendEntries(Registration)
        ?? [.. Items.Select((text, index) => new LyraChartContext.LegendEntry(text, ChartColor.Slot(index), null))];

    /// <summary>Registers the legend, its label, items and position, with its chart; outside a chart, nothing to register.</summary>
    protected override void OnParametersSet() => ChartContext?.RegisterLegend(this, Registration);

    private bool Outside => ChartContext?.IsLegendOutside(this) == true;

    // The first focus on an entry drawn in the SVG turns on the page keys that make Enter and Space press
    // it, so a chart nobody reaches with the keyboard loads no script; below or above the chart, the
    // entries are native buttons and need nothing.
    private Task EnableKeysAsync()
    {
        if (_keysEnabled)
        {
            return Task.CompletedTask;
        }

        _keysEnabled = true;
        return LyraPageKeys.EnableAsync(JavaScript);
    }

    // The legend column right of the plot; it moves with the plot when the chart is wide.
    private double LegendLeft => ChartContext?.LegendLeft ?? 79;

    // The height of an entry and of its swatch, and the rows from the top of the plot: those of the chart's text.
    private double TextSize => ChartContext?.TextSize ?? LyraChartContext.FontSize;

    private double RowHeight => ChartContext?.LegendRowHeight ?? 5;

    private double Top => ChartContext?.Top ?? LyraChartContext.PlotTop;

    private static string N(double value) => LyraChartGeometry.Number(value);

    private bool CanToggle(LyraChartContext.LegendEntry entry) =>
        ChartContext is not null && LyraChartContext.CanToggle(Registration, entry);

    // Both serve only an entry that can toggle (CanToggle): inside a chart, naming a series.
    private string EntryClass(LyraChartContext.LegendEntry entry) => CssClassBuilder.Combine([
        "lyra-chart__legend-entry",
        "lyra-chart__legend-entry--toggle",
        ChartContext!.IsEntryHidden(entry) ? "lyra-chart__legend-entry--hidden" : null]);

    private void Toggle(LyraChartContext.LegendEntry entry) => ChartContext!.ToggleSeries(entry.SeriesColor!.Value);

    /// <summary>Removes the legend from its chart.</summary>
    public void Dispose()
    {
        ChartContext?.UnregisterLegend(this);
        GC.SuppressFinalize(this);
    }
}
