using Bunit;
using Microsoft.JSInterop.Infrastructure;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A script call that stays unanswered until the test says how it ends. The handlers of bUnit fail such a call by themselves
/// after a second, which a busy machine spends on the steps in between.
/// </summary>
internal sealed class HeldScriptCall(string identifier) : JSRuntimeInvocationHandlerBase<IJSVoidResult>(call => call.Identifier == identifier, isCatchAllHandler: false)
{
    private readonly TaskCompletionSource<IJSVoidResult> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _calls;

    public override bool IsVoidResultHandler => true;

    /// <summary>Whether the script was called.</summary>
    public bool Called => Volatile.Read(ref _calls) > 0;

    /// <summary>The call, and any later one, ends well.</summary>
    public void SetVoidResult() => _answer.SetResult(null!);

    /// <summary>The call, and any later one, ends with this failure.</summary>
    public void SetException(Exception failure) => _answer.SetException(failure);

    protected override Task<IJSVoidResult> HandleAsync(JSRuntimeInvocation invocation)
    {
        Interlocked.Increment(ref _calls);
        return _answer.Task;
    }
}
