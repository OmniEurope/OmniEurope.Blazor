using Microsoft.JSInterop;

namespace OmniEurope.Blazor.Components;

/// <summary>
/// Calls a function of the focus module that turns on a listener for the whole page. The module keeps one
/// listener per function, so asking again changes nothing; a lost circuit is ignored.
/// </summary>
internal static class FocusModuleSwitch
{
    internal static async Task EnableAsync(IJSRuntime javaScript, string function)
    {
        // A lost circuit ends the call here: the circuit is gone, and the page with it.
        _ = await ScriptCall.RunAsync(async () =>
        {
            var module = await OmniScriptModule.ImportAsync(javaScript, OmniModules.Focus);
            await using (module.ConfigureAwait(true))
            {
                await module.InvokeVoidAsync(function);
            }
        });
    }
}
