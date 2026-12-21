using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Editor family of the gallery: its pages, in menu order.</summary>
internal static class EditorFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyEditor", LyraIconName.BracketsCurly, typeof(EditorStrings),
    [
        new("html-editor", "HtmlEditorTitle", "HtmlEditorDescription", LyraIconName.Edit,
            ["LyraHtmlEditor", "LyraCharacterPalette", "LyraMailTemplateEditor"],
            [
                "Editor/HtmlEditorExample.razor", "Editor/HtmlEditorExample.razor.cs",
                "Editor/HtmlEditorCharactersExample.razor", "Editor/HtmlEditorCharactersExample.razor.cs",
                "Editor/HtmlEditorRenderedExample.razor", "Editor/HtmlEditorRenderedExample.razor.cs",
                "Editor/HtmlEditorBoundExample.razor", "Editor/HtmlEditorBoundExample.razor.cs",
                "Editor/HtmlEditorGalleryExample.razor", "Editor/HtmlEditorGalleryExample.razor.cs",
                "Editor/HtmlEditorHostCommandsExample.razor", "Editor/HtmlEditorHostCommandsExample.razor.cs",
                "Editor/HtmlEditorAnnotatedExample.razor", "Editor/HtmlEditorAnnotatedExample.razor.cs",
                "Editor/HtmlEditorExtensionExample.razor", "Editor/HtmlEditorExtensionExample.razor.cs",
                "Editor/HtmlEditorDialogExample.razor", "Editor/HtmlEditorDialogExample.razor.cs",
                "Editor/MailTemplateExample.razor", "Editor/MailTemplateExample.razor.cs",
                "Editor/HtmlEditorIconsExample.razor",
                "Editor/HtmlEditorToolbarChoice.cs", "Editor/HtmlEditorSamples.cs", "Editor/SampleProofreader.cs"
            ]),
        // The word processor is the same component as the editor, on a sheet: this page shows that form.
        new("document-editor", "DocumentEditorTitle", "DocumentEditorDescription", LyraIconName.Document,
            ["LyraHtmlEditor"],
            [
                "Editor/DocumentEditorExample.razor", "Editor/DocumentEditorExample.razor.cs"
            ]),
        new("ink-canvas", "InkCanvasTitle", "InkCanvasDescription", LyraIconName.Palette,
            ["LyraInkCanvas"],
            [
                "Editor/InkCanvasExample.razor", "Editor/InkCanvasExample.razor.cs",
                "Editor/InkSamples.cs"
            ]),
        // The pages of a document the host converted, read only: a picture page and an HTML page whose fields answer.
        new("document-viewer", "DocumentViewerTitle", "DocumentViewerDescription", LyraIconName.FileDoc,
            ["LyraDocumentViewer"],
            [
                "Editor/DocumentViewerExample.razor", "Editor/DocumentViewerExample.razor.cs",
                "Editor/DocumentViewerSamples.cs"
            ]),
        // A document the host converted to the neutral model, edited in place: text, fields, a drawing, and the change set reported back.
        new("structured-document", "StructuredDocumentTitle", "StructuredDocumentDescription", LyraIconName.FileDoc,
            ["LyraDocumentEditor"],
            [
                "Editor/StructuredDocumentExample.razor", "Editor/StructuredDocumentExample.razor.cs",
                "Editor/StructuredDocumentSamples.cs"
            ]),
        new("code-editor", "CodeEditorTitle", "CodeEditorDescription", LyraIconName.BracketsCurly,
            ["LyraCodeEditor"],
            [
                "Editor/CodeEditorExample.razor", "Editor/CodeEditorExample.razor.cs",
                "Editor/CodeEditorBoundExample.razor", "Editor/CodeEditorBoundExample.razor.cs",
                "Editor/CodeSamples.cs"
            ]),
        new("code-reading", "CodeReadingTitle", "CodeReadingDescription", LyraIconName.BracketsCurly,
            ["LyraCodeBlock", "LyraCodeViewer", "LyraUnifiedDiff", "LyraDiffViewer"],
            [
                "Editor/CodeBlockExample.razor", "Editor/CodeBlockExample.razor.cs",
                "Editor/CodeBlockAnsiExample.razor", "Editor/CodeBlockAnsiExample.razor.cs",
                "Editor/CodeViewerExample.razor", "Editor/CodeViewerExample.razor.cs",
                "Editor/CodeViewerExcerptExample.razor", "Editor/CodeViewerExcerptExample.razor.cs",
                "Editor/UnifiedDiffExample.razor", "Editor/UnifiedDiffExample.razor.cs",
                "Editor/DiffViewerExample.razor", "Editor/DiffViewerExample.razor.cs",
                "Editor/DiffViewerNavigationExample.razor", "Editor/DiffViewerNavigationExample.razor.cs",
                "Editor/CodeReadingSamples.cs"
            ])
    ]);
}
