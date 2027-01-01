using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A JavaScript runtime a test drives by hand, for the timings bUnit's interop cannot produce: an import
/// that is still pending, or a module whose release fails because the circuit is gone. Every import
/// gets <see cref="Module"/>, or waits for <see cref="PendingImport"/> when <see cref="HoldImports"/> is
/// set; every other call answers its default value.
/// </summary>
internal sealed class ManualJSRuntime : IJSRuntime
{
    private int _imports;

    public RecordingModule Module { get; init; } = new();

    /// <summary>How many imports were asked, answered or not.</summary>
    public int Imports => Volatile.Read(ref _imports);

    public bool HoldImports { get; init; }

    /// <summary>Thrown by every import instead of answering, as an import on a lost circuit is.</summary>
    public Exception? ImportFailure { get; init; }

    public TaskCompletionSource<IJSObjectReference> PendingImport { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Imports held until released, by the end of the module path; the other imports answer at once.</summary>
    public Dictionary<string, TaskCompletionSource> ImportGates { get; } = new(StringComparer.Ordinal);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        if (identifier != "import")
        {
            return ValueTask.FromResult(default(TValue)!);
        }

        Interlocked.Increment(ref _imports);
        if (ImportFailure is not null)
        {
            return ValueTask.FromException<TValue>(ImportFailure);
        }

        if (args is [string path, ..] && ImportGates.FirstOrDefault(gate => path.EndsWith(gate.Key, StringComparison.Ordinal)).Value is { } gated)
        {
            return new ValueTask<TValue>(gated.Task.ContinueWith(_ => (TValue)(object)Module, TaskScheduler.Default));
        }

        return HoldImports
            ? new ValueTask<TValue>(PendingImport.Task.ContinueWith(task => (TValue)task.Result, TaskScheduler.Default))
            : ValueTask.FromResult((TValue)(object)Module);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);

    /// <summary>A runtime whose module fails each of the <paramref name="calls"/> as a lost circuit does.</summary>
    public static ManualJSRuntime LosingTheCircuitOn(params string[] calls)
    {
        var runtime = new ManualJSRuntime();
        foreach (var call in calls)
        {
            runtime.Module.CallFailures[call] = new JSDisconnectedException("perdu");
        }

        return runtime;
    }

    /// <summary>Lets the held import answer <see cref="Module"/>, then waits until the component releases that module.</summary>
    public async Task ReleaseHeldImportAsync()
    {
        PendingImport.SetResult(Module);
        await Module.Disposal.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken);
    }
}

/// <summary>A module that records its calls and its release, and can fail the release or a call.</summary>
internal sealed class RecordingModule : IJSObjectReference
{
    private readonly Lock _callsLock = new();
    private readonly List<string> _calls = [];
    private readonly Dictionary<string, object?[]> _arguments = new(StringComparer.Ordinal);
    private readonly Dictionary<string, TaskCompletionSource> _called = new(StringComparer.Ordinal);
    private int _disposals;

    /// <summary>
    /// A snapshot of the calls: components call from pool threads while the test reads, which once broke an
    /// enumeration on the CI runner ("Collection was modified").
    /// </summary>
    public IReadOnlyList<string> Calls
    {
        get
        {
            lock (_callsLock)
            {
                return [.. _calls];
            }
        }
    }

    /// <summary>The arguments of the last call of <paramref name="identifier"/>.</summary>
    public IReadOnlyList<object?> ArgumentsOf(string identifier)
    {
        lock (_callsLock)
        {
            return _arguments[identifier];
        }
    }

    public TaskCompletionSource Disposal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>How many times the module was released.</summary>
    public int Disposals => Volatile.Read(ref _disposals);

    public Exception? DisposeFailure { get; init; }

    /// <summary>Calls that fail, by function name, as a call on a lost circuit does.</summary>
    public Dictionary<string, Exception> CallFailures { get; } = new(StringComparer.Ordinal);

    /// <summary>Answers of calls, by function name; any other call answers its default value.</summary>
    public Dictionary<string, object?> Answers { get; } = new(StringComparer.Ordinal);

    /// <summary>Calls held until released, by function name, as a call still running in the browser.</summary>
    public Dictionary<string, TaskCompletionSource> Gates { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// Calls answered by the task of the test itself, by function name. Unlike <see cref="Gates"/>, nothing stands between
    /// that task and the caller: completed on the caller's dispatcher, the caller has gone on once the completion returns.
    /// </summary>
    public Dictionary<string, Task> Pending { get; } = new(StringComparer.Ordinal);

    /// <summary>Holds the first release until it is released itself, as a release still on its way to the browser.</summary>
    public TaskCompletionSource? FirstDisposalGate { get; set; }

    public ValueTask DisposeAsync()
    {
        var first = Interlocked.Increment(ref _disposals) == 1;
        Disposal.TrySetResult();
        if (first && FirstDisposalGate is { } gate)
        {
            return new ValueTask(gate.Task);
        }

        return DisposeFailure is null ? ValueTask.CompletedTask : ValueTask.FromException(DisposeFailure);
    }

    /// <summary>
    /// Completes once <paramref name="identifier"/> was called, from whichever thread: a call made after the
    /// last render is seen here, where a wait that checks again only on renders would miss it.
    /// </summary>
    public Task Called(string identifier)
    {
        lock (_callsLock)
        {
            var signal = SignalOf(identifier);
            if (_calls.Contains(identifier))
            {
                signal.TrySetResult();
            }

            return signal.Task;
        }
    }

    private TaskCompletionSource SignalOf(string identifier)
    {
        if (!_called.TryGetValue(identifier, out var signal))
        {
            signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _called[identifier] = signal;
        }

        return signal;
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        lock (_callsLock)
        {
            _calls.Add(identifier);
            _arguments[identifier] = args ?? [];
            SignalOf(identifier).TrySetResult();
        }

        if (CallFailures.TryGetValue(identifier, out var failure))
        {
            return ValueTask.FromException<TValue>(failure);
        }

        if (Pending.TryGetValue(identifier, out var pending))
        {
            return new ValueTask<TValue>((Task<TValue>)pending);
        }

        var result = Answers.TryGetValue(identifier, out var answer) ? (TValue)answer! : default(TValue)!;
        return Gates.TryGetValue(identifier, out var gate)
            ? new ValueTask<TValue>(gate.Task.ContinueWith(_ => result, TaskScheduler.Default))
            : ValueTask.FromResult(result);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);
}
