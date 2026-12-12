namespace OmniEurope.Blazor.Components;

/// <summary>
/// The only .NET object <c>omni-new-version.js</c> can call, kept apart from <see cref="OmniNewVersionBanner"/> so
/// that the callable surface is internal rather than public API.
/// </summary>
internal sealed class NewVersionInteropBridge(Func<string, Task> onNewVersion)
{
    [JSInvokable]
    public Task OnNewVersion(string version) => onNewVersion(version);
}
