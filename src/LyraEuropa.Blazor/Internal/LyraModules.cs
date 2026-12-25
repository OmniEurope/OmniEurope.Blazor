namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The address of every JavaScript module the components import through <c>IJSRuntime</c>, written
/// once. Each is a file of the library's <c>wwwroot</c>, served to the host under
/// <c>_content/LyraEuropa.Blazor/</c>; a test checks that every constant names a file that exists.
/// </summary>
internal static class LyraModules
{
    private const string Root = "./_content/LyraEuropa.Blazor/";

    /// <summary>The general helpers: first invalid field, text selection, document metadata, history, clipboard, boot splash, scroll watching, chart height ceiling.</summary>
    internal const string Interop = Root + "lyraInterop.js";

    /// <summary>The text size and the size of the controls, laid on the document root.</summary>
    internal const string Appearance = Root + "lyra-appearance.js";

    /// <summary>The back-to-top button: shown past a scroll threshold of the content, which it brings back to its top.</summary>
    internal const string BackToTop = Root + "lyra-back-to-top.js";

    /// <summary>The charts: the size their drawings are shown at, which their text follows.</summary>
    internal const string Chart = Root + "lyra-chart.js";

    /// <summary>The code editor and the diff viewer.</summary>
    internal const string CodeEditor = Root + "lyra-code-editor.js";

    /// <summary>The dialog surface: attaching, detaching and freezing its scale.</summary>
    internal const string Dialog = Root + "lyra-dialog.js";

    /// <summary>File download, for the HTML editor and the Markdown export button.</summary>
    internal const string DocumentEditor = Root + "lyra-document-editor.js";

    /// <summary>The document viewer: the size of its pages, the zoom that fits their width and the page in view.</summary>
    internal const string DocumentViewer = Root + "lyra-document-viewer.js";

    /// <summary>Focus management, roving focus, outside-click and menu dismissal.</summary>
    internal const string Focus = Root + "lyra-focus.js";

    /// <summary>The data grid and the data list: layout, frozen columns, resizing, auto-fit, filter menus, fill.</summary>
    internal const string Grid = Root + "lyra-grid.js";

    /// <summary>The HTML editor surface.</summary>
    internal const string HtmlEditor = Root + "lyra-html-editor.js";

    /// <summary>The freehand drawing pad: pointer input, drawing, theme and size redraws, PNG export.</summary>
    internal const string InkCanvas = Root + "lyra-ink-canvas.js";

    /// <summary>The drag data of the tree items.</summary>
    internal const string Tree = Root + "lyra-tree.js";

    /// <summary>The Kanban board surface and card focus.</summary>
    internal const string Kanban = Root + "lyra-kanban.js";
    /// <summary>The sortable list: pointer, finger and pen drags, drop zones, keyboard and item focus.</summary>
    internal const string Sortable = Root + "lyra-sortable.js";

    /// <summary>The log viewer: following the tail, pinning and revealing lines.</summary>
    internal const string LogViewer = Root + "lyra-log-viewer.js";

    /// <summary>The mail template editor: the rendered mail in a shadow root, its styles given through the CSSOM; the caret insertion of a variable in the subject; the marking of the tokens in the body.</summary>
    internal const string MailPreview = Root + "lyra-mail-preview.js";

    /// <summary>The mind map canvas: gestures, label measurement and focus.</summary>
    internal const string MindMap = Root + "lyra-mindmap.js";

    /// <summary>The map: tile layer, line and marker placement, pan, wheel and keyboard zoom, framing of the content.</summary>
    internal const string Map = Root + "lyra-map.js";

    /// <summary>The new version banner: reading the deployed version, and the reload through the waiting service worker.</summary>
    internal const string NewVersion = Root + "lyra-new-version.js";

    /// <summary>The media tile: the stream of a video, the rectangle its picture occupies, full screen, and the export of the frame with its strokes.</summary>
    internal const string MediaTile = Root + "lyra-media-tile.js";

    /// <summary>The page header: the sideways scroll of a title longer than its line.</summary>
    internal const string PageHeader = Root + "lyra-page-header.js";

    /// <summary>The browser cache of the user preferences, with the tab-visibility and other-tab notifications.</summary>
    internal const string Preferences = Root + "lyra-preferences.js";

    /// <summary>The text-entry fields' <c>SelectOnFocus</c>: the whole content selected when the field is entered, a mouse press included.</summary>
    internal const string SelectOnFocus = Root + "lyra-select-on-focus.js";

    /// <summary>The stat tile: its label kept on one line, smaller or cut when it does not fit.</summary>
    internal const string StatTile = Root + "lyra-stat-tile.js";

    /// <summary>The scheduler surface.</summary>
    internal const string Scheduler = Root + "lyra-scheduler.js";

    /// <summary>The spreadsheet surface: editor focus and cell reveal.</summary>
    internal const string Spreadsheet = Root + "lyra-spreadsheet.js";

    /// <summary>The structured document editor: the plain-text editing of the runs of a paragraph, read back by their identifier.</summary>
    internal const string StructuredDocument = Root + "lyra-structured-document.js";

    /// <summary>The system journal page: whether its tab is shown and whether its lines are at their top.</summary>
    internal const string SystemJournal = Root + "lyra-system-journal.js";

    /// <summary>The theme scope: applying and clearing its tokens.</summary>
    internal const string Theme = Root + "lyra-theme.js";

    /// <summary>Trou noir's field: the black hole drawn by a WebGL shader on the scope's canvas.</summary>
    internal const string BlackHole = Root + "lyra-black-hole.js";

    /// <summary>Octet's field: pixel stars that twinkle and scroll in parallax, drawn on the scope's canvas.</summary>
    internal const string PixelStars = Root + "lyra-pixel-stars.js";

    /// <summary>Tooltips, including the ones installed for native <c>title</c> attributes.</summary>
    internal const string Tooltip = Root + "lyra-tooltip.js";
}
