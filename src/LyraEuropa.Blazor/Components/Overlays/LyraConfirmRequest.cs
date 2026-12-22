namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A question put to the user by <see cref="LyraOverlayService.ConfirmAsync(LyraConfirmRequest)"/>.
/// The dialog follows the package's button convention: the action first, cancelling after it in the
/// neutral <see cref="LyraButtonVariant.Secondary"/>, both at the end of the footer, each with its icon.
/// </summary>
/// <param name="Title">The dialog title.</param>
/// <param name="Message">The question, shown as the dialog's content.</param>
public sealed record LyraConfirmRequest(string Title, string Message)
{
    /// <summary>The action's label. Null, the default, is the localized "Confirm".</summary>
    public string? ConfirmText { get; init; }

    /// <summary>The cancel button's label. Null, the default, is the localized "Cancel".</summary>
    public string? CancelText { get; init; }

    /// <summary>
    /// The action's variant: <see cref="LyraButtonVariant.Primary"/> by default,
    /// <see cref="LyraButtonVariant.Danger"/> for a destructive action.
    /// </summary>
    public LyraButtonVariant ConfirmVariant { get; init; } = LyraButtonVariant.Primary;

    /// <summary>
    /// Variant of the cancel button: the neutral <see cref="LyraButtonVariant.Secondary"/> by default,
    /// because cancelling is the safe way out and must not look like the dangerous choice.
    /// </summary>
    public LyraButtonVariant CancelVariant { get; init; } = LyraButtonVariant.Secondary;

    /// <summary>The action's icon; cancelling always carries <see cref="LyraIconName.Close"/>.</summary>
    public LyraIconName ConfirmIcon { get; init; } = LyraIconName.Check;

    /// <summary>
    /// The action's icon as markup (in general a <see cref="LyraIcon"/>, decorative), for a host that draws
    /// its own glyph. Takes the place of <see cref="ConfirmIcon"/> when set; null, the default, keeps it.
    /// </summary>
    public RenderFragment? ConfirmIconContent { get; init; }

    /// <summary>
    /// The dialog's intention (<see cref="LyraDialog.Intent"/>). Null, the default, derives it from
    /// <see cref="ConfirmVariant"/>: <see cref="LyraTone.Warning"/> for a
    /// <see cref="LyraButtonVariant.Danger"/> action, <see cref="LyraTone.Accent"/> otherwise.
    /// <see cref="LyraTone.Neutral"/> draws the dialog without tint or mark.
    /// </summary>
    public LyraTone? Intent { get; init; }

    /// <summary>
    /// What the user has to do before confirming, shown under <see cref="Message"/> (typing the current
    /// password, ticking a box). The content is the host's: the dialog reads nothing of it, stores nothing
    /// of it and logs nothing of it. A request with details puts the focus on the first field of the
    /// dialog when it opens (<see cref="LyraDialogInitialFocus.FirstFocusable"/>). Null, the default, shows
    /// the message alone.
    /// </summary>
    public RenderFragment? Details { get; init; }

    /// <summary>
    /// Whether the action can be chosen now, read each time the dialog draws: while it returns false the
    /// action button is disabled and the question is never answered true. Null, the default, always
    /// allows it. The dialog redraws when the host calls <see cref="Refresh"/>.
    /// </summary>
    public Func<bool>? CanConfirm { get; init; }

    /// <summary>
    /// Whether the action stays reachable while <see cref="CanConfirm"/> says no: announced as unavailable and deaf to
    /// a press instead of disabled. For a condition that changes while the focus is on the action, which a disabled
    /// button would drop on the page, out of reach of the dialog's keys.
    /// </summary>
    internal bool KeepsConfirmFocusable { get; init; }

    private Action? _refreshed;

    internal event Action? Refreshed
    {
        add => _refreshed += value;
        remove => _refreshed -= value;
    }

    /// <summary>
    /// Tells the dialog that what <see cref="Details"/> and <see cref="CanConfirm"/> read has changed: it
    /// redraws the details and the action button. Does nothing when the dialog is not open.
    /// </summary>
    public void Refresh() => _refreshed?.Invoke();

    internal bool IsConfirmAllowed => CanConfirm?.Invoke() ?? true;

    internal LyraTone EffectiveIntent => Intent
        ?? (ConfirmVariant == LyraButtonVariant.Danger ? LyraTone.Warning : LyraTone.Accent);
}
