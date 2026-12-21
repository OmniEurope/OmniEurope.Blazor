using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Actions;

/// <summary>One button variant with the action it typically carries: its name, its label and its icon.</summary>
/// <param name="Variant">The variant of the button.</param>
/// <param name="Name">The name of the variant, as a row header.</param>
/// <param name="Action">The label of the action the variant carries.</param>
/// <param name="Icon">The icon shown before the label.</param>
public sealed record ButtonSample(LyraButtonVariant Variant, string Name, string Action, LyraIconName Icon)
{
    /// <summary>Every variant of <see cref="LyraButtonVariant"/>, each with an action that suits its role.</summary>
    public static IReadOnlyList<ButtonSample> All { get; } =
    [
        new(LyraButtonVariant.Primary, "Primary", "Save", LyraIconName.Save),
        new(LyraButtonVariant.Secondary, "Secondary", "Edit", LyraIconName.Edit),
        new(LyraButtonVariant.Ghost, "Ghost", "Refresh", LyraIconName.Refresh),
        new(LyraButtonVariant.Success, "Success", "Confirm", LyraIconName.Check),
        new(LyraButtonVariant.Warning, "Warning", "Suspend", LyraIconName.Warning),
        new(LyraButtonVariant.Info, "Info", "Details", LyraIconName.Info),
        new(LyraButtonVariant.Danger, "Danger", "Delete", LyraIconName.Delete),
        new(LyraButtonVariant.GhostDanger, "GhostDanger", "Abandon", LyraIconName.Close)
    ];

    /// <summary>The sample of a variant, the primary one for a value the list does not hold.</summary>
    public static ButtonSample Of(LyraButtonVariant variant) =>
        All.FirstOrDefault(sample => sample.Variant == variant) ?? All[0];
}
