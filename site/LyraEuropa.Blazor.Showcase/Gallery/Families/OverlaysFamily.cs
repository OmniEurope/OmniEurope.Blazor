using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Overlays family of the gallery: its pages, in menu order.</summary>
internal static class OverlaysFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyOverlays", LyraIconName.PictureInPicture, typeof(OverlaysStrings),
    [
        new("dialogs", "DialogsTitle", "DialogsDescription", LyraIconName.PictureInPicture,
            ["LyraDialog", "LyraComponentsHost", "LyraOverlayService"],
            [
                "Overlays/DialogsExample.razor", "Overlays/DialogsExample.razor.cs",
                "Overlays/ServiceDialogsExample.razor", "Overlays/ServiceDialogsExample.razor.cs",
                "Overlays/DialogVariantsExample.razor", "Overlays/DialogVariantsExample.razor.cs",
                "Overlays/DialogSizesExample.razor", "Overlays/DialogSizesExample.razor.cs",
                "Overlays/DialogIntentsExample.razor", "Overlays/DialogIntentsExample.razor.cs"
            ]),
        new("context-menus", "ContextMenusTitle", "ContextMenusDescription", LyraIconName.Menu,
            ["LyraContextMenu", "LyraMenuItem", "LyraSubMenu"],
            [
                "Overlays/ContextMenusExample.razor", "Overlays/ContextMenusExample.razor.cs",
                "Overlays/ContextMenuRowsExample.razor", "Overlays/ContextMenuRowsExample.razor.cs",
                "Overlays/SingleOpenMenu.cs"
            ]),
        new("overflow-menu", "OverflowMenuTitle", "OverflowMenuDescription", LyraIconName.Menu,
            ["LyraOverflowMenu", "LyraMenuItem", "LyraSubMenu"],
            [
                "Overlays/OverflowMenuExample.razor", "Overlays/OverflowMenuExample.razor.cs",
                "Overlays/OverflowMenuSubmenuExample.razor", "Overlays/OverflowMenuSubmenuExample.razor.cs",
                "Overlays/SingleOpenMenu.cs"
            ]),
        new("popover", "PopoverTitle", "PopoverDescription", LyraIconName.Chat,
            ["LyraPopover"],
            [
                "Overlays/PopoverExample.razor", "Overlays/PopoverExample.razor.cs"
            ])
    ]);
}
