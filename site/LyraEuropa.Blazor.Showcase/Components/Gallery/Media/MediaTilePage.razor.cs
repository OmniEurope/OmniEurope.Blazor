using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Media;

/// <summary>The media tile page: the stream, how the picture fills the tile, the sound, the status icons and the drawing layer.</summary>
public partial class MediaTilePage
{
    [Inject]
    private IStringLocalizer<MediaStrings> Text { get; set; } = default!;

    private bool HasStream { get; set; } = true;

    private bool CoverChosen { get; set; }

    private bool Muted { get; set; } = true;

    private bool ShowPopOut { get; set; } = true;

    private bool Zoomable { get; set; } = true;

    private bool ShowZoom { get; set; } = true;

    private bool ShowFullscreen { get; set; } = true;

    private bool MicrophoneMuted { get; set; }

    private bool ScreenSharing { get; set; }

    private bool CameraActive { get; set; }

    // The connection state: Neutral stands for none here (the page's own choice, not a meaning of LyraTone), and each
    // other tone carries the text an application would show with it.
    private LyraTone StatusChoice { get; set; } = LyraTone.Neutral;

    private IReadOnlyList<LyraOption<LyraTone>> StatusOptions =>
    [
        new(LyraTone.Neutral, Text["MediaTileStatusNone"]),
        new(LyraTone.Info, Text["MediaTileStatusConnecting"]),
        new(LyraTone.Warning, Text["MediaTileStatusWeak"]),
        new(LyraTone.Danger, Text["MediaTileStatusFailed"])
    ];

    private string? StatusText => StatusChoice switch
    {
        LyraTone.Info => Text["MediaTileStatusConnecting"].Value,
        LyraTone.Warning => Text["MediaTileStatusWeak"].Value,
        LyraTone.Danger => Text["MediaTileStatusFailed"].Value,
        _ => null
    };

    private bool Drawing { get; set; } = true;

    private bool ShowDrawingToolbar { get; set; } = true;

    private bool DrawingReadOnly { get; set; }

    private LyraInkTool Tool { get; set; }

    private bool EraserChosen
    {
        get => Tool == LyraInkTool.Eraser;
        set => Tool = value ? LyraInkTool.Eraser : LyraInkTool.Pen;
    }
}
