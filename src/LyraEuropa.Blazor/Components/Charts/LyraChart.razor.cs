namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A chart drawn in SVG from its parts: series (<see cref="LyraLineSeries"/>, <see cref="LyraAreaSeries"/>,
/// <see cref="LyraColumnSeries"/>, <see cref="LyraPieSeries"/>), axes, grid lines, legend and titles, all
/// laid out on one shared plot.
/// </summary>
/// <remarks>
/// <para>
/// Text is never shown under 12 CSS pixels once the page is interactive: the chart measures the width it is
/// drawn at, writes its text larger in the drawing when it would be smaller, and makes room for it (category
/// and value labels thinned out, margins widened, a wide drawing kept at least 176 pixels high, a legend or
/// the labels of a pie that no longer fit moved under the drawing). A chart rendered without interactivity
/// keeps the sizes of the drawing, which shrink with it.
/// </para>
/// <para>For assistive technology the drawing is one image named by <see cref="Label"/> and described by
/// <see cref="Description"/> when it is set. Its data is read from a table after it: the table of the
/// host in <see cref="DataTableContent"/>, shown to everyone, or else one the chart writes itself,
/// visually hidden, with a row per category and a column per series (one table per pie). Numbers there
/// and on the chart are written in the current culture.
/// </para>
/// </remarks>
public partial class LyraChart
{
    private readonly LyraChartContext _context = new();
    private readonly string _generatedId = $"lyra-chart-{Guid.NewGuid():N}";
    private bool _aspectRatioSet;
    private ElementReference _figure;
    private ElementReference _drawing;
    private ChartSizeWatcher? _sizeWatcher;
    private LyraChartTooltipCards? _cards;
    private IJSObjectReference? _module;
    private LyraPackageTooltips? _tooltips;
    private string? _appliedMaxHeight;
    private bool _disposed;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>The accessible name of the chart, and the caption of the data table it writes.</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;

    /// <summary>A sentence on what the chart shows, read after its name; none when null (the default).</summary>
    [Parameter] public string? Description { get; set; }

    /// <summary>The parts of the chart: series, axes, grid lines, legend, axis titles.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// A data table of the host, shown under the chart for everyone. Null (the default), the chart writes
    /// a visually hidden table of its series for screen readers instead.
    /// </summary>
    [Parameter] public RenderFragment? DataTableContent { get; set; }

    /// <summary>
    /// HTML parts drawn under the drawing, before a legend below it, that share the chart's layout: a
    /// <see cref="LyraRangeNavigator"/>, which then limits the chart to the categories it selects. Null (the
    /// default) draws nothing there.
    /// </summary>
    [Parameter] public RenderFragment? FooterContent { get; set; }

    /// <summary>
    /// Width over height of the drawing. A wider value lets a line, area or column chart fill a wide,
    /// low card: the plot stretches, text keeps its size and a pie stays centred. Values under 1 are
    /// treated as 1. Left unset, the chart chooses: 2 for a time series (more than 12 categories on
    /// a vertical chart), 1 (square) otherwise; any value set, 1 included, is kept as given.
    /// </summary>
    [Parameter] public double AspectRatio { get; set; } = 1;

    /// <summary>
    /// One hover text per category instead of one per point: hovering anywhere in a category's band
    /// of the plot shows the category, then each series' title and value there, one line per series
    /// in their order, the values written by the <see cref="LyraValueAxis.FormatValue"/> of the
    /// chart's value axis (the current culture without one). The bands lie over the series, so the
    /// per-point hover texts give way to them; they are hidden from assistive technology, which reads
    /// the data table. Off by default: each point, column or marker keeps its own hover text.
    /// </summary>
    [Parameter] public bool SharedTooltip { get; set; }

    /// <summary>
    /// Shows the shared tooltip as a card: the category as its title, then a row per series with its colour, its
    /// name, its value and its share, the total, and a small ring of the shares when there are two parts or more and
    /// none is negative. It implies <see cref="SharedTooltip"/>, follows the pointer, opens on a tap (a tap outside
    /// closes it) and with the keyboard (Tab onto the plot, then the arrow keys, Home, End; Escape closes it), and
    /// stays inside the window. The card needs interactivity. Off by default: the shared tooltip stays a text.
    /// </summary>
    [Parameter] public bool ShowTooltipCard { get; set; }

    /// <summary>
    /// Writes a value in the tooltip card; null (the default) writes it as the <see cref="LyraValueAxis.FormatValue"/>
    /// of the chart does (the current culture without one).
    /// </summary>
    [Parameter] public Func<double, string>? FormatTooltipValue { get; set; }

    /// <summary>
    /// Whether the tooltip card gives the total, the shares and their ring; on by default. Turn it off for series
    /// that do not add up (a count beside an average): every series is then a plain row.
    /// </summary>
    [Parameter] public bool ShowTooltipTotal { get; set; } = true;

    /// <summary>
    /// Shows what the pointer is on. Anywhere on a line, the nearest point takes a dot and shows its text
    /// in the package tooltip: the <see cref="LyraChartPoint.Label"/> of the point, else the series, the
    /// category and the value. A column or bar under the pointer stands out from the others. On by default;
    /// <c>false</c> leaves the drawing still. A <see cref="SharedTooltip"/> lies over the series and replaces
    /// both.
    /// </summary>
    [Parameter] public bool HighlightOnHover { get; set; } = true;

    /// <summary>
    /// Shows the text of a part (a point, a column or bar, a slice, a masked label) in the package tooltip, at once
    /// and at the pointer. On by default; <c>false</c> leaves the parts without a tooltip. The chart itself has none,
    /// its name is for assistive technology; a host that wants one puts <c>data-lyra-tip</c> on the chart.
    /// A <see cref="SharedTooltip"/> keeps its own text.
    /// </summary>
    [Parameter] public bool Tooltips { get; set; } = true;

    /// <summary>
    /// A click on a line keeps its series alone: the others are hidden as through their legend entries, an
    /// automatic value axis follows what is left, and a <see cref="LyraLegend"/> with
    /// <see cref="LyraLegend.AllowToggle"/> brings them back. The click lands on the hover zones of the lines, so
    /// it needs <see cref="HighlightOnHover"/>, no <see cref="SharedTooltip"/>, and interactivity. Off by default.
    /// </summary>
    [Parameter] public bool IsolateLineOnClick { get; set; }

    /// <summary>
    /// The narrowest the chart is drawn: in a narrower card (a phone) it keeps this width and scrolls
    /// sideways in its card, its legends and its <see cref="FooterContent"/> (a range navigator) with it,
    /// instead of shrinking until its text cannot be read. <see cref="LyraChartMinWidth.Auto"/> chooses
    /// it from the width over height of the drawing, for a chart rendered without interactivity: an
    /// interactive one keeps its text readable at any width and takes no minimum from <c>Auto</c>. A host
    /// sets a length of its own through the <c>--lyra-chart-min-width</c> property of its stylesheet, which
    /// applies either way; <see cref="LyraChartMinWidth.None"/>, the default, lets the chart shrink to any size.
    /// </summary>
    [Parameter] public LyraChartMinWidth MinWidth { get; set; } = LyraChartMinWidth.None;

    /// <summary>
    /// The tallest the drawing is shown, as a CSS length (<c>20rem</c>, <c>480px</c>, <c>60vh</c>), or
    /// <c>none</c> for no ceiling. Null, the default, keeps the ceiling of the stylesheet:
    /// <c>min(32rem, 70vh)</c>, which a host changes for every chart through the
    /// <c>--lyra-chart-max-height</c> property of its stylesheet. Capped, the drawing keeps its
    /// proportions: it is fitted whole in the middle of the width of its card, its text scaled with it;
    /// the legends and the <see cref="FooterContent"/> keep the whole width. The value is written by the
    /// interop script as a CSS custom property (never as a style attribute), so a chart rendered without
    /// interactivity keeps the stylesheet ceiling.
    /// </summary>
    [Parameter] public string? MaxHeight { get; set; }

    // The class of the minimum width; Auto takes about 12.5rem per unit of the drawing's width over height.
    private string? MinWidthClass
    {
        get
        {
            if (MinWidth == LyraChartMinWidth.None)
            {
                return null;
            }

            return (_context.ViewWidth / 100) switch
            {
                <= 1.2 => "lyra-chart--min-small",
                <= 1.8 => "lyra-chart--min-medium",
                <= 2.5 => "lyra-chart--min-large",
                <= 3.5 => "lyra-chart--min-xlarge",
                _ => "lyra-chart--min-widest"
            };
        }
    }

    // A chart the page measures, or will measure as soon as it is interactive, takes no minimum of its own (the
    // stylesheet drops the one Auto derives from its shape) and has its smallest height from the first paint on.
    private string? LiveClass => _context.IsMeasured || AssignedRenderMode is not null ? "lyra-chart--live" : null;

    private string? TextSizeAttribute => _context.IsMeasured ? LyraChartGeometry.Number(_context.TextSize) : null;

    private bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    /// <summary>The bands of the shared tooltip, after the parts of the chart; nothing when it is off.</summary>
    private RenderFragment? SharedTooltipLayer => SharedBands
        ? builder =>
        {
            builder.OpenComponent<LyraChartSharedTooltip>(0);
            builder.AddComponentParameter(1, nameof(LyraChartSharedTooltip.Context), _context);
            builder.AddComponentParameter(2, nameof(LyraChartSharedTooltip.SeriesName), (Func<LyraChartContext.ChartSeriesView, int, string>)SeriesName);
            builder.AddComponentParameter(3, nameof(LyraChartSharedTooltip.Card), ShowTooltipCard);
            if (ShowTooltipCard)
            {
                builder.AddComponentParameter(4, nameof(LyraChartSharedTooltip.SliderLabel), Localize("ChartCategoryColumn"));
                builder.AddComponentParameter(5, nameof(LyraChartSharedTooltip.Ready), (Action)RefreshCards);
            }

            builder.CloseComponent();
        }
        : null;

    /// <summary>The cards of the tooltip, after the drawing; nothing when the tooltip is a text or off.</summary>
    private RenderFragment? TooltipCardLayer => ShowTooltipCard
        ? builder =>
        {
            builder.OpenComponent<LyraChartTooltipCards>(0);
            builder.AddComponentParameter(1, nameof(LyraChartTooltipCards.Context), _context);
            builder.AddComponentParameter(2, nameof(LyraChartTooltipCards.SeriesName), (Func<LyraChartContext.ChartSeriesView, int, string>)SeriesName);
            builder.AddComponentParameter(3, nameof(LyraChartTooltipCards.FormatValue), FormatTooltipValue);
            builder.AddComponentParameter(4, nameof(LyraChartTooltipCards.ShowTotal), ShowTooltipTotal);
            builder.AddComponentParameter(5, nameof(LyraChartTooltipCards.TotalName), Localize("ChartTooltipTotal"));
            builder.AddComponentReferenceCapture(6, cards => _cards = (LyraChartTooltipCards)cards);
            builder.CloseComponent();
        }
        : null;

    // The bands render after the parts: the cards, which render before them, read the chart again then.
    // No cards yet when the host turns them on in the render batch that draws the chart without them: they read it when
    // they are created, in the render that follows.
    private void RefreshCards() => _cards?.Refresh();

    // One band per category over the plot, for the shared tooltip, as a text or as a card.
    private bool SharedBands => SharedTooltip || ShowTooltipCard;

    /// <summary>Whether the lines take their hover: the bands of a shared tooltip would cover it.</summary>
    private bool PointHover => HighlightOnHover && !SharedBands;

    private string? HighlightClass => PointHover ? null : "lyra-chart--no-highlight";

    private string? IsolateClass => PointHover && IsolateLineOnClick ? "lyra-chart--isolate-line" : null;

    /// <summary>The hover zones of the points of the lines, after the parts of the chart; nothing when it is off.</summary>
    private RenderFragment? PointHoverLayer => PointHover
        ? builder =>
        {
            builder.OpenComponent<LyraChartPointHover>(0);
            builder.AddComponentParameter(1, nameof(LyraChartPointHover.Context), _context);
            builder.CloseComponent();
        }
        : null;

    /// <summary>An entry of an HTML legend, dimmed while the series it names is hidden.</summary>
    private string LegendItemClass(LyraChartContext.LegendEntry entry) =>
        _context.IsEntryHidden(entry) ? "lyra-chart__legend-item lyra-chart__legend-item--hidden" : "lyra-chart__legend-item";

    // Bound to the button of an entry that can toggle, which names a series by its colour.
    private void ToggleSeries(LyraChartContext.LegendEntry entry) => _context.ToggleSeries(entry.SeriesColor!.Value);

    // Measured, the text is sized by the chart; else the stylesheet enlarges the axis text of a wide chart on a phone.
    private string SvgClass => _context.IsMeasured
        ? "lyra-chart__svg lyra-chart__svg--measured"
        : _context.IsWide ? "lyra-chart__svg lyra-chart__svg--wide" : "lyra-chart__svg";

    private string ViewBox => FormattableString.Invariant($"{_context.ViewLeft:0.###} 0 {_context.ViewWidth:0.###} 100");

    private string DescriptionId => $"{Id ?? _generatedId}-description";

    /// <summary>The id of the clip of the parts, only while a range is shown.</summary>
    private string? ClipId => _context.Range is null ? null : $"{Id ?? _generatedId}-clip";

    private string? ClipReference => ClipId is null ? null : $"url(#{ClipId})";

    private string ClipLeft => LyraChartGeometry.Number(_context.ViewLeft - 10);

    private string ClipWidth => LyraChartGeometry.Number(_context.ViewWidth + 20);

    /// <summary>Notes whether <see cref="AspectRatio"/> is among the parameters given, then sets them.</summary>
    /// <param name="parameters">The parameters supplied by the parent.</param>
    /// <returns>The task of the base implementation.</returns>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        _aspectRatioSet = parameters.TryGetValue<double>(nameof(AspectRatio), out _);
        return base.SetParametersAsync(parameters);
    }

    /// <summary>
    /// Hands the aspect ratio to the layout: the value given, when it was set or differs from 1, else
    /// none, so the layout chooses from the series.
    /// </summary>
    /// <exception cref="ArgumentException"><see cref="MaxHeight"/> is neither a CSS length nor <c>none</c>.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (MaxHeight is not null and not "none" && !CssLength.IsHeight(MaxHeight))
        {
            throw new ArgumentException($"'{MaxHeight}' is not a CSS length {nameof(LyraChart)} accepts for {nameof(MaxHeight)} (a number followed by px, rem, em, vh or %, or none).", nameof(MaxHeight));
        }

        // A preset may set the ratio without the markup naming it: a value other than the default counts as set.
        _context.SetAspectRatio(_aspectRatioSet || AspectRatio != 1 ? AspectRatio : null);
        _context.Tooltips = Tooltips;
        _context.IsolateLineOnClick = IsolateLineOnClick;
    }

    /// <summary>Starts listening to the layout of the parts, and redraws the chart whenever it changes.</summary>
    protected override void OnInitialized() => _context.Changed += HandleProjectionChanged;

    private void HandleProjectionChanged() => _ = InvokeAsync(StateHasChanged);

    /// <summary>The column header of a series in the data table: its title, else "Series 2".</summary>
    private string SeriesName(LyraChartContext.ChartSeriesView series, int index) =>
        string.IsNullOrWhiteSpace(series.Title) ? Localize("ChartSeriesFallback", index + 1) : series.Title;

    /// <summary>The row header of a category: its axis label, else the X value of the first series that has the row.</summary>
    private string RowName(IReadOnlyList<LyraChartContext.ChartSeriesView> series, int row) =>
        _context.CategoryLabel(row)
        ?? series.Where(item => row < item.Data.Count).Select(item => LyraChartGeometry.Display(item.Data[row].X)).First();

    /// <summary>
    /// Turns the package tooltips on, hands a <see cref="MaxHeight"/> that changed to the interop script (loaded
    /// only once a value has to be written), then watches the size of the drawing for the size of its text.
    /// </summary>
    /// <param name="firstRender">Whether this is the first render.</param>
    /// <returns>The task of the write.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_disposed && _tooltips is null && (Tooltips || SharedBands || HighlightOnHover) && (_context.HasSeries || _context.Pies.Count > 0))
        {
            _tooltips = new LyraPackageTooltips(JavaScript);
            await _tooltips.InstallAsync();
        }

        await ApplyMaxHeightAsync();
        if (!_disposed)
        {
            _sizeWatcher ??= new ChartSizeWatcher(JavaScript, OnSizedAsync);
            await _sizeWatcher.WatchAsync(_drawing);
        }
    }

    // The ceiling of the drawing, handed to the interop script when it changed.
    private async Task ApplyMaxHeightAsync()
    {
        if (_disposed || string.Equals(MaxHeight, _appliedMaxHeight, StringComparison.Ordinal))
        {
            return;
        }

        var maxHeight = MaxHeight;
        // A lost circuit ends the call here: the page is gone; nothing left to size.
        _ = await ScriptCall.RunAsync(async () =>
        {
            // A chart disposed while the import was pending releases the module on arrival.
            _module ??= await LyraScriptModule.ImportAsync(JavaScript, LyraModules.Interop, () => _disposed);
            if (_module is not null && !_disposed)
            {
                await _module.InvokeVoidAsync("applyChartMaxHeight", _figure, maxHeight);
                _appliedMaxHeight = maxHeight;
            }
        });
    }

    // The page measured the drawing: the text takes the size that stays readable there.
    private Task OnSizedAsync(double width, double maximumHeight) =>
        InvokeAsync(() => _context.SetDrawingSize(width, maximumHeight));

    /// <summary>Stops listening to the layout of the parts.</summary>
    public void Dispose()
    {
        _context.Changed -= HandleProjectionChanged;
        GC.SuppressFinalize(this);
    }

    /// <summary>Stops listening to the layout of the parts and releases the interop script, if it was loaded.</summary>
    /// <returns>The task of the release.</returns>
    public async ValueTask DisposeAsync()
    {
        // Several releases in turn: the limit is that of the whole disposal, not of each of them.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
    }

    private async Task DisposeScriptsAsync()
    {
        _disposed = true;
        Dispose();
        if (_tooltips is not null)
        {
            await _tooltips.DisposeAsync();
        }

        if (_sizeWatcher is not null)
        {
            await _sizeWatcher.DisposeAsync();
        }

        if (_module is null)
        {
            return;
        }

        // A lost circuit ends the call here: the page is gone with the script.
        _ = await ScriptCall.ReleaseAsync(async () =>
        {
            await _module.DisposeAsync();
        });
    }
}
