using System.Threading.Channels;

namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// The rhythm of the live updates: one turn at a time, asked for by the change signal of the source or, without
/// one, by a timer. While it is suspended (paused by the reader, page hidden) no timer runs and a signal only
/// waits; the end of the suspension gives a turn at once, which catches up.
/// </summary>
internal sealed class JournalFollower : IDisposable
{
    // One place: signals that arrive during a turn ask for a single turn after it.
    private readonly Channel<bool> _turns = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });
    private readonly CancellationTokenSource _stop = new();
    private readonly Func<CancellationToken, Task> _turn;
    private readonly TimeSpan _interval;
    private readonly ITimer _timer;
    private bool _signalled;
    private volatile bool _suspended;

    /// <param name="turn">What a turn does; it handles its own failures.</param>
    /// <param name="interval">The time between two turns while no signal takes over.</param>
    /// <param name="clock">The clock of the timer.</param>
    internal JournalFollower(Func<CancellationToken, Task> turn, TimeSpan interval, TimeProvider clock)
    {
        _turn = turn;
        _interval = interval;
        _timer = clock.CreateTimer(_ => Signal(), null, interval, interval);
        _ = RunAsync();
    }

    /// <summary>The source tells its changes itself: the timer stops for good.</summary>
    internal void UseSignal()
    {
        _signalled = true;
        SetTimer();
    }

    /// <summary>Asks for a turn, from any thread.</summary>
    internal void Signal() => _turns.Writer.TryWrite(true);

    /// <summary>Holds the turns back, or lets them go on with one at once.</summary>
    internal void Suspend(bool suspended)
    {
        if (_suspended == suspended)
        {
            return;
        }

        _suspended = suspended;
        SetTimer();
        if (!suspended)
        {
            Signal();
        }
    }

    /// <summary>
    /// No turn starts any more, and the one in progress is told to stop. It is not waited for: its source may ignore
    /// the cancellation, and what comes next must not hang on it.
    /// </summary>
    public void Dispose()
    {
        _timer.Dispose();
        _stop.Cancel();
        _turns.Writer.TryComplete();
    }

    private void SetTimer()
    {
        var period = _suspended || _signalled ? Timeout.InfiniteTimeSpan : _interval;
        _timer.Change(period, period);
    }

    private async Task RunAsync()
    {
        // Ends when the writer completes, never by an exception: the turn in progress sees the token.
        while (await _turns.Reader.WaitToReadAsync(CancellationToken.None))
        {
            _turns.Reader.TryRead(out _);
            if (!_suspended && !_stop.IsCancellationRequested)
            {
                await _turn(_stop.Token);
            }
        }

        _stop.Dispose();
    }
}
