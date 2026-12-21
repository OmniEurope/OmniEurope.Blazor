using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Turns on the keys the focus module answers for the whole page (the arrows of a radio group marked
/// <c>data-lyra-roving</c>, Up, Down, Home and End between the toggles of an accordion marked
/// <c>data-lyra-accordion</c>, Up, Down, Home and End between the rows of a data grid marked
/// <c>data-lyra-row-nav</c>, Enter and Space on an element marked <c>data-lyra-key-button</c>, the two
/// horizontal arrows swapped in a right-to-left page on an element marked <c>data-lyra-mirror-arrows</c>), for a
/// component that loads that module for nothing else. Once per page is enough, the module keeps one
/// listener; a lost circuit is ignored.
/// </summary>
internal static class LyraPageKeys
{
    internal static Task EnableAsync(IJSRuntime javaScript) => FocusModuleSwitch.EnableAsync(javaScript, "enablePageKeys");
}
