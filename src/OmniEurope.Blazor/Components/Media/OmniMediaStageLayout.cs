namespace OmniEurope.Blazor.Components;

/// <summary>How an <see cref="OmniMediaStage{TItem}"/> places its items.</summary>
public enum OmniMediaStageLayout
{
    /// <summary>
    /// One large main item and a strip of thumbnails beside it (wide) or below it (narrow); a thumbnail becomes the main
    /// item with a click or from the keyboard.
    /// </summary>
    Spotlight,

    /// <summary>
    /// Every item at the same size, side by side in equal 16:9 frames that share the stage (two side by side, three,
    /// two by two, three by two...), with no thumbnail strip and nothing that scrolls. The main item is kept, not shown
    /// large, for a return to <see cref="Spotlight"/>.
    /// </summary>
    Grid
}
