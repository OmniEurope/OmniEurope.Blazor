using LyraEuropa.Blazor.Showcase.Examples.Editor;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Editor;

/// <summary>The WYSIWYG editor page: the toolbar a page picks, trims and extends, the HTML it binds, and the extensions a host brings.</summary>
public partial class HtmlEditorPage
{
    [Inject]
    private IStringLocalizer<EditorStrings> Text { get; set; } = default!;

    private string Body { get; set; } = HtmlEditorSamples.Letter;

    private LyraHtmlEditorMode Mode { get; set; } = LyraHtmlEditorMode.Visual;

    private HtmlEditorToolbarChoice Toolbar { get; set; } = HtmlEditorToolbarChoice.Complete;

    private bool LimitToolbarRows { get; set; } = true;

    private bool ToolbarLabels { get; set; } = true;

    private bool ShowCommand { get; set; } = true;

    private bool ShowCustomTools { get; set; }

    private bool EnableBold { get; set; } = true;

    private bool EnableItalic { get; set; } = true;

    private bool EnableSubscript { get; set; } = true;

    private bool EnableSuperscript { get; set; } = true;

    private bool EnableIndent { get; set; } = true;

    private bool EnableOutdent { get; set; } = true;

    private bool ShowPreview { get; set; } = true;

    private bool Disabled { get; set; }

    private double RowsValue { get; set; } = 10;

    private int Rows => (int)RowsValue;

    /// <summary>The commands the switches take off the toolbar, whatever the toolbar chosen.</summary>
    private IReadOnlyCollection<LyraHtmlEditorAction> HiddenActions
    {
        get
        {
            List<LyraHtmlEditorAction> hidden = [];
            AddWhen(!EnableBold, LyraHtmlEditorAction.Bold);
            AddWhen(!EnableItalic, LyraHtmlEditorAction.Italic);
            AddWhen(!EnableSubscript, LyraHtmlEditorAction.Subscript);
            AddWhen(!EnableSuperscript, LyraHtmlEditorAction.Superscript);
            AddWhen(!EnableIndent, LyraHtmlEditorAction.Indent);
            AddWhen(!EnableOutdent, LyraHtmlEditorAction.Outdent);
            return hidden;

            void AddWhen(bool condition, LyraHtmlEditorAction action)
            {
                if (condition)
                {
                    hidden.Add(action);
                }
            }
        }
    }

    private IReadOnlyList<LyraOption<LyraHtmlEditorMode>> ModeOptions =>
    [
        new(LyraHtmlEditorMode.Visual, Text["HtmlEditorModeVisual"]),
        new(LyraHtmlEditorMode.Source, Text["HtmlEditorModeSource"])
    ];

    private IReadOnlyList<LyraOption<HtmlEditorToolbarChoice>> ToolbarOptions =>
    [
        new(HtmlEditorToolbarChoice.Complete, Text["HtmlEditorToolbarComplete"]),
        new(HtmlEditorToolbarChoice.Essential, Text["HtmlEditorToolbarEssential"]),
        new(HtmlEditorToolbarChoice.Reordered, Text["HtmlEditorToolbarReordered"])
    ];
}
