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
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(400);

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
            if (_finishing)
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

    /// <summary>
    /// How long the bar stays once the load is over: the 700 ms it takes to reach the end, which an
    /// instant jump made look like no ending at all, then the 250 ms of its fade. Kept in step with the
    /// stylesheet's lyra-loading-bar--done timings.
    /// </summary>
    internal static readonly TimeSpan FinishDuration = TimeSpan.FromMilliseconds(1000);

    /// <summary>
    /// The longest pause between two loads that still count as one: a page that awaits its calls one by one ends
    /// a load and starts the next in the same breath, and the reader waits for the whole.
    /// </summary>
    private static readonly TimeSpan JoinedPause = TimeSpan.FromMilliseconds(50);

    private bool _loading;
    private bool _shown;
    private bool _finishing;
    private int? _lastBucket;
    private DateTimeOffset _startedAt;
    private DateTimeOffset _endedAt = DateTimeOffset.MinValue;
    private CancellationTokenSource? _delay;
    private CancellationTokenSource? _finish;

    /// <summary>
    /// The bar is drawn (<c>_shown</c>) from the end of the delay to the end of the short finish after the load, and
    /// active before that finish only. Removing it the moment the load ended cut a filling bar wherever it had got
    /// to, two thirds of the way on a short load, which read as an interrupted load rather than a finished one.
    /// </summary>
    private bool Active => _shown && !_finishing;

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

    private void OnStateChanged() => _ = InvokeAsync(() => State.Loading ? FollowLoadAsync() : FollowEndAsync());

    private async Task FollowLoadAsync()
    {
        if (_loading)
        {
            // Another load joined, or a figure was reported: a bar still in its delay has nothing to draw yet.
            if (Active)
            {
                Draw();
            }

            return;
        }

        _loading = true;
        var now = Clock.GetUtcNow();
        // Either way round, so a clock set back during the pause starts a new count.
        if ((now - _endedAt).Duration() > JoinedPause)
        {
            _startedAt = now;
        }

        // A finish in progress goes on meanwhile: only a load that outlasts the delay takes the bar back.
        var left = Delay - (now - _startedAt);
        if (left > TimeSpan.Zero && !await ElapsedAsync(left, Restart(ref _delay)))
        {
            return;
        }

        Cancel(ref _finish);
        _finishing = false;
        _lastBucket = null;
        _shown = true;
        Draw();
    }

    private async Task FollowEndAsync()
    {
        if (!_loading)
        {
            return;
        }

        _loading = false;
        _endedAt = Clock.GetUtcNow();
        Cancel(ref _delay);
        if (!Active)
        {
            return;
        }

        _finishing = true;
        var finish = Restart(ref _finish);
        StateHasChanged();
        if (await ElapsedAsync(FinishDuration, finish))
        {
            _finishing = false;
            _shown = false;
            StateHasChanged();
        }
    }

    // The store resets its figure the moment the load ends, so the last one is kept here while it is still there to read.
    private void Draw()
    {
        if (!Unmeasured)
        {
            _lastBucket = Bucket(State.Value);
        }

        StateHasChanged();
    }

    // Through the clock of the host, so a test or a host with its own clock decides when the wait ends. False when cancelled.
    private async Task<bool> ElapsedAsync(TimeSpan duration, CancellationToken cancellation)
    {
        try
        {
            await Task.Delay(duration, Clock, cancellation);
            return true;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }

    private static CancellationToken Restart(ref CancellationTokenSource? source)
    {
        Cancel(ref source);
        source = new CancellationTokenSource();
        return source.Token;
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    /// <summary>Unsubscribes from <see cref="LyraLoadingState.Changed"/> and cancels a delay or a finish in progress.</summary>
    public void Dispose()
    {
        State.Changed -= OnStateChanged;
        Cancel(ref _delay);
        Cancel(ref _finish);
    }
}
