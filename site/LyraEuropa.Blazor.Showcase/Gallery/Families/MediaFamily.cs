using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Media family of the gallery: its pages, in menu order.</summary>
internal static class MediaFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyMedia", LyraIconName.Monitor, typeof(MediaStrings),
    [
        // A live video, its status, its actions and a drawing layer laid over the picture: two tiles exchange their strokes.
        new("media-tile", "MediaTileTitle", "MediaTileDescription", LyraIconName.VideoCamera,
            ["LyraMediaTile"],
            [
                "Media/MediaTileExample.razor", "Media/MediaTileExample.razor.cs"
            ]),
        // One main item and a strip of thumbnails, from the width of the stage: the call scene.
        new("media-stage", "MediaStageTitle", "MediaStageDescription", LyraIconName.Users,
            ["LyraMediaStage"],
            [
                "Media/MediaStageExample.razor", "Media/MediaStageExample.razor.cs"
            ])
    ]);
}
