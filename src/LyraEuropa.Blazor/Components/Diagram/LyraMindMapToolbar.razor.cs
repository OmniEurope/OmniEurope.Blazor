namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The action bar of an <see cref="LyraMindMap"/>: add a node, delete the selection, duplicate,
/// draw a link, centre on the selected node, reorganize the map and fit it in the canvas.
/// </summary>
/// <remarks>
/// Place it in the map's <see cref="LyraMindMap.ToolbarContent"/>. Its labels are the map's
/// <see cref="LyraMindMap.ContextLabels"/>, so the toolbar and the context menu always name an
/// action the same way. A read-only map keeps only centring and fitting.
/// </remarks>
public partial class LyraMindMapToolbar : IDisposable
{
    private LyraMindMap? _subscribed;

    /// <summary>Accessible name of the action group; null (the default) takes the localized "Mind map actions".</summary>
    [Parameter]
    public string? Label { get; set; }

    [CascadingParameter]
    private LyraMindMap? Owner { get; set; }

    private LyraMindMap Map => Owner
        ?? throw new InvalidOperationException($"{nameof(LyraMindMapToolbar)} must be placed inside the ToolbarContent of an {nameof(LyraMindMap)}.");

    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Localize("MindMapToolbarLabel") : Label;

    /// <summary>Subscribes to the changes of the enclosing map, leaving a previous map first.</summary>
    /// <exception cref="InvalidOperationException">The toolbar is not inside an <see cref="LyraMindMap"/>.</exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        var map = Map;
        if (!ReferenceEquals(_subscribed, map))
        {
            Unsubscribe();
            _subscribed = map;
            map.StateChanged += OnMapStateChanged;
        }
    }

    /// <summary>Stops listening to the map.</summary>
    public void Dispose()
    {
        Unsubscribe();
        GC.SuppressFinalize(this);
    }

    private void Unsubscribe()
    {
        if (_subscribed is not null)
        {
            _subscribed.StateChanged -= OnMapStateChanged;
            _subscribed = null;
        }
    }

    private void OnMapStateChanged() => _ = InvokeAsync(StateHasChanged);

    private Task AddNodeAsync() => Map.DispatchAsync(Map.AddNodeAsync);

    private Task DeleteAsync() => Map.DispatchAsync(Map.DeleteSelectionAsync);

    private Task DuplicateAsync() => Map.DispatchAsync(Map.DuplicateSelectionAsync);

    private Task LinkAsync() => Map.DispatchAsync(() => Map.StartLinkModeAsync());

    private Task CenterAsync() => Map.DispatchAsync(Map.CenterOnSelectionAsync);

    private Task AutoLayoutAsync() => Map.DispatchAsync(Map.AutoLayoutAsync);

    private Task FitViewAsync() => Map.DispatchAsync(async () => await Map.FitViewAsync());
}
