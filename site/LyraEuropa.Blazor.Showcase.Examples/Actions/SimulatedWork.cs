namespace LyraEuropa.Blazor.Showcase.Examples.Actions;

/// <summary>
/// Two seconds of pretend work, long enough to watch the busy veil breathe and short enough not to bore. The example
/// that owns it disposes it, which stops the work under way.
/// </summary>
public sealed class SimulatedWork : IDisposable
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(2);

    private readonly CancellationTokenSource _disposal = new();

    /// <summary>Whether the work is still going on.</summary>
    public bool Running { get; private set; }

    /// <summary>Runs the work, <see cref="Running"/> while it lasts.</summary>
    public async Task RunAsync()
    {
        Running = true;
        try
        {
            await Task.Delay(Duration, _disposal.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        Running = false;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
    }
}
