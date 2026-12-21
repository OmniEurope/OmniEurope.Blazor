using LyraEuropa.Blazor.Showcase.Resources;

namespace LyraEuropa.Blazor.Showcase;

public partial class App
{
    [Inject]
    private IStringLocalizer<ShowcaseStrings> Text { get; set; } = default!;
}
