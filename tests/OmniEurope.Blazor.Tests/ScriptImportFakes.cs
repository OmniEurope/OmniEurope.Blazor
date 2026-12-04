using Microsoft.JSInterop;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// A script runtime written by a test: it answers the call without a cancellation token, and the call
/// with one is handed to it unchanged.
/// </summary>
internal abstract class ForwardingJSRuntime : IJSRuntime
{
    public abstract ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);
}

/// <summary>
/// A script runtime written by a test that reads the cancellation token: the call without one is handed to it
/// with <see cref="CancellationToken.None"/>.
/// </summary>
internal abstract class CancellableJSRuntime : IJSRuntime
{
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public abstract ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args);
}

/// <summary>
/// A script module written by a test, answering its calls as <see cref="ForwardingJSRuntime"/> does.
/// </summary>
internal abstract class ForwardingJSObjectReference : ForwardingJSRuntime, IJSObjectReference
{
    public abstract ValueTask DisposeAsync();
}
