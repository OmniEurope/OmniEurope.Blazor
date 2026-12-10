namespace OmniEurope.Blazor.Tests;

/// <summary>
/// Waits for a condition that another thread makes true (a script call, a navigation, a report), polling instead of
/// sleeping a fixed time so a slow runner waits longer and a fast one does not wait at all.
/// </summary>
internal static class Eventually
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Polls <paramref name="condition"/> until it holds, and fails the test when it still does not after ten seconds.</summary>
    public static async Task UntilAsync(Func<bool> condition)
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        while (!condition() && elapsed.Elapsed < Patience)
        {
            await Task.Delay(10, Xunit.TestContext.Current.CancellationToken);
        }

        Assert.True(condition(), "The condition was not met in time.");
    }
}
