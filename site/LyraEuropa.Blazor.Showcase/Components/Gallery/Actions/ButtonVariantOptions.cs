using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Actions;

/// <summary>The button variant choices the Buttons and Split buttons pages offer in their settings.</summary>
internal static class ButtonVariantOptions
{
    /// <summary>Every button variant, with its translated name.</summary>
    /// <param name="text">The strings of the actions pages.</param>
    /// <returns>The options, in display order.</returns>
    public static IReadOnlyList<LyraOption<LyraButtonVariant>> For(IStringLocalizer<ActionsStrings> text) =>
    [
        new(LyraButtonVariant.Primary, text["ButtonsVariantPrimary"]),
        new(LyraButtonVariant.Secondary, text["ButtonsVariantSecondary"]),
        new(LyraButtonVariant.Ghost, text["ButtonsVariantGhost"]),
        new(LyraButtonVariant.Success, text["ButtonsVariantSuccess"]),
        new(LyraButtonVariant.Warning, text["ButtonsVariantWarning"]),
        new(LyraButtonVariant.Info, text["ButtonsVariantInfo"]),
        new(LyraButtonVariant.Danger, text["ButtonsVariantDanger"]),
        new(LyraButtonVariant.GhostDanger, text["ButtonsVariantGhostDanger"])
    ];
}
