using System.Globalization;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A thin bar laid over the bottom edge of what precedes it, drawn while <see cref="LyraLoadingState"/>
/// reports a load that lasts longer than <see cref="Delay"/> (<c>role="progressbar"</c>) and for a one second
/// finish after it. It takes no height of its own, so it moves nothing when it appears.
/// </summary>
public partial class LyraLoadingBar
{
    /// <summary>How the bar reports a load. Sweep by default, which is what a page load looks like.</summary>
    [Parameter]
    public LyraLoadingBarMode Mode { get; set; } = LyraLoadingBarMode.Sweep;

    /// <summary>Accessible name of the bar while it loads; the localized "Loading" when null or blank.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// How long a load runs before the bar is drawn; 400 ms by default, so a quick call never shows it, and
    /// <see cref="TimeSpan.Zero"/> draws it at once. Loads that follow one another without a pause count as one. Once
    /// drawn the bar stays one second at the least, the length of its finish, so it never blinks. A load started
    /// inside <see cref="LyraLoadingState.Background"/> never draws it.
    /// </summary>
    [Parameter]
    public TimeSpan Delay { get; set; } = LoadingBarTimeline.DefaultDelay;

    private string EffectiveLabel => LocalizeOr(Label, "LoadingLabel");

    /// <summary>
    /// A load nobody reported a figure for. The sweep can still run on the animation alone, and the
    /// continuous bar has its own filling curve, so neither needs a number to be honest.
    /// </summary>
    private bool Unmeasured => State.Unmeasured;

    private string? ValueNow => Active && !Unmeasured
        ? State.Value.ToString("0.##", CultureInfo.InvariantCulture)
        : null;

    /// <summary>
    /// A reported figure is drawn at a five-percent step, the same buckets the progress bar uses:
    /// the width belongs in the stylesheet, not in an inline style the content policy would reject.
    /// </summary>
    private string IndicatorClass
    {
        get
        {
            const string indicator = "lyra-loading-bar__indicator";

            // Finishing, a measured bar keeps the last figure it showed, which the stylesheet widens
            // to the end from there; an unmeasured one keeps its animation, which goes on from where
            // its curve is. Dropping the figure made a measured bar fall back to zero first.
            if (_timeline.Finishing)
            {
                return _lastBucket is { } last ? BucketClass(indicator, last) : indicator;
            }

            return Unmeasured ? indicator : BucketClass(indicator, Bucket(State.Value));
        }
    }

    private static int Bucket(double value) =>
        Math.Clamp((int)(Math.Round(value / 5, MidpointRounding.AwayFromZero) * 5), 0, 100);

    private static string BucketClass(string indicator, int bucket) =>
        $"{indicator} lyra-loading-bar__indicator--{bucket.ToString(CultureInfo.InvariantCulture)}";

    private readonly LoadingBarTimeline _timeline;
    private bool _drawnActive;
    private int? _lastBucket;

    /// <summary>Creates the bar; it follows the loads once it is on the page.</summary>
    public LyraLoadingBar() => _timeline = new LoadingBarTimeline(() => State.Loading, () => Delay, () => Clock, InvokeAsync, Draw);

    private bool Active => _timeline.Active;

    /// <summary>Subscribes to <see cref="LyraLoadingState.Changed"/> so the bar follows every load, one already running included.</summary>
    protected override void OnInitialized()
    {
        State.Changed += OnStateChanged;
        if (State.Loading)
        {
            OnStateChanged();
        }
    }

    /// <summary>Refuses a negative <see cref="Delay"/>.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentOutOfRangeException.ThrowIfLessThan(Delay, TimeSpan.Zero);
    }

    private void OnStateChanged() => _ = InvokeAsync(Follow);

    // Another load joined, or a figure was reported: a bar still in its delay has nothing to draw yet.
    private void Follow()
    {
        if (_timeline.Follow() || Active)
        {
            Draw();
        }
    }

    // The store resets its figure the moment the load ends, so the last one is kept here while it is still there to read.
    private void Draw()
    {
        if (Active && !_drawnActive)
        {
            _lastBucket = null;
        }

        _drawnActive = Active;
        if (Active && !Unmeasured)
        {
            _lastBucket = Bucket(State.Value);
        }

        StateHasChanged();
    }

    /// <summary>Unsubscribes from <see cref="LyraLoadingState.Changed"/> and cancels a delay or a finish in progress.</summary>
    public void Dispose()
    {
        State.Changed -= OnStateChanged;
        _timeline.Dispose();
    }
}
