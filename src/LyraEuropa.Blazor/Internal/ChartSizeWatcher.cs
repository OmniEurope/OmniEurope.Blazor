using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Follows the size a drawing is shown at, for a component that sizes its text from it. It is the only .NET
/// object the chart script can call, kept apart from the component so that the callable surface is internal
/// rather than public API.
/// </summary>
internal sealed class ChartSizeWatcher(IJSRuntime javaScript, Func<double, double, Task> onSized) : IAsyncDisposable
{
    private Task<IJSObjectReference?>? _module;
    private DotNetObjectReference<ChartSizeWatcher>? _reference;
    private ElementReference _drawing;
    private bool _disposed;

    /// <summary>The drawing is shown <paramref name="width"/> CSS pixels wide, under a ceiling of <paramref name="maximumHeight"/> (0 for none).</summary>
    [JSInvokable]
    public Task OnSizedAsync(double width, double maximumHeight) => _disposed ? Task.CompletedTask : onSized(width, maximumHeight);

    /// <summary>Watches <paramref name="drawing"/>, once per element; a lost circuit is ignored.</summary>
    internal Task WatchAsync(ElementReference drawing)
    {
        if (_disposed || string.Equals(drawing.Id, _drawing.Id, StringComparison.Ordinal))
        {
            return Task.CompletedTask;
        }

        _drawing = drawing;
        _module ??= LyraScriptModule.ImportAsync(javaScript, LyraModules.Chart, () => _disposed);
        return LyraScriptModule.AfterRenderAsync(
            () => _disposed,
            () => _module,
            module => module.InvokeVoidAsync("attach", drawing, _reference ??= DotNetObjectReference.Create(this)).AsTask());
    }

    /// <summary>Stops watching and releases the script.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        // An import still pending is not awaited: it releases the module itself on arrival, and nothing was attached.
        if (_module is { IsCompletedSuccessfully: true })
        {
            await LyraScriptModule.DetachAndReleaseAsync(_module, _drawing);
        }

        _reference?.Dispose();
    }
}
