using OmniEurope.Blazor.Showcase.Resources.Gallery;

namespace OmniEurope.Blazor.Showcase.Components.Gallery.Media;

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

    // The connection state: Neutral stands for none here (the page's own choice, not a meaning of OmniTone), and each
    // other tone carries the text an application would show with it.
    private OmniTone StatusChoice { get; set; } = OmniTone.Neutral;

    private IReadOnlyList<OmniOption<OmniTone>> StatusOptions =>
    [
        new(OmniTone.Neutral, Text["MediaTileStatusNone"]),
        new(OmniTone.Info, Text["MediaTileStatusConnecting"]),
        new(OmniTone.Warning, Text["MediaTileStatusWeak"]),
        new(OmniTone.Danger, Text["MediaTileStatusFailed"])
    ];

    private string? StatusText => StatusChoice switch
    {
        OmniTone.Info => Text["MediaTileStatusConnecting"].Value,
        OmniTone.Warning => Text["MediaTileStatusWeak"].Value,
        OmniTone.Danger => Text["MediaTileStatusFailed"].Value,
        _ => null
    };

    private bool Drawing { get; set; } = true;

    private bool ShowDrawingToolbar { get; set; } = true;

    private bool DrawingReadOnly { get; set; }

    private OmniInkTool Tool { get; set; }

    private bool EraserChosen
    {
        get => Tool == OmniInkTool.Eraser;
        set => Tool = value ? OmniInkTool.Eraser : OmniInkTool.Pen;
    }
}
