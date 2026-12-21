using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>A test context over bUnit's double of the map script, for the map test classes.</summary>
public abstract class MapTestContext : LyraBunitContext
{
    protected static readonly LyraGeoPoint Brussels = new(50.8466, 4.3528);

    protected MapTestContext() => MapModule = JSInterop.SetupModule(LyraModules.Map);

    /// <summary>bUnit's double of the map script.</summary>
    protected BunitJSModuleInterop MapModule { get; }

    protected IRenderedComponent<LyraMap> RenderMap(Action<ComponentParameterCollectionBuilder<LyraMap>>? configure = null)
        => Render<LyraMap>(parameters => configure?.Invoke(parameters));
}
