namespace OmniEurope.Blazor.Components;

/// <summary>
/// The address of every JavaScript module the components import through <c>IJSRuntime</c>, written
/// once. Each is a file of the library's <c>wwwroot</c>, served to the host under
/// <c>_content/OmniEurope.Blazor/</c>; a test checks that every constant names a file that exists.
/// </summary>
internal static class OmniModules
{
    private const string Root = "./_content/OmniEurope.Blazor/";

    /// <summary>The general helpers: first invalid field, text selection, document metadata, history, clipboard, boot splash, scroll watching, chart height ceiling.</summary>
    internal const string Interop = Root + "omniInterop.js";

    /// <summary>The text size and the size of the controls, laid on the document root.</summary>
    internal const string Appearance = Root + "omni-appearance.js";

    /// <summary>The back-to-top button: shown past a scroll threshold of the content, which it brings back to its top.</summary>
    internal const string BackToTop = Root + "omni-back-to-top.js";

    /// <summary>The code editor and the diff viewer.</summary>
    internal const string CodeEditor = Root + "omni-code-editor.js";

    /// <summary>The dialog surface: attaching, detaching and freezing its scale.</summary>
    internal const string Dialog = Root + "omni-dialog.js";

    /// <summary>File download, for the HTML editor and the Markdown export button.</summary>
    internal const string DocumentEditor = Root + "omni-document-editor.js";

    /// <summary>The document viewer: the size of its pages, the zoom that fits their width and the page in view.</summary>
    internal const string DocumentViewer = Root + "omni-document-viewer.js";

    /// <summary>Focus management, roving focus, outside-click and menu dismissal.</summary>
    internal const string Focus = Root + "omni-focus.js";

    /// <summary>The data grid and the data list: layout, frozen columns, resizing, auto-fit, filter menus, fill.</summary>
    internal const string Grid = Root + "omni-grid.js";

    /// <summary>The HTML editor surface.</summary>
    internal const string HtmlEditor = Root + "omni-html-editor.js";

    /// <summary>The freehand drawing pad: pointer input, drawing, theme and size redraws, PNG export.</summary>
    internal const string InkCanvas = Root + "omni-ink-canvas.js";

    /// <summary>The drag data of the tree items.</summary>
    internal const string Tree = Root + "omni-tree.js";

    /// <summary>The Kanban board surface and card focus.</summary>
    internal const string Kanban = Root + "omni-kanban.js";
    /// <summary>The sortable list: pointer, finger and pen drags, drop zones, keyboard and item focus.</summary>
    internal const string Sortable = Root + "omni-sortable.js";

    /// <summary>The log viewer: following the tail, pinning and revealing lines.</summary>
    internal const string LogViewer = Root + "omni-log-viewer.js";

    /// <summary>The mail template editor: the rendered mail in a shadow root, its styles given through the CSSOM; the caret insertion of a variable in the subject; the marking of the tokens in the body.</summary>
    internal const string MailPreview = Root + "omni-mail-preview.js";

    /// <summary>The mind map canvas: gestures, label measurement and focus.</summary>
    internal const string MindMap = Root + "omni-mindmap.js";

    /// <summary>The map: tile layer, line and marker placement, pan, wheel and keyboard zoom, framing of the content.</summary>
    internal const string Map = Root + "omni-map.js";

    /// <summary>The new version banner: reading the deployed version, and the reload through the waiting service worker.</summary>
    internal const string NewVersion = Root + "omni-new-version.js";

    /// <summary>The media tile: the stream of a video, the rectangle its picture occupies, full screen, and the export of the frame with its strokes.</summary>
    internal const string MediaTile = Root + "omni-media-tile.js";

    /// <summary>The page header: the sideways scroll of a title longer than its line.</summary>
    internal const string PageHeader = Root + "omni-page-header.js";

    /// <summary>The browser cache of the user preferences, with the tab-visibility and other-tab notifications.</summary>
    internal const string Preferences = Root + "omni-preferences.js";

    /// <summary>The text-entry fields' <c>SelectOnFocus</c>: the whole content selected when the field is entered, a mouse press included.</summary>
    internal const string SelectOnFocus = Root + "omni-select-on-focus.js";

    /// <summary>The stat tile: its label kept on one line, smaller or cut when it does not fit.</summary>
    internal const string StatTile = Root + "omni-stat-tile.js";

    /// <summary>The scheduler surface.</summary>
    internal const string Scheduler = Root + "omni-scheduler.js";

    /// <summary>The spreadsheet surface: editor focus and cell reveal.</summary>
    internal const string Spreadsheet = Root + "omni-spreadsheet.js";

    /// <summary>The structured document editor: the plain-text editing of the runs of a paragraph, read back by their identifier.</summary>
    internal const string StructuredDocument = Root + "omni-structured-document.js";

    /// <summary>The theme scope: applying and clearing its tokens.</summary>
    internal const string Theme = Root + "omni-theme.js";

    /// <summary>Trou noir's field: the black hole drawn by a WebGL shader on the scope's canvas.</summary>
    internal const string BlackHole = Root + "omni-black-hole.js";

    /// <summary>Octet's field: pixel stars that twinkle and scroll in parallax, drawn on the scope's canvas.</summary>
    internal const string PixelStars = Root + "omni-pixel-stars.js";

    /// <summary>Tooltips, including the ones installed for native <c>title</c> attributes.</summary>
    internal const string Tooltip = Root + "omni-tooltip.js";
}
