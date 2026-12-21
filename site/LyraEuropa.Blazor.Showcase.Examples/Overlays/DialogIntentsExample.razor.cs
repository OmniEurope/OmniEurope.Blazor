using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Overlays;

/// <summary>One dialog opened with each intention, its focus on the panel.</summary>
public partial class DialogIntentsExample
{
    private bool Opened { get; set; }

    private LyraTone Intent { get; set; }

    private void OpenIntent(LyraTone intent)
    {
        Intent = intent;
        Opened = true;
    }
}
