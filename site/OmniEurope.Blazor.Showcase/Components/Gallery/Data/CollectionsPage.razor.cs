using OmniEurope.Blazor.Showcase.Resources.Gallery;

namespace OmniEurope.Blazor.Showcase.Components.Gallery.Data;

/// <summary>
/// The Collections page: pictures to put in order and drop on zones, a board of movable cards and a searchable log; the
/// layout of the pictures and the log's search field and wrapping as settings.
/// </summary>
public partial class CollectionsPage
{
    [Inject]
    private IStringLocalizer<DataStrings> Text { get; set; } = default!;

    private bool Grid { get; set; } = true;

    private bool ShowSearch { get; set; } = true;

    private bool Wrap { get; set; }
}
