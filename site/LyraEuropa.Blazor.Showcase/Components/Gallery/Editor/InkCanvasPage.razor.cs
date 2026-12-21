using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Editor;

/// <summary>The drawing pad page: its toolbar, its shape, and whether it can be drawn on.</summary>
public partial class InkCanvasPage
{
    [Inject]
    private IStringLocalizer<EditorStrings> Text { get; set; } = default!;

    private bool ShowToolbar { get; set; } = true;

    private bool Wide { get; set; }

    private LyraInkTool Tool { get; set; }

    private bool ReadOnly { get; set; }

    private bool EraserChosen
    {
        get => Tool == LyraInkTool.Eraser;
        set => Tool = value ? LyraInkTool.Eraser : LyraInkTool.Pen;
    }

    private bool Disabled { get; set; }
}
