using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Shell;

/// <summary>A loading bar under a header, with buttons that start loads of different lengths through the loading state.</summary>
public partial class LoadingBarExample : IDisposable
{
    /// <summary>
    /// The lengths of the demonstration loads. Several, because a real load does not announce its own:
    /// three seconds show only the start of the curve of the filling bar, ten show it slowing down.
    /// </summary>
    private static readonly int[] DemonstrationSeconds = [3, 5, 10];

    /// <summary>A sweep across the bar, or a fill that slows down without finishing while the load lasts.</summary>
    [Parameter]
    public LyraLoadingBarMode Mode { get; set; } = LyraLoadingBarMode.Sweep;

    /// <summary>
    /// A class set on the bar itself, where the colour is redefined: <c>--lyra-loading-bar-color</c> is
    /// declared on the bar, so a rule of the host's stylesheet must target the bar to change it.
    /// </summary>
    [Parameter]
    public string? BarClass { get; set; }

    /// <summary>How long a load runs before the bar is drawn.</summary>
    [Parameter]
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(400);

    private bool Refreshing { get; set; }

    [Inject]
    private LyraLoadingState Loading { get; set; } = default!;

    protected override void OnInitialized() => Loading.Changed += OnLoadingChanged;

    /// <summary>
    /// Runs a load for the time asked. The tracking is disposed in every case, or an interruption would
    /// leave the bar on for good.
    /// </summary>
    private async Task LoadAsync(double seconds)
    {
        using var tracked = Loading.Track();
        await Task.Delay(TimeSpan.FromSeconds(seconds));
    }

    /// <summary>
    /// A refresh nobody asked for: tracked like any other call, as an HTTP handler would, but inside a background
    /// scope, so the bar never says it.
    /// </summary>
    private async Task RefreshAsync()
    {
        Refreshing = true;
        using (LyraLoadingState.Background())
        {
            await LoadAsync(3);
        }

        Refreshing = false;
    }

    private void OnLoadingChanged() => _ = InvokeAsync(StateHasChanged);

    /// <inheritdoc />
    public void Dispose()
    {
        Loading.Changed -= OnLoadingChanged;
        GC.SuppressFinalize(this);
    }
}
