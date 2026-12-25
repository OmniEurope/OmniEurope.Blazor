namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The axis of values, with its graduations: on the left of a vertical chart, along the bottom of a
/// horizontal one. Its bounds set the value domain of the chart, fixed or taken from the series.
/// </summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its chart, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraValueAxis
{
    private LyraChartContext? _standalone;
    [CascadingParameter] private LyraChartContext? ChartContext { get; set; }

    /// <summary>The lowest value of the axis, unless <see cref="Automatic"/>.</summary>
    [Parameter] public double Minimum { get; set; }

    /// <summary>The highest value of the axis, unless <see cref="Automatic"/>; greater than <see cref="Minimum"/>.</summary>
    [Parameter] public double Maximum { get; set; } = 100;

    /// <summary>
    /// Takes the bounds from the series instead of <see cref="Minimum"/> and <see cref="Maximum"/>: from zero (or the
    /// lowest negative value) up to the highest value, both rounded outward to a step of 1, 2, 2.5 or 5 times a power
    /// of ten, so the graduations read as round numbers and no value is cut off. Off by default.
    /// </summary>
    [Parameter] public bool Automatic { get; set; }

    /// <summary>Number of intervals between graduations, 5 by default and at least 1; the axis writes one more value than this.</summary>
    [Parameter] public int TickCount { get; set; } = 5;

    /// <summary>Writes a graduation as text; by default the number in the current culture, at most three decimals.</summary>
    [Parameter] public Func<double, string>? FormatValue { get; set; }

    /// <summary>The chart's layout, or one of its own when the axis is drawn outside a chart.</summary>
    private LyraChartContext Context => ChartContext ?? (_standalone ??= new LyraChartContext());

    private IEnumerable<double> Ticks
    {
        get
        {
            var (minimum, maximum) = Automatic ? Context.ValueBounds : (Minimum, Maximum);
            return Enumerable.Range(0, TickCount + 1)
                .Select(index => minimum + ((maximum - minimum) * index / TickCount));
        }
    }

    /// <summary>
    /// Registers the axis with the chart (or with its own layout outside a chart): automatic, with its
    /// tick count, or with its fixed bounds, and its <see cref="FormatValue"/>, which the chart's
    /// shared tooltip writes its values with.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="TickCount"/> is zero or less, or fixed bounds where <see cref="Maximum"/> is not greater than <see cref="Minimum"/>.
    /// </exception>
    protected override void OnParametersSet()
    {
        if (TickCount <= 0) throw new ArgumentOutOfRangeException(nameof(TickCount), TickCount, "TickCount must be greater than zero.");
        Context.SetValueFormat(this, FormatValue);
        if (Automatic)
        {
            Context.RegisterAutomaticValueAxis(this, TickCount);
            return;
        }
        if (Maximum <= Minimum) throw new ArgumentOutOfRangeException(nameof(Maximum), "Maximum must be greater than Minimum.");
        Context.RegisterValueAxis(this, Minimum, Maximum);
    }

    // The graduations written left of the plot: all of them, or, once the text is measured, one every so many
    // when they stand less than a line apart.
    private IEnumerable<double> Column()
    {
        var ticks = Ticks.ToArray();
        if (!Context.IsMeasured)
        {
            return ticks;
        }

        // The first and the last always written.
        var pitch = (Context.Bottom - Context.Top) / TickCount;
        var step = Math.Max(1, (int)Math.Ceiling(Context.AxisFontSize * 1.2 / pitch));
        return LyraChartRange.Thin(0, TickCount, step).Select(index => ticks[index]);
    }

    // The graduations written under horizontal bars, centred on their value; measured, those that fit without
    // meeting, the ends anchored inside the drawing.
    private IReadOnlyList<(double X, double TextX, string? Anchor, string Text)> Row()
    {
        var labels = Ticks.Select(value => (X: Context.ValueToX(value), Text: Format(value))).ToArray();
        return Context.IsMeasured
            ? ChartLabelRow.Fit(labels, Context.ViewLeft, Context.ViewLeft + Context.ViewWidth, Context.TextSize, LyraChartContext.LabelGap)
            : [.. labels.Select(label => (label.X, label.X, (string?)"middle", label.Text))];
    }

    private string Format(double value) => FormatValue?.Invoke(value) ?? LyraChartGeometry.Display(value);

    private static string N(double value) => LyraChartGeometry.Number(value);

    /// <summary>Removes the axis from its chart.</summary>
    public void Dispose()
    {
        ChartContext?.UnregisterValueAxis(this);
        GC.SuppressFinalize(this);
    }
}
