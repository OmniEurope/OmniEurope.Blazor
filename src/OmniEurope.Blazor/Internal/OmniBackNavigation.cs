namespace OmniEurope.Blazor.Components;

/// <summary>
/// The one back action of the page compositions: to the page named when there is one, otherwise one
/// step back in the browser history, as the browser's own back button would.
/// </summary>
internal static class OmniBackNavigation
{
    private const string InteropModulePath = OmniModules.Interop;

    internal static async Task GoBackAsync(NavigationManager navigation, IJSRuntime javaScript, string? href)
    {
        if (!string.IsNullOrWhiteSpace(href))
        {
            navigation.NavigateTo(OmniUriPolicy.EnsureSafe(href, "BackHref")!);
            return;
        }

        // A lost circuit takes the page with it: there is nothing left to do.
        _ = await ScriptCall.RunAsync(async () =>
        {
            await using var module = await OmniScriptModule.ImportAsync(javaScript, InteropModulePath);
            await module.InvokeVoidAsync("historyBack");
        });
    }
}
