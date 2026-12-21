using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>A single badge: its tone, its fill, its label and an optional icon are parameters.</summary>
public partial class BadgeExample
{
    /// <summary>What the badge means.</summary>
    [Parameter]
    public LyraTone Tone { get; set; } = LyraTone.Accent;

    /// <summary>How the tone is drawn: tinted, outlined or solid.</summary>
    [Parameter]
    public LyraFill Fill { get; set; } = LyraFill.Tonal;

    /// <summary>The corners of the badge: pill, rounded or square.</summary>
    [Parameter]
    public LyraBadgeShape Shape { get; set; } = LyraBadgeShape.Pill;

    /// <summary>The word or number the badge carries.</summary>
    [Parameter]
    public string Label { get; set; } = "New";

    /// <summary>Whether an icon is placed before the label.</summary>
    [Parameter]
    public bool WithIcon { get; set; }

    private string DisplayedLabel => string.IsNullOrWhiteSpace(Label) ? "New" : Label;
}
