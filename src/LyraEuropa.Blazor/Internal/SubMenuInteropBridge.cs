using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What <c>lyra-focus.js</c> reports to an <see cref="Components.LyraSubMenu"/> while its list is open:
/// the list that holds the entry scrolled, so the list opened beside the entry no longer faces it.
/// </summary>
internal sealed class SubMenuInteropBridge(Func<Task> scrolledAsync)
{
    [JSInvokable("LyraSubMenu.Scrolled")]
    public Task ScrolledAsync() => scrolledAsync();
}
