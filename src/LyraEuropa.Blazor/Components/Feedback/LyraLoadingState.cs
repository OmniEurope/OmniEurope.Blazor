namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Whether the application is loading, and how far along. A page reports it here instead of drawing
/// its own bar in its own body: a bar inside the page pushes the content down when it appears and
/// back up when it goes, and each page ends up placing it somewhere slightly different.
/// </summary>
/// <remarks>
/// Loads are counted rather than flagged, so two overlapping requests do not have the faster of the
/// two put the bar away while the slower is still running. The count is safe to change from several
/// threads at once (a load ended on a thread-pool continuation, for instance).
/// A load nobody waits for, an automatic refresh, is started inside <see cref="Background"/> and counts for nothing.
/// </remarks>
public sealed class LyraLoadingState
{
    // Follows the asynchronous flow of the caller, so a handler deep under a background call sees it, and
    // whatever instance that handler was given.
    private static readonly AsyncLocal<bool> InBackground = new();

    private readonly Lock _gate = new();
    private int _running;
    private double _value;

    /// <summary>
    /// Raised, on the calling thread, after every <see cref="Begin"/> and every effective <see cref="End"/>,
    /// and after a <see cref="Report"/> that moves the figure by 0.01 or more.
    /// </summary>
    public event Action? Changed;

    /// <summary>True while at least one load is running.</summary>
    public bool Loading => Volatile.Read(ref _running) > 0;

    /// <summary>Progress of the current load, 0 to 100, when the caller reports one.</summary>
    public double Value => Volatile.Read(ref _value);

    /// <summary>True while a load is running and nobody has reported a figure for it.</summary>
    public bool Unmeasured => Loading && Value <= 0d;

    /// <summary>
    /// Marks what is called until the returned scope is disposed as background work the reader does not wait for (a
    /// periodic refresh, a prefetch): <see cref="Begin"/>, <see cref="Report"/>, <see cref="End"/> and <see cref="Track"/>
    /// do nothing there, however deep under the caller they are made, an HTTP handler included. Everything outside the
    /// scope, a load running at the same time included, is counted as usual.
    /// </summary>
    /// <remarks>
    /// The mark follows the asynchronous flow: work started inside the scope and not awaited there keeps it, and a load
    /// must begin and end on the same side of the scope, which <see cref="Track"/> ensures.
    /// </remarks>
    /// <returns>The scope; dispose it in the method that opened it, with <c>using</c>.</returns>
    public static IDisposable Background()
    {
        var before = InBackground.Value;
        InBackground.Value = true;
        return new Scope(() => InBackground.Value = before);
    }

    /// <summary>
    /// Marks a load as started. Every call must be matched by <see cref="End"/>, which the disposable
    /// returned by <see cref="Track"/> does on its own.
    /// </summary>
    public void Begin()
    {
        if (InBackground.Value)
        {
            return;
        }

        lock (_gate)
        {
            _running++;
            if (_running == 1)
            {
                _value = 0d;
            }
        }

        Changed?.Invoke();
    }

    /// <summary>Reports how far the current load has got, as a percentage.</summary>
    public void Report(double percentage)
    {
        if (InBackground.Value)
        {
            return;
        }

        var next = Math.Clamp(percentage, 0d, 100d);
        lock (_gate)
        {
            if (Math.Abs(next - _value) < 0.01d)
            {
                return;
            }

            _value = next;
        }

        Changed?.Invoke();
    }

    /// <summary>Marks a load as finished. Ending more loads than were started is ignored.</summary>
    public void End()
    {
        if (InBackground.Value)
        {
            return;
        }

        Finish();
    }

    private void Finish()
    {
        lock (_gate)
        {
            if (_running == 0)
            {
                return;
            }

            _running--;
            if (_running == 0)
            {
                _value = 0d;
            }
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// Marks a load as started and ends it on dispose, so a load cannot be left running by an early
    /// return or by a throw halfway through it. Disposing the scope more than once ends the load once.
    /// </summary>
    public IDisposable Track()
    {
        if (InBackground.Value)
        {
            return new Scope(() => { });
        }

        Begin();
        return new Scope(Finish);
    }

    private sealed class Scope(Action end) : IDisposable
    {
        private int _ended;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _ended, 1) == 0)
            {
                end();
            }
        }
    }
}
