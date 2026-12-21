namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The only .NET object <c>lyra-new-version.js</c> can call, kept apart from <see cref="LyraNewVersionBanner"/> so
/// that the callable surface is internal rather than public API.
/// </summary>
internal sealed class NewVersionInteropBridge(Func<string, Task> onNewVersion, Func<Task> onSafeMoment)
{
    /// <summary>The first deployed version that differs from the running one.</summary>
    [JSInvokable]
    public Task OnNewVersion(string version) => onNewVersion(version);

    /// <summary>An occasion to reload on its own (a form submitted, the tab hidden or shown, the poll), once armed.</summary>
    [JSInvokable]
    public Task OnSafeMoment() => onSafeMoment();
}
