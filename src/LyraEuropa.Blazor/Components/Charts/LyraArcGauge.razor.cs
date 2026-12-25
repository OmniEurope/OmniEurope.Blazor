namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A half-circle gauge: a <see cref="LyraArcGaugeScale"/> with its bounds, and one or more
/// <see cref="LyraArcGaugeScaleValue"/> drawn on it.
/// </summary>
/// <remarks>
/// The drawing is one image for assistive technology, named by <see cref="Label"/> followed by the
/// values as they are written on the gauge ("Progress: 75"), so the value is heard even when
/// <see cref="LyraArcGaugeScaleValue.ShowValue"/> hides it from sight.
/// </remarks>
public partial class LyraArcGauge : IAsyncDisposable
{
    // The sizes of the texts in view box units while the gauge is not measured, and the height of the drawing then.
    private const double LimitSize = 5;
    private const double ValueSize = 10;
    private const double Height = 62;

    private readonly List<(object Owner, string Text)> _values = [];
    private ElementReference _drawing;
    private ChartSizeWatcher? _sizeWatcher;
    private double _pixelsPerUnit;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>The size of the bounds of the scale: larger when the gauge is shown so small they would not be read.</summary>
    internal double LimitTextSize => ChartDrawingSize.TextSize(LimitSize, LyraChartContext.MinimumTextPixels, _pixelsPerUnit, 20);

    /// <summary>The size of the value written in the middle.</summary>
    internal double ValueTextSize => ChartDrawingSize.TextSize(ValueSize, LyraChartContext.MinimumTextPixels, _pixelsPerUnit, 20);

    /// <summary>The baseline of the bounds, under the ends of the arc.</summary>
    internal double LimitBaseline => Math.Max(60, 51 + LimitTextSize);

    private string ViewBox => FormattableString.Invariant($"0 0 100 {Math.Max(Height, LimitBaseline + 2):0.###}");

    /// <summary>What the gauge measures; null (the default) takes the localized "Gauge".</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>The scale and its values.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Localize("ArcGaugeLabel") : Label;

    /// <summary>The accessible name: the label, then the values written on the gauge, in the order they registered.</summary>
    internal string AccessibleName => _values.Count == 0
        ? EffectiveLabel
        : Localize("LabelValuePair", EffectiveLabel, string.Join(", ", _values.Select(value => value.Text)));

    /// <summary>Records the text a value writes, and names the gauge again when it changed.</summary>
    internal void SetValue(object owner, string text)
    {
        var index = _values.FindIndex(value => ReferenceEquals(value.Owner, owner));
        if (index >= 0 && _values[index].Text == text)
        {
            return;
        }

        if (index >= 0)
        {
            _values[index] = (owner, text);
        }
        else
        {
            _values.Add((owner, text));
        }

        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>Follows the size the gauge is shown at, once it is on the page.</summary>
    /// <param name="firstRender">Whether this is the first render.</param>
    /// <returns>The task of the watch.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        _sizeWatcher ??= new ChartSizeWatcher(JavaScript, OnSizedAsync);
        await _sizeWatcher.WatchAsync(_drawing);
    }

    private Task OnSizedAsync(double width, double maximumHeight) => InvokeAsync(() =>
    {
        var pixelsPerUnit = maximumHeight > 0 ? Math.Min(width / 100, maximumHeight / Height) : width / 100;
        if (Math.Abs(pixelsPerUnit - _pixelsPerUnit) >= 0.005)
        {
            _pixelsPerUnit = pixelsPerUnit;
            StateHasChanged();
        }
    });

    /// <summary>Releases the interop script.</summary>
    /// <returns>The task of the release.</returns>
    public async ValueTask DisposeAsync()
    {
        if (_sizeWatcher is not null)
        {
            await _sizeWatcher.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>Forgets a value that left the gauge.</summary>
    internal void RemoveValue(object owner)
    {
        if (_values.RemoveAll(value => ReferenceEquals(value.Owner, owner)) > 0)
        {
            _ = InvokeAsync(StateHasChanged);
        }
    }
}
