namespace OmniEurope.Blazor.Components;

/// <summary>
/// One component's share of the package tooltips (the floating box that reads the whole text of a cut cell,
/// <c>omni-tooltip.js</c>): turned on once after the first render and turned off when the component goes away. The
/// script counts the components that asked, so the listeners live exactly as long as one of them is on the page.
/// A lost circuit is ignored.
/// </summary>
internal sealed class OmniPackageTooltips(IJSRuntime javaScript) : IAsyncDisposable
{
    private IJSObjectReference? _module;
    private bool _installed;
    private bool _disposed;

    /// <summary>Turns the package tooltips on for this component, once.</summary>
    /// <returns>A task that completes once the script counts this component.</returns>
    internal async Task InstallAsync()
    {
        if (_installed || _disposed)
        {
            return;
        }

        // A lost circuit ends the call here: the circuit is gone, and the component with it.
        _ = await ScriptCall.RunAsync(async () =>
        {
            var module = await OmniScriptModule.ImportAsync(javaScript, OmniModules.Tooltip);
            if (_disposed)
            {
                await module.DisposeAsync();
                return;
            }

            _module = module;
            await module.InvokeVoidAsync("installPackageTooltips");
            _installed = true;
        });
    }

    /// <summary>Turns this component's share off and releases the module.</summary>
    /// <returns>A task that completes once the script no longer counts this component.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_module is null)
        {
            return;
        }

        // A lost circuit takes the page with it: there is nothing left to do.
        _ = await ScriptCall.RunAsync(async () =>
        {
            if (_installed)
            {
                await _module.InvokeVoidAsync("uninstallPackageTooltips");
            }

            await _module.DisposeAsync();
        });
    }
}
