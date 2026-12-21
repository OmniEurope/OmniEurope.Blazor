using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Layout;

/// <summary>One button of the stack examples: its icon, its label and its size.</summary>
/// <param name="Icon">The icon shown before the label.</param>
/// <param name="Label">The label of the button.</param>
/// <param name="Size">The size of the button; buttons of three sizes make an alignment visible.</param>
public sealed record StackItem(LyraIconName Icon, string Label, LyraControlSize Size)
{
    /// <summary>Eight actions: enough to fill a row and make it overflow.</summary>
    public static IReadOnlyList<StackItem> All { get; } =
    [
        new(LyraIconName.Check, "Validate", LyraControlSize.Small),
        new(LyraIconName.Edit, "Edit", LyraControlSize.Large),
        new(LyraIconName.Copy, "Copy", LyraControlSize.Medium),
        new(LyraIconName.Download, "Download", LyraControlSize.Small),
        new(LyraIconName.Upload, "Upload", LyraControlSize.Large),
        new(LyraIconName.Archive, "Archive", LyraControlSize.Medium),
        new(LyraIconName.Refresh, "Refresh", LyraControlSize.Small),
        new(LyraIconName.Settings, "Settings", LyraControlSize.Medium)
    ];
}
