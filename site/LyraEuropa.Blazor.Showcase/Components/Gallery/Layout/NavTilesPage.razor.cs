using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Layout;

/// <summary>The Navigation tiles page: three tiles shaped by their own settings, one tile per tone, six narrow tiles whose titles fit one line, and a grid with a double-width tile.</summary>
public partial class NavTilesPage
{
    private static readonly LyraTone[] Tones =
        [LyraTone.Neutral, LyraTone.Accent, LyraTone.Info, LyraTone.Success, LyraTone.Warning, LyraTone.Danger];

    [Inject]
    private IStringLocalizer<LayoutStrings> Text { get; set; } = default!;

    private LyraTone Tone { get; set; } = LyraTone.Accent;

    private bool ShowDescription { get; set; } = true;

    private bool FitTitle { get; set; } = true;

    private bool Center { get; set; }

    private bool DisableLast { get; set; }

    private IReadOnlyList<LyraOption<LyraTone>> ToneOptions =>
        [.. Tones.Select(tone => new LyraOption<LyraTone>(tone, Text[$"NavTilesTone{tone}"]))];
}
