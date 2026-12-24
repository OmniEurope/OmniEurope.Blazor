using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Actions family of the gallery: its pages, in menu order.</summary>
internal static class ActionsFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyActions", LyraIconName.Play, typeof(ActionsStrings),
    [
        new("buttons", "ButtonsTitle", "ButtonsDescription", LyraIconName.Play,
            ["LyraButton", "LyraCopyButton", "LyraSplitButton", "LyraToggleButton"],
            [
                "Actions/ButtonsExample.razor", "Actions/ButtonsExample.razor.cs",
                "Actions/ButtonSizesExample.razor", "Actions/ButtonSizesExample.razor.cs",
                "Actions/ButtonStatesExample.razor", "Actions/ButtonStatesExample.razor.cs",
                "Actions/ButtonVariantColumnExample.razor", "Actions/ButtonVariantColumnExample.razor.cs",
                "Actions/ButtonInlineExample.razor", "Actions/ButtonInlineExample.razor.cs",
                "Actions/BusyButtonsExample.razor", "Actions/BusyButtonsExample.razor.cs",
                "Actions/CopyButtonsExample.razor", "Actions/CopyButtonsExample.razor.cs",
                "Actions/ButtonSample.cs", "Actions/SimulatedWork.cs"
            ]),
        new("split-buttons", "SplitButtonsTitle", "SplitButtonsDescription", LyraIconName.ChevronDown,
            ["LyraSplitButton", "LyraMenuItem"],
            [
                "Actions/SplitButtonExample.razor", "Actions/SplitButtonExample.razor.cs",
                "Actions/SplitButtonStatesExample.razor", "Actions/SplitButtonStatesExample.razor.cs",
                "Actions/SplitButtonVariantsExample.razor", "Actions/SplitButtonVariantsExample.razor.cs",
                "Actions/SimulatedWork.cs"
            ]),
        new("toggle-buttons", "ToggleButtonsTitle", "ToggleButtonsDescription", LyraIconName.Swap,
            ["LyraToggleButton"],
            [
                "Actions/ToggleButtonExample.razor", "Actions/ToggleButtonExample.razor.cs",
                "Actions/ToggleToolbarExample.razor", "Actions/ToggleToolbarExample.razor.cs",
                "Actions/ToggleStatesExample.razor", "Actions/ToggleStatesExample.razor.cs",
                "Actions/ToggleSizesExample.razor", "Actions/ToggleSizesExample.razor.cs"
            ])
    ]);
}
