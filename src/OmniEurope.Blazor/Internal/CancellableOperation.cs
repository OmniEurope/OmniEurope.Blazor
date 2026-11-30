namespace OmniEurope.Blazor.Components;

/// <summary>
/// Runs an operation that its own token may stop (a newer load replacing it, a menu closing, a component
/// leaving the page) and reports that stop as an outcome the caller branches on, rather than as an exception.
/// Any other failure, a cancellation the token did not request included, propagates unchanged.
/// </summary>
internal static class CancellableOperation
{
    /// <summary>Runs <paramref name="operation"/> with <paramref name="token"/>.</summary>
    /// <returns>True when the operation ran to its end; false when it stopped because <paramref name="token"/> was cancelled.</returns>
    internal static async Task<bool> RunAsync(Func<CancellationToken, Task> operation, CancellationToken token)
    {
        try
        {
            await operation(token);
            return true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>Runs <paramref name="operation"/> with <paramref name="token"/> and keeps its result.</summary>
    /// <returns>
    /// <c>Completed</c> true and the result when the operation ran to its end; <c>Completed</c> false and the
    /// default value when it stopped because <paramref name="token"/> was cancelled.
    /// </returns>
    internal static async Task<(bool Completed, T Value)> RunAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken token)
    {
        try
        {
            return (true, await operation(token));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return (false, default!);
        }
    }
}
