using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Diagram family of the gallery: its pages, in menu order.</summary>
internal static class DiagramFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyDiagram", LyraIconName.Graph, typeof(DiagramStrings),
    [
        new("mind-map", "MindMapTitle", "MindMapDescription", LyraIconName.Graph,
            ["LyraMindMap", "LyraMindMapToolbar", "LyraMindMapNodeProperties", "LyraGitGraph"],
            [
                "Diagram/MindMapExample.razor", "Diagram/MindMapExample.razor.cs",
                "Diagram/MindMapJsonExample.razor", "Diagram/MindMapJsonExample.razor.cs",
                "Diagram/GitGraphExample.razor", "Diagram/GitGraphExample.razor.cs",
                "Diagram/MindMapSample.cs"
            ])
    ]);
}
