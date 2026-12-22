using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Data;

/// <summary>The System journal page: the ready-made page over a demonstration source, whose offers, arrivals and failures are settings.</summary>
public partial class SystemJournalPage
{
    [Inject]
    private IStringLocalizer<DataStrings> Text { get; set; } = default!;

    private bool Complete { get; set; } = true;

    private bool Arrivals { get; set; } = true;

    private bool Failing { get; set; }
}
