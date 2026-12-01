using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace OmniEurope.Blazor.Components;

/// <summary>
/// The link of a component to <see cref="OmniAppearanceState"/> when the host leaves it uncontrolled:
/// the component reads its appearance parameters from the state and writes the changes to it. Whether
/// the host controls the component is decided once, from the parameters of its first render (an
/// appearance value or change callback written in the markup); a host that controls it
/// keeps it exactly as before, and the state is then never read nor written by it.
/// </summary>
internal sealed class AppearanceFollower : IDisposable
{
    private readonly Func<Task> _refresh;

    private AppearanceFollower(OmniAppearanceState state, Func<Task> refresh)
    {
        State = state;
        _refresh = refresh;
        state.Changed += OnChanged;
    }

    internal OmniAppearanceState State { get; }

    /// <summary>
    /// The link, or null when the host controls the component or registered no state (a host that
    /// never called <c>AddOmniEuropeBlazor</c>). <paramref name="refresh"/> is called on every change of
    /// the state, possibly off the renderer's thread: the component marshals it with <c>InvokeAsync</c>.
    /// </summary>
    internal static AppearanceFollower? Start(OmniAppearanceState? state, bool hostControls, Func<Task> refresh) =>
        state is null || hostControls ? null : new AppearanceFollower(state, refresh);

    /// <summary>Whether the host writes any of the parameters <paramref name="names"/>, whatever their value.</summary>
    internal static bool Sets(ParameterView parameters, params string[] names) =>
        names.Any(name => parameters.TryGetValue<object?>(name, out _));

    /// <summary>
    /// Decides, from the first render's <paramref name="parameters"/>, whether the component follows
    /// <paramref name="state"/>: not when the host writes any of <paramref name="names"/>. Each change of the
    /// state then runs <paramref name="follow"/> and <paramref name="render"/> through <paramref name="invokeAsync"/>,
    /// the component's own dispatcher.
    /// </summary>
    internal static AppearanceFollower? Start(
        OmniAppearanceState? state, ParameterView parameters, string[] names, Func<Action, Task> invokeAsync, Action follow, Action render) =>
        Start(state, Sets(parameters, names), () => invokeAsync(() =>
        {
            follow();
            render();
        }));

    public void Dispose() => State.Changed -= OnChanged;

    // Raised by the state, which awaits nothing: the refresh is observed here, so its failure is logged
    // instead of lost. A component already disposed, or a page already gone, has nothing left to refresh.
    private void OnChanged() => _ = RefreshAsync();

    internal async Task RefreshAsync()
    {
        try
        {
            // A page already gone has nothing left to refresh.
            _ = await ScriptCall.RunAsync(_refresh);
        }
        catch (ObjectDisposedException exception)
        {
            State.Logger.LogDebug(exception, "A component disposed meanwhile did not apply the appearance that changed.");
        }
        catch (Exception exception)
        {
            State.Logger.LogError(exception, "A component could not apply the appearance that changed.");
        }
    }
}
