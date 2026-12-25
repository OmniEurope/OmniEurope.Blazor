
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The layout every part of one <see cref="LyraChart"/> shares: the plot rectangle inside the view box
/// (100 high, 100 wide times the chart's aspect ratio, centred on x = 50 so a pie stays in the middle), the value and X domains, and the category bands columns and bars sit in. Series,
/// axes, grid lines, legend and titles all read their coordinates here, so they line up by
/// construction rather than by each repeating the same constants.
/// </summary>
internal sealed class LyraChartContext : IChartBandSource
{
    /// <summary>
    /// More categories than this make a time series: without an explicit aspect ratio the chart
    /// widens to <see cref="TimeSeriesAspectRatio"/> so a month of days is not drawn in a tall square.
    /// </summary>
    internal const int TimeSeriesThreshold = 12;

    internal const double TimeSeriesAspectRatio = 2;

    /// <summary>Font size of every chart text, in view-box units (the stylesheet's 3px).</summary>
    internal const double FontSize = 3;

    /// <summary>The name under which a chart hands its layout to the HTML parts of its <c>FooterContent</c>.</summary>
    internal const string FooterName = "LyraChartFooter";

    /// <summary>
    /// Axis text of a wide chart on a narrow screen (the stylesheet's 4.5px under 40rem): the wide
    /// drawing shrinks more than a square one, so its axis text is drawn larger there, and labels are
    /// thinned for that size.
    /// </summary>
    internal const double WideAxisFontSize = 4.5;

    /// <summary>The smallest size a chart text is drawn at on screen, in CSS pixels, once the drawing is measured.</summary>
    internal const double MinimumTextPixels = 12;

    /// <summary>
    /// The height, in CSS pixels, a measured drawing keeps: a wide chart in a narrow card is drawn less wide than
    /// asked rather than lower than this, so that its text leaves room to its plot.
    /// </summary>
    internal const double MinimumDrawingPixels = 176;

    private readonly ChartDrawingSize _drawing = new();
    private readonly ChartAnnotations _annotations = new();

    /// <summary>Wider than high: the stylesheet enlarges axis text on narrow screens.</summary>
    internal bool IsWide => Spread > 0;

    /// <summary>Whether the size of the drawing on screen is known: an interactive chart learns it from the page.</summary>
    internal bool IsMeasured => _drawing.IsMeasured;

    /// <summary>
    /// The size of the chart text in view box units: <see cref="FontSize"/>, or more when the drawing is shown so
    /// small that it would render under <see cref="MinimumTextPixels"/>.
    /// </summary>
    internal double TextSize => IsMeasured ? _drawing.TextSize(ViewWidth) : FontSize;

    /// <summary>The size of the axis text: not measured, the larger one the stylesheet gives a wide chart on a phone.</summary>
    internal double AxisFontSize => IsMeasured ? TextSize : IsWide ? WideAxisFontSize : FontSize;

    /// <summary>The room kept between two names written in a row, in view box units.</summary>
    internal const double LabelGap = 1.5;

    /// <summary>The room a category name of horizontal bars has left of the plot.</summary>
    internal double BarNameRoom => PlotLeft - ViewLeft - VerticalTitleRoom - 1.5;

    /// <summary>Estimated advance of one character of a text of <paramref name="size"/> view box units.</summary>
    internal static double CharacterWidthAt(double size) => CharacterWidth * size / FontSize;

    /// <summary>
    /// Takes the width the page shows the drawing at, and the height ceiling of its stylesheet (0 for none), both in
    /// CSS pixels, then lays the chart out again when they changed.
    /// </summary>
    internal void SetDrawingSize(double width, double maximumHeight)
    {
        if (_drawing.Set(width, maximumHeight))
        {
            _valueLabelWidth = null;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Estimated advance of one character at <see cref="FontSize"/>: 0.57 em, a little above the
    /// average glyph of a sans-serif face, so an estimate errs towards more room. A text of wide letters takes more
    /// (<see cref="ChartTextWidth"/>).
    /// </summary>
    internal const double CharacterWidth = 1.7;

    /// <summary>The legend column right of the plot, from the plot's edge to the view box's edge.</summary>
    private const double DefaultLegendColumn = 24;

    // From the plot to the text of an entry: a gap, the swatch (as wide as the text is high) and its margin.
    private double LegendTextOffset => 3 + (TextSize * 1.5);

    private double? _explicitAspectRatio;

    /// <summary>
    /// Width over height asked for: the one the chart sets, else <see cref="TimeSeriesAspectRatio"/>
    /// for a time series and 1 otherwise.
    /// </summary>
    internal double RequestedAspectRatio => _explicitAspectRatio ?? (IsTimeSeries ? TimeSeriesAspectRatio : 1);

    /// <summary>
    /// Width over height of the drawing: the one asked for, less wide when a measured drawing would otherwise be
    /// lower than <see cref="MinimumDrawingPixels"/> (its ceiling, when that is lower still).
    /// </summary>
    internal double AspectRatio => _drawing.AspectRatio(RequestedAspectRatio);

    /// <summary>
    /// Extra view-box width on each side of the 0-100 square when the chart is wider than high: the
    /// plot stretches into it while text keeps its size and pies stay centred.
    /// </summary>
    internal double Spread => (100 * Math.Max(1, AspectRatio) - 100) / 2;

    /// <summary>
    /// A vertical chart with more categories (labels or points of a series) than
    /// <see cref="TimeSeriesThreshold"/>. Horizontal bars grow downwards and never count.
    /// </summary>
    internal bool IsTimeSeries
    {
        get
        {
            if (Horizontal)
            {
                return false;
            }

            var labels = _categoryAxes.Values.Select(item => item.Count).DefaultIfEmpty(0).Max();
            var points = _series
                .Where(item => item.Kind != LyraChartSeriesKind.Auxiliary)
                .Select(item => item.Data.Count)
                .DefaultIfEmpty(0)
                .Max();
            return Math.Max(labels, points) > TimeSeriesThreshold;
        }
    }

    /// <summary>Left edge of the view box.</summary>
    internal double ViewLeft => Spread == 0 ? 0 : -Spread;

    /// <summary>Width of the view box.</summary>
    internal double ViewWidth => 100 + (2 * Spread);

    /// <summary>
    /// Left edge of the plot; the value labels (the category labels of horizontal bars) and a vertical axis title
    /// live to its left. The margin is <see cref="MinimumLeftMargin"/>, widened to what stands there, so a long
    /// amount ("100 000,00 €") or name is never drawn outside the chart.
    /// </summary>
    internal double PlotLeft => ViewLeft + Math.Max(MinimumLeftMargin, VerticalTitleRoom + (Horizontal ? CategoryLabelWidth : ValueLabelWidth));

    /// <summary>How far in from the left edge of the view box a vertical axis title is centred.</summary>
    internal double VerticalTitleOffset => Math.Max(3, (TextSize / 2) + 0.5);

    private double VerticalTitleRoom => _annotations.HasAxisTitle(vertical: true) ? VerticalTitleOffset + (TextSize / 2) + 0.5 : 0;

    // The names left of horizontal bars: the longest one, up to 45 % of the drawing, past which it is shortened.
    private double CategoryLabelWidth
    {
        get
        {
            var longest = _categoryAxes.Values.SelectMany(labels => labels).Select(label => ChartTextWidth.Of(label, TextSize)).DefaultIfEmpty(0).Max();
            return longest == 0 ? 0 : Math.Min(longest + 2.5, 0.45 * ViewWidth);
        }
    }

    /// <summary>The margin left of the plot whatever its labels: room for short graduations and an axis title.</summary>
    private const double MinimumLeftMargin = 14;

    private double? _valueLabelWidth;

    /// <summary>
    /// Width the value graduations need left of a vertical plot: the longest one
    /// (<see cref="ChartTextWidth"/>), plus the 1.5 gap before the axis and one unit of
    /// edge. Zero without a value axis. Only a vertical plot asks: horizontal bars run their values along the bottom.
    /// </summary>
    private double ValueLabelWidth
    {
        get
        {
            if (_valueAxes.Count == 0 && _automaticValueAxes.Count == 0)
            {
                return 0;
            }

            EnsureDomains();
            return _valueLabelWidth ??= MeasureValueLabels();
        }
    }

    private double MeasureValueLabels()
    {
        var (minimum, maximum) = _valueDomain;
        var intervals = _automaticValueAxes.Count > 0 ? _automaticValueAxes.Values.Max() : 5;
        var longest = Enumerable.Range(0, intervals + 1)
            .Select(index => ChartTextWidth.Of(FormatValue(minimum + ((maximum - minimum) * index / intervals)), TextSize))
            .Max();
        return longest + 2.5;
    }

    /// <summary>The highest the plot starts.</summary>
    internal const double PlotTop = 4;

    /// <summary>The lowest the plot ends.</summary>
    internal const double PlotBottom = 86;

    /// <summary>Top edge of the plot: lower when large text needs half a line above the highest graduation.</summary>
    internal double Top => Math.Max(PlotTop, (TextSize / 2) + 1);

    /// <summary>
    /// Bottom edge of the plot; the category labels and a horizontal axis title live below it, so large text moves
    /// it up.
    /// </summary>
    internal double Bottom => Math.Min(PlotBottom, 100 - (TextSize * 1.7) - (_annotations.HasAxisTitle(vertical: false) ? TextSize * 1.3 : 0));

    /// <summary>The baseline of the labels written under the plot, clear of the lowest graduation beside it.</summary>
    internal double BelowPlotBaseline => Bottom + Math.Max(4.5, AxisFontSize * (IsMeasured ? 1.4 : 1.2));

    private double PlotRightAlone => ViewLeft + ViewWidth - 4;

    /// <summary>
    /// With a legend on the right the plot stops here, and the legend takes the column to its right:
    /// 24 wide, widened to the longest entry up to 40 % of the view box.
    /// </summary>
    private double PlotRightWithLegend => ViewLeft + ViewWidth - LegendColumn;

    private double LegendColumn
    {
        get
        {
            var needed = _legends.Values
                .Where(item => !IsOutside(item))
                .Select(ColumnNeeded)
                .DefaultIfEmpty(DefaultLegendColumn)
                .Max();
            return Math.Clamp(needed, DefaultLegendColumn, Math.Max(DefaultLegendColumn, 0.4 * ViewWidth));
        }
    }

    private readonly List<SeriesRegistration> _series = [];
    private readonly Dictionary<object, (double Minimum, double Maximum)> _valueAxes = [];
    private readonly Dictionary<object, int> _automaticValueAxes = [];
    private readonly Dictionary<object, Func<double, string>> _valueFormats = [];
    private readonly Dictionary<object, IReadOnlyList<string>> _categoryAxes = [];
    private readonly Dictionary<object, LegendRegistration> _legends = [];
    private readonly List<PieRegistration> _pies = [];
    private readonly HashSet<int> _hiddenColors = [];
    private readonly LyraChartRange _range = new();
    private readonly ChartBandLayout _bands;
    private bool _domainsDirty = true;
    private (double Minimum, double Maximum) _xDomain = (0, 1);
    private (double Minimum, double Maximum) _valueDomain = (0, 1);

    internal int DomainCalculationCount { get; private set; }

    internal LyraChartContext() => _bands = new ChartBandLayout(this);

    internal event Action? Changed;

    internal double PlotRight => _legends.Values.Any(item => !IsOutside(item)) ? PlotRightWithLegend : PlotRightAlone;

    /// <summary>The legend column starts just right of the plot.</summary>
    internal double LegendLeft => PlotRightWithLegend + 3;

    /// <summary>The legends drawn above the chart, in HTML, in the order they registered.</summary>
    internal IEnumerable<LegendRegistration> LegendsAbove =>
        _legends.Values.Where(item => item.Placement == LyraLegendPlacement.Top);

    /// <summary>The legends drawn below the chart, in HTML, in the order they registered.</summary>
    internal IEnumerable<LegendRegistration> LegendsBelow =>
        _legends.Values.Where(item => item.Placement != LyraLegendPlacement.Top && IsOutside(item));

    /// <summary>
    /// Whether the legend <paramref name="owner"/> registered is drawn outside the drawing, as an HTML
    /// list below or above it, rather than in the column right of the plot.
    /// </summary>
    internal bool IsLegendOutside(object owner) => _legends.TryGetValue(owner, out var legend) && IsOutside(legend);

    /// <summary>
    /// Whether the drawing holds a control of the keyboard: an entry of a legend in the column right of the
    /// plot that hides its series. An image cannot hold one (its children are presentational, axe
    /// nested-interactive), so the drawing is then a named group.
    /// </summary>
    internal bool HasControlInside =>
        _legends.Values.Any(legend => !IsOutside(legend) && LegendEntries(legend).Any(entry => CanToggle(legend, entry)));

    /// <summary>
    /// Widens the view box to <paramref name="aspectRatio"/> (width over height, 1 = square); null
    /// lets the chart choose, wide for a time series and square otherwise.
    /// </summary>
    internal void SetAspectRatio(double? aspectRatio)
    {
        if (Nullable.Equals(_explicitAspectRatio, aspectRatio)) return;
        _explicitAspectRatio = aspectRatio;
        Changed?.Invoke();
    }

    /// <summary>The label the category axis gives category <paramref name="index"/>, if any.</summary>
    internal string? CategoryLabel(int index)
    {
        var labels = _categoryAxes.Values.MaxBy(item => item.Count);
        return labels is not null && index >= 0 && index < labels.Count ? labels[index] : null;
    }

    /// <summary>The number of labels of the longest category axis, zero without one.</summary>
    internal int CategoryLabelCount => _categoryAxes.Values.Select(item => item.Count).DefaultIfEmpty(0).Max();

    /// <summary>
    /// Keeps the <see cref="LyraValueAxis.FormatValue"/> of an axis, or forgets it when null. Not a
    /// change of layout, so it notifies nobody: a host lambda is a new delegate on every render, and
    /// a notification would redraw the chart forever. The parts that read it render after the axis.
    /// </summary>
    internal void SetValueFormat(object owner, Func<double, string>? format)
    {
        _valueLabelWidth = null;
        if (format is null)
        {
            _valueFormats.Remove(owner);
        }
        else
        {
            _valueFormats[owner] = format;
        }
    }

    /// <summary>A value as the value axis writes it: its <c>FormatValue</c> when it has one, else the current culture.</summary>
    internal string FormatValue(double value) =>
        _valueFormats.Values.FirstOrDefault() is { } format ? format(value) : LyraChartGeometry.Display(value);

    /// <summary>
    /// The hover text of one point: its own label, else its category and value, so a category whose
    /// axis label was thinned out still names its date or name. The value is written in the current
    /// culture, the category and the value separated by <see cref="LyraChartGeometry.Separator"/>.
    /// </summary>
    internal string PointTitle(int index, LyraChartPoint point) =>
        point.Label ?? (CategoryLabel(index) is { } category
            ? LyraChartGeometry.Pair(category, LyraChartGeometry.Display(point.Y))
            : LyraChartGeometry.Display(point.Y));

    /// <summary>Whether a click on a line keeps its series alone (<see cref="LyraChart.IsolateLineOnClick"/>).</summary>
    internal bool IsolateLineOnClick { get; set; }

    /// <summary>Whether the parts carry their text for the package tooltip (<see cref="LyraChart.Tooltips"/>).</summary>
    internal bool Tooltips { get; set; } = true;

    /// <summary>
    /// The <c>data-lyra-tip</c> of a part: its text, or nothing without one or with the tooltips off. A part drawn
    /// outside a chart keeps its text. An SVG <c>title</c> would make the browser draw its own box as well.
    /// </summary>
    internal static string? Tip(LyraChartContext? context, string? text) =>
        context is { Tooltips: false } || string.IsNullOrWhiteSpace(text) ? null : text;

    /// <summary>Whether the series of colour <paramref name="colorIndex"/> is hidden through a legend entry.</summary>
    internal bool IsHidden(int colorIndex) => _hiddenColors.Contains(colorIndex);

    /// <summary>
    /// Whether a decoration drawn on <paramref name="data"/> (markers, data labels) belongs to a hidden
    /// series: one with the same points, so that hiding a series also hides what decorates it.
    /// </summary>
    internal bool IsDataHidden(IReadOnlyList<LyraChartPoint> data) =>
        _hiddenColors.Count > 0
        && _series.Any(item => item.Kind != LyraChartSeriesKind.Auxiliary && IsHidden(item.ColorIndex) && item.Data.SequenceEqual(data));

    /// <summary>
    /// Hides the series of colour <paramref name="colorIndex"/>, or shows it again: the value domain,
    /// the stacks and the column slots are computed again without it, and the chart redraws.
    /// </summary>
    internal void ToggleSeries(int colorIndex)
    {
        if (!_hiddenColors.Remove(colorIndex))
        {
            _hiddenColors.Add(colorIndex);
        }

        _domainsDirty = true;
        Changed?.Invoke();
    }

    /// <summary>
    /// Keeps the series of colour <paramref name="colorIndex"/> alone: every other is hidden as through its
    /// legend entry, so the value domain follows and the legend brings them back.
    /// </summary>
    internal void IsolateSeries(int colorIndex)
    {
        _hiddenColors.Clear();
        _hiddenColors.UnionWith(_series
            .Where(item => item.Kind != LyraChartSeriesKind.Auxiliary && item.ColorIndex != colorIndex)
            .Select(item => item.ColorIndex));
        _domainsDirty = true;
        Changed?.Invoke();
    }
    /// <summary>The categories shown, first and last index included; null while every category is shown.</summary>
    internal (int First, int Last)? Range => _range.Window;

    /// <summary>
    /// Shows only categories <paramref name="first"/> to <paramref name="last"/> (indexes, both
    /// included): the series, the category axis, the hover bands and the data table keep the points of
    /// those indexes, and the value and X domains are computed from them alone. One range per chart;
    /// the owner that set it is the one that can clear it.
    /// </summary>
    internal void SetRange(object owner, int first, int last) => RangeChanged(_range.Set(owner, first, last));

    /// <summary>Shows every category again, when <paramref name="owner"/> is the one that set the range.</summary>
    internal void ClearRange(object owner) => RangeChanged(_range.Clear(owner));

    private void RangeChanged(bool changed)
    {
        if (changed)
        {
            _domainsDirty = true;
            Changed?.Invoke();
        }
    }

    /// <summary>Whether category <paramref name="index"/> is shown: always without a range.</summary>
    internal bool InRange(int index) => _range.Contains(index);

    /// <summary>The first category shown: the start of the range, else the first category.</summary>
    internal int FirstCategory => _range.First;

    /// <summary>
    /// Where a point outside the range shown is sent by <see cref="ProjectCoordinates"/>: far above the
    /// view box, out of the clip the chart sets while a range is active. Only a decoration that walks
    /// its own points without asking <see cref="InRange"/> (data labels) ever lands there.
    /// </summary>
    internal const double OutOfRangeY = -1000;

    /// <summary>A series the plot draws: not hidden, or a decoration of a series that is not hidden.</summary>
    private bool IsDrawn(SeriesRegistration series) =>
        _hiddenColors.Count == 0
        || (series.Kind == LyraChartSeriesKind.Auxiliary ? !IsDataHidden(series.Data) : !IsHidden(series.ColorIndex));

    internal IEnumerable<SeriesRegistration> DrawnSeries => _series.Where(IsDrawn);

    /// <summary>Whether any series is registered, markers and data labels included: those carry tips too.</summary>
    internal bool HasSeries => _series.Count > 0;

    /// <summary>The series a data table lists: every drawn series (markers and data labels excepted), in the order they registered.</summary>
    internal IReadOnlyList<ChartSeriesView> TableSeries =>
        [.. _series.Where(item => item.Kind != LyraChartSeriesKind.Auxiliary).Select(item => new ChartSeriesView(item.Title, item.ColorIndex, item.Data) { ColorByPoint = item.ColorByPoint, IsTotal = item.IsTotal })];

    /// <summary>The lines the chart draws, a line hidden through the legend excepted, in the order they registered.</summary>
    internal IReadOnlyList<ChartSeriesView> LineSeries =>
        [.. DrawnSeries.Where(item => item.Kind == LyraChartSeriesKind.Line).Select(item => new ChartSeriesView(item.Title, item.ColorIndex, item.Data) { ColorByPoint = item.ColorByPoint, IsTotal = item.IsTotal })];

    /// <summary>The pie and donut series of the chart, in the order they registered.</summary>
    internal IReadOnlyList<PieRegistration> Pies => _pies;

    /// <summary>
    /// The entries a legend shows: its own <see cref="LegendRegistration.Items"/> when it has some,
    /// each taking the colour of the series at the same position (its position in the palette past the
    /// last series); otherwise the slices of the first pie, or else every titled series with its own
    /// colour.
    /// </summary>
    internal IReadOnlyList<LegendEntry> LegendEntries(LegendRegistration legend)
    {
        if (legend.Items is { Count: > 0 } items)
        {
            var drawn = TableSeries;
            return [.. items.Select((text, index) => index < drawn.Count
                ? new LegendEntry(text, ChartColor.Slot(drawn[index].ColorIndex), drawn[index].ColorIndex)
                : new LegendEntry(text, ChartColor.Slot(index), null))];
        }

        if (_pies.Count > 0)
        {
            return [.. _pies[0].Slices.Select((slice, index) => new LegendEntry(slice.Label, ChartColor.Slot(index), null))];
        }

        return [.. TableSeries
            .Where(series => !string.IsNullOrWhiteSpace(series.Title))
            .Select(series => new LegendEntry(series.Title!, ChartColor.Slot(series.ColorIndex), series.ColorIndex))];
    }

    /// <summary>
    /// The categories whose label is drawn: all of them when they fit, otherwise one every so many so
    /// that no two labels overlap, the first and the last always kept. Label widths are estimated
    /// (<see cref="ChartTextWidth"/>), so the step errs towards more room. While a range is shown, only the
    /// categories of the range are candidates, its first and last kept.
    /// </summary>
    internal IReadOnlyList<int> VisibleCategoryIndexes(IReadOnlyList<string> labels)
    {
        var (first, last) = _range.Bounds(labels.Count);
        var count = last - first + 1;
        if (count <= 2)
        {
            return [.. Enumerable.Range(first, Math.Max(0, count))];
        }

        var pitch = Math.Abs(CategoryPosition(first + 1, labels.Count) - CategoryPosition(first, labels.Count));
        var needed = Horizontal
            ? AxisFontSize * 1.3
            : labels.Skip(first).Take(count).Max(label => ChartTextWidth.Of(label, AxisFontSize)) + 1.5;
        return LyraChartRange.Thin(first, last, pitch <= 0 ? count : Math.Max(1, (int)Math.Ceiling(needed / pitch)));
    }

    /// <summary>Horizontal bars turn the chart: values run along the bottom, categories down the left.</summary>
    internal bool Horizontal => _series.Any(item => item.Kind is LyraChartSeriesKind.Bar or LyraChartSeriesKind.StackedBar);

    /// <summary>
    /// Columns and bars need bands, one per category, so a category label sits under the middle of
    /// its columns; lines alone are plotted edge to edge.
    /// </summary>
    internal bool Banded => _series.Any(item => IsBanded(item.Kind));

    internal int CategoryCount
    {
        get
        {
            if (_range.Window is { } range)
            {
                return Math.Max(1, range.Last - range.First + 1);
            }

            var labels = _categoryAxes.Values.Select(item => item.Count).DefaultIfEmpty(0).Max();
            var points = _series
                .Where(item => IsBanded(item.Kind))
                .Select(item => item.Data.Count)
                .DefaultIfEmpty(0)
                .Max();
            return Math.Max(1, Math.Max(labels, points));
        }
    }

    /// <summary>
    /// Adds or updates a series: its kind, its points, and the title and colour a legend and the data
    /// table name it with (none for markers and data labels, which only decorate another series).
    /// </summary>
    internal void RegisterSeries(object owner, LyraChartSeriesKind kind, IReadOnlyList<LyraChartPoint> data, string? title = null, int colorIndex = 0, bool colorByPoint = false, bool isTotal = false)
    {
        var snapshot = data.ToArray();
        var index = _series.FindIndex(item => ReferenceEquals(item.Owner, owner));
        if (index >= 0
            && _series[index].Kind == kind
            && _series[index].Title == title
            && _series[index].ColorIndex == colorIndex
            && _series[index].ColorByPoint == colorByPoint
            && _series[index].IsTotal == isTotal
            && _series[index].Data.SequenceEqual(snapshot))
        {
            return;
        }

        var registration = new SeriesRegistration(owner, kind, snapshot, title, colorIndex, colorByPoint) { IsTotal = isTotal };
        if (index >= 0)
        {
            _series[index] = registration;
        }
        else
        {
            _series.Add(registration);
        }
        _domainsDirty = true;
        Changed?.Invoke();
    }

    internal void UnregisterSeries(object owner)
    {
        if (_series.RemoveAll(item => ReferenceEquals(item.Owner, owner)) > 0)
        {
            _domainsDirty = true;
            Changed?.Invoke();
        }
    }

    /// <summary>Adds or updates a pie or donut series: its title and the slices it draws, positive values only.</summary>
    internal void RegisterPie(object owner, string? title, IReadOnlyList<LyraChartSlice> slices)
    {
        var snapshot = slices.ToArray();
        var index = _pies.FindIndex(item => ReferenceEquals(item.Owner, owner));
        if (index >= 0 && _pies[index].Title == title && _pies[index].Slices.SequenceEqual(snapshot))
        {
            return;
        }

        var registration = new PieRegistration(owner, title, snapshot);
        if (index >= 0)
        {
            _pies[index] = registration;
        }
        else
        {
            _pies.Add(registration);
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// The labels a pie cannot write whole beside its disc (<paramref name="texts"/>, one per slice), which the chart
    /// then lists under the drawing; null when they fit.
    /// </summary>
    internal void SetSliceLabels(object pie, IReadOnlyList<string>? texts, bool namesOnly)
    {
        if (_annotations.SetSliceLabels(pie, texts, namesOnly))
        {
            Changed?.Invoke();
        }
    }

    /// <summary>The slice labels listed under the drawing; names alone are left to a legend of the chart.</summary>
    internal IEnumerable<IReadOnlyList<string>> SliceLabelLists => _annotations.SliceLabelLists(_legends.Count > 0);

    /// <summary>Records an axis title, so the plot leaves it its place.</summary>
    internal void RegisterAxisTitle(object owner, bool vertical)
    {
        if (_annotations.SetAxisTitle(owner, vertical))
        {
            Changed?.Invoke();
        }
    }

    internal void UnregisterAxisTitle(object owner)
    {
        if (_annotations.RemoveAxisTitle(owner))
        {
            Changed?.Invoke();
        }
    }

    internal void UnregisterPie(object owner)
    {
        _annotations.SetSliceLabels(owner, null, namesOnly: false);
        if (_pies.RemoveAll(item => ReferenceEquals(item.Owner, owner)) > 0)
        {
            Changed?.Invoke();
        }
    }

    internal void RegisterValueAxis(object owner, double minimum, double maximum)
    {
        var wasAutomatic = _automaticValueAxes.Remove(owner);
        var bounds = (minimum, maximum);
        if (!wasAutomatic && _valueAxes.TryGetValue(owner, out var current) && current == bounds)
        {
            return;
        }
        _valueAxes[owner] = bounds;
        _domainsDirty = true;
        Changed?.Invoke();
    }

    /// <summary>An axis whose bounds follow the series, rounded outward for <paramref name="tickCount"/> graduations.</summary>
    internal void RegisterAutomaticValueAxis(object owner, int tickCount)
    {
        _valueAxes.Remove(owner);
        if (_automaticValueAxes.TryGetValue(owner, out var current) && current == tickCount)
        {
            return;
        }
        _automaticValueAxes[owner] = tickCount;
        _domainsDirty = true;
        Changed?.Invoke();
    }

    /// <summary>The value bounds the plot uses, for an automatic axis to draw its graduations on.</summary>
    internal (double Minimum, double Maximum) ValueBounds => ValueDomain;

    internal void UnregisterValueAxis(object owner)
    {
        _valueFormats.Remove(owner);
        if (_valueAxes.Remove(owner) | _automaticValueAxes.Remove(owner))
        {
            _domainsDirty = true;
            Changed?.Invoke();
        }
    }

    internal void RegisterCategoryAxis(object owner, IReadOnlyList<string> labels)
    {
        var snapshot = labels.ToArray();
        if (_categoryAxes.TryGetValue(owner, out var current) && current.SequenceEqual(snapshot))
        {
            return;
        }
        _categoryAxes[owner] = snapshot;
        Changed?.Invoke();
    }

    internal void UnregisterCategoryAxis(object owner)
    {
        if (_categoryAxes.Remove(owner))
        {
            Changed?.Invoke();
        }
    }

    internal void RegisterLegend(object owner, LegendRegistration legend)
    {
        if (_legends.TryGetValue(owner, out var current) && current.SameAs(legend))
        {
            return;
        }
        _legends[owner] = legend;
        Changed?.Invoke();
    }

    internal void UnregisterLegend(object owner)
    {
        if (_legends.Remove(owner))
        {
            Changed?.Invoke();
        }
    }

    internal string Points(object owner) => string.Join(' ', _range.Points(GetSeries(owner).Data).Select(Project));

    /// <summary>The outline of an area series, see <see cref="ChartBandLayout.AreaPoints"/>.</summary>
    internal string AreaPoints(object owner, bool stacked) => _bands.AreaPoints(owner, stacked);

    /// <summary>A column inside its category band, see <see cref="ChartBandLayout.ColumnRect"/>.</summary>
    internal (double X, double Y, double Width, double Height) ColumnRect(object owner, int index, bool stacked) => _bands.ColumnRect(owner, index, stacked);

    /// <summary>A horizontal bar inside its category band, see <see cref="ChartBandLayout.BarRect"/>.</summary>
    internal (double X, double Y, double Width, double Height) BarRect(object owner, int index, bool stacked) => _bands.BarRect(owner, index, stacked);

    double IChartBandSource.PlotTop => Top;

    double IChartBandSource.PlotBottom => Bottom;

    IEnumerable<SeriesRegistration> IChartBandSource.DrawnSeries => DrawnSeries;

    int IChartBandSource.FirstCategory => FirstCategory;

    int IChartBandSource.CategoryCount => CategoryCount;

    double IChartBandSource.PlotLeft => PlotLeft;

    double IChartBandSource.PlotRight => PlotRight;

    SeriesRegistration IChartBandSource.GetSeries(object owner) => GetSeries(owner);

    bool IChartBandSource.InRange(int index) => InRange(index);

    string IChartBandSource.Project(double x, double y) => Project(x, y);

    double IChartBandSource.ValueToY(double value) => ValueToY(value);

    double IChartBandSource.ValueToX(double value) => ValueToX(value);

    /// <summary>
    /// The rectangles of the column or bar series drawn on <paramref name="data"/>, one per point, with
    /// the colour each one takes, so that a decoration on the same points can read on them. Null when
    /// no such series is registered, or when several of different colours share these points, since the
    /// data alone cannot say which one the decoration sits on.
    /// </summary>
    internal IReadOnlyList<ChartBar>? BarsOf(IReadOnlyList<LyraChartPoint> data)
    {
        var matching = _series.FindAll(item => IsBanded(item.Kind) && item.Data.SequenceEqual(data));
        if (matching.Count == 0 || matching.Exists(item => item.ColorIndex != matching[0].ColorIndex || item.ColorByPoint != matching[0].ColorByPoint))
        {
            return null;
        }

        var series = matching[0];
        var stacked = series.Kind is LyraChartSeriesKind.StackedColumn or LyraChartSeriesKind.StackedBar;
        var horizontal = series.Kind is LyraChartSeriesKind.Bar or LyraChartSeriesKind.StackedBar;
        var bars = new ChartBar[series.Data.Count];
        for (var index = 0; index < bars.Length; index++)
        {
            var (_, _, width, height) = horizontal ? BarRect(series.Owner, index, stacked) : ColumnRect(series.Owner, index, stacked);
            bars[index] = new ChartBar(width, height, series.ColorByPoint ? series.ColorIndex + index : series.ColorIndex);
        }

        return bars;
    }

    internal string Project(LyraChartPoint point) => Project(point.X, point.Y);

    /// <summary>
    /// Where a data point lands: its X along the categories, its value across them. While a range is
    /// shown, a point whose X lies outside the X of the categories shown lands at <see cref="OutOfRangeY"/>.
    /// </summary>
    internal (double X, double Y) ProjectCoordinates(LyraChartPoint point) =>
        _range.Window is not null && (point.X < XDomain.Minimum || point.X > XDomain.Maximum)
            ? (PlotLeft, OutOfRangeY)
            : Horizontal
            ? (ValueToX(point.Y), XToPosition(point.X, Top, Bottom))
            : (XToPosition(point.X, PlotLeft, PlotRight), ValueToY(point.Y));

    /// <summary>The SVG y of a value on a vertical value axis.</summary>
    internal double ValueToY(double value) => Bottom - (Ratio(value, ValueDomain) * (Bottom - Top));

    /// <summary>The SVG x of a value on a horizontal value axis.</summary>
    internal double ValueToX(double value) => PlotLeft + (Ratio(value, ValueDomain) * (PlotRight - PlotLeft));

    /// <summary>
    /// Where the label of category <paramref name="index"/> of <paramref name="count"/> sits along the
    /// category axis: in the middle of its band when the chart has bands, edge to edge otherwise. While a
    /// range is shown, the categories of the range share the axis and <paramref name="count"/> is theirs.
    /// </summary>
    internal double CategoryPosition(int index, int count)
    {
        (index, count) = _range.Local(index, count);

        var (start, end) = Horizontal ? (Top, Bottom) : (PlotLeft, PlotRight);
        if (Banded)
        {
            var band = (end - start) / Math.Max(1, count);
            return start + ((index + 0.5) * band);
        }

        return count <= 1 ? (start + end) / 2 : start + (index * (end - start) / (count - 1));
    }

    private static bool IsBanded(LyraChartSeriesKind kind) =>
        kind is LyraChartSeriesKind.Bar or LyraChartSeriesKind.StackedBar or LyraChartSeriesKind.Column or LyraChartSeriesKind.StackedColumn;

    internal string Project(double x, double y)
    {
        var point = ProjectCoordinates(new LyraChartPoint(x, y));
        return $"{LyraChartGeometry.Number(point.X)},{LyraChartGeometry.Number(point.Y)}";
    }

    /// <summary>
    /// Places an X value between two edges. With bands the extreme values land in the middle of the
    /// first and last bands, so a line drawn over columns passes above their centres.
    /// </summary>
    private double XToPosition(double x, double start, double end)
    {
        if (Banded)
        {
            var half = (end - start) / CategoryCount / 2;
            start += half;
            end -= half;
        }

        return start + (Ratio(x, XDomain) * (end - start));
    }

    private (double Minimum, double Maximum) XDomain
    {
        get
        {
            EnsureDomains();
            return _xDomain;
        }
    }

    private (double Minimum, double Maximum) ValueDomain
    {
        get
        {
            EnsureDomains();
            return _valueDomain;
        }
    }

    private void EnsureDomains()
    {
        if (!_domainsDirty)
        {
            return;
        }

        var xValues = DrawnSeries.SelectMany(item => _range.Points(item.Data)).Select(point => point.X).ToArray();
        _xDomain = LyraChartGeometry.Expand(xValues.Length == 0 ? (0d, 1d) : (xValues.Min(), xValues.Max()));

        if (_valueAxes.Count > 0)
        {
            _valueDomain = LyraChartGeometry.Expand((_valueAxes.Values.Min(item => item.Minimum), _valueAxes.Values.Max(item => item.Maximum)));
        }
        else
        {
            var values = new List<double> { 0 };
            foreach (var series in DrawnSeries.Where(item => item.Kind is not LyraChartSeriesKind.StackedArea and not LyraChartSeriesKind.StackedColumn and not LyraChartSeriesKind.StackedBar))
            {
                values.AddRange(_range.Points(series.Data).Select(point => point.Y));
            }
            foreach (var kind in new[] { LyraChartSeriesKind.StackedArea, LyraChartSeriesKind.StackedColumn, LyraChartSeriesKind.StackedBar })
            {
                var stacked = DrawnSeries.Where(item => item.Kind == kind).ToArray();
                var maximumCount = stacked.Length == 0 ? 0 : stacked.Max(item => item.Data.Count);
                for (var index = 0; index < maximumCount; index++)
                {
                    if (!InRange(index))
                    {
                        continue;
                    }

                    var positive = stacked.Where(item => index < item.Data.Count).Select(item => item.Data[index].Y).Where(value => value > 0).Sum();
                    var negative = stacked.Where(item => index < item.Data.Count).Select(item => item.Data[index].Y).Where(value => value < 0).Sum();
                    values.Add(positive);
                    values.Add(negative);
                }
            }
            _valueDomain = _automaticValueAxes.Count > 0
                ? LyraChartGeometry.RoundOutward(values.Min(), values.Max(), _automaticValueAxes.Values.Max())
                : LyraChartGeometry.Expand((values.Min(), values.Max()));
        }

        DomainCalculationCount++;
        _valueLabelWidth = null;
        _domainsDirty = false;
    }

    internal SeriesRegistration GetSeries(object owner) =>
        _series.First(item => ReferenceEquals(item.Owner, owner));

    private static double Ratio(double value, (double Minimum, double Maximum) domain) =>
        Math.Clamp((value - domain.Minimum) / (domain.Maximum - domain.Minimum), 0, 1);

    /// <summary>
    /// Outside the drawing, as an HTML list, when asked (below or above), or, for
    /// <see cref="LyraLegendPlacement.Auto"/>, below when the longest entry needs a wider column than
    /// the default one and than a fifth of the view box.
    /// </summary>
    private bool IsOutside(LegendRegistration legend) => legend.Placement switch
    {
        LyraLegendPlacement.Bottom or LyraLegendPlacement.Top => true,
        LyraLegendPlacement.Right => !FitsBeside(legend),
        _ => ColumnNeeded(legend) > Math.Max(DefaultLegendColumn, 0.2 * ViewWidth) || !FitsBeside(legend)
    };

    // A measured chart whose readable text no longer fits the column right of the plot lists the legend below.
    private bool FitsBeside(LegendRegistration legend) =>
        !IsMeasured || (ColumnNeeded(legend) <= 0.4 * ViewWidth && Top + (LegendEntries(legend).Count * LegendRowHeight) <= 100);

    /// <summary>The height of one entry of the legend drawn right of the plot.</summary>
    internal double LegendRowHeight => Math.Max(5, TextSize * 1.3);

    private double ColumnNeeded(LegendRegistration legend) =>
        LegendTextOffset + LegendEntries(legend).Select(entry => ChartTextWidth.Of(entry.Text, TextSize)).DefaultIfEmpty(0).Max() + 1;

    /// <summary>
    /// One entry of a legend: its text, the palette slot of its swatch and, for an entry that names a
    /// series, the colour index of that series, which a click on the entry hides or shows (null for a
    /// pie slice or an entry past the last series).
    /// </summary>
    internal readonly struct LegendEntry(string text, int colorSlot, int? seriesColor)
    {
        public string Text { get; } = text;
        public int ColorSlot { get; } = colorSlot;
        public int? SeriesColor { get; } = seriesColor;
    }

    /// <summary>Whether a click on <paramref name="entry"/> of <paramref name="legend"/> hides or shows its series.</summary>
    internal static bool CanToggle(LegendRegistration legend, LegendEntry entry) => legend.AllowToggle && entry.SeriesColor is not null;

    /// <summary>Whether the series an entry names is hidden.</summary>
    internal bool IsEntryHidden(LegendEntry entry) => entry.SeriesColor is { } color && IsHidden(color);

    /// <summary>A drawn series as a legend and a data table see it.</summary>
    internal sealed class ChartSeriesView(string? title, int colorIndex, IReadOnlyList<LyraChartPoint> data)
    {
        /// <summary>Whether each point takes a colour of its own, from <see cref="ColorIndex"/> on.</summary>
        public bool ColorByPoint { get; init; }

        /// <summary>Whether the series is the total of the others.</summary>
        public bool IsTotal { get; init; }

        public string? Title { get; } = title;
        public int ColorIndex { get; } = colorIndex;
        public IReadOnlyList<LyraChartPoint> Data { get; } = data;
    }

    /// <summary>The size of a column or bar in the drawing, and the colour it is filled with.</summary>
    internal readonly struct ChartBar(double width, double height, int colorIndex)
    {
        public double Width { get; } = width;
        public double Height { get; } = height;
        public int ColorIndex { get; } = colorIndex;
    }

    /// <summary>A pie or donut series: its title and its slices, positive values only, in the order they are drawn.</summary>
    internal sealed class PieRegistration(object owner, string? title, IReadOnlyList<LyraChartSlice> slices)
    {
        public object Owner { get; } = owner;
        public string? Title { get; } = title;
        public IReadOnlyList<LyraChartSlice> Slices { get; } = slices;
    }

    internal sealed class SeriesRegistration(object owner, LyraChartSeriesKind kind, IReadOnlyList<LyraChartPoint> data, string? title, int colorIndex, bool colorByPoint = false)
    {
        public object Owner { get; } = owner;
        public LyraChartSeriesKind Kind { get; } = kind;
        public IReadOnlyList<LyraChartPoint> Data { get; } = data;
        public string? Title { get; } = title;
        public int ColorIndex { get; } = colorIndex;
        public bool ColorByPoint { get; } = colorByPoint;
        public bool IsTotal { get; init; }
    }
}
