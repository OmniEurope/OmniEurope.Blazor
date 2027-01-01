using Bunit;
using Bunit.Rendering;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// bUnit context wired the way a host application wires the library: the components resolve their
/// localizer from the container instead of reaching around it.
/// </summary>
public abstract class LyraBunitContext : BunitContext
{
    private bool _rendererInfoSet;

    // How long WaitForAssertion and WaitForElement wait before they call it a hang. They return as soon as the condition
    // holds; the second bUnit allows by default is less than a loaded two-processor machine may take to give a thread its turn.
    static LyraBunitContext() => DefaultWaitTimeout = TimeSpan.FromSeconds(10);

    protected LyraBunitContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddLogging();
        Services.AddLyraEuropaBlazor();
    }

    public new void SetRendererInfo(RendererInfo info)
    {
        base.SetRendererInfo(info);
        _rendererInfoSet = true;
    }

    public override IRenderedComponent<TComponent> Render<TComponent>(Action<ComponentParameterCollectionBuilder<TComponent>>? parameterBuilder = null)
    {
        EnsureRendererInfo();
        return base.Render(parameterBuilder);
    }

    public override IRenderedComponent<TComponent> Render<TComponent>(RenderFragment renderFragment)
    {
        EnsureRendererInfo();
        return base.Render<TComponent>(renderFragment);
    }

    public override IRenderedComponent<ContainerFragment> Render(RenderFragment renderFragment)
    {
        EnsureRendererInfo();
        return base.Render(renderFragment);
    }

    private void EnsureRendererInfo()
    {
        // Wait until rendering so the test can register services. Explicit static modes win.
        if (!_rendererInfoSet)
        {
            SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        }
    }
}
