namespace LyraEuropa.Blazor.Components;

/// <summary>
/// How one value of a status is drawn by <see cref="LyraStatusBadge{TValue}"/>: the badge colour, its
/// label, an optional icon and an optional explanation shown on hover.
/// </summary>
/// <param name="Tone">The colour intention of the badge.</param>
/// <param name="Text">
/// The label. When the <see cref="LyraStatusMap{TValue}"/> carries a
/// <see cref="LyraStatusMap{TValue}.Localizer"/>, it is a resource key of the host, resolved at render.
/// </param>
public sealed record LyraStatus(LyraTone Tone, string Text)
{
    /// <summary>An icon drawn before the label.</summary>
    public LyraIconName? Icon { get; init; }

    /// <summary>
    /// What the status means, for the values a reader cannot guess. Resolved through the map's
    /// localizer like <see cref="Text"/>.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Painted or drawn: <see cref="LyraFill.Tonal"/> by default; an outlined badge reads as a different
    /// kind of state from the tinted ones.
    /// </summary>
    public LyraFill Fill { get; init; } = LyraFill.Tonal;
}
