using LyraEuropa.Blazor.AutoSmoke.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace LyraEuropa.Blazor.AutoSmoke.Components;

public partial class App
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    /// <summary>The hosting model the address of <see cref="LateTextPage"/> asks for; null on the other pages.</summary>
    private IComponentRenderMode? LateTextMode => Navigation.ToBaseRelativePath(Navigation.Uri).Split('/') switch
    {
        ["late-text", "server", ..] => new InteractiveServerRenderMode(prerender: false),
        ["late-text", "webassembly", ..] => new InteractiveWebAssemblyRenderMode(prerender: false),
        _ => null
    };
}
