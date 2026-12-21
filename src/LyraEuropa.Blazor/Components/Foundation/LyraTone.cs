namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The colour intention of a component: <see cref="LyraBadge"/>, <see cref="LyraProgressBar"/>, the
/// intention of <see cref="LyraDialog"/> and a menu item. <see cref="LyraSeverity"/> stays the severity of
/// a message; <see cref="LyraButtonVariant"/> stays the emphasis of a button.
/// </summary>
public enum LyraTone
{
    /// <summary>No colour intention: the neutral text and surface colours. The default.</summary>
    Neutral,

    /// <summary>The accent colour of the palette.</summary>
    Accent,

    /// <summary>Information.</summary>
    Info,

    /// <summary>A success.</summary>
    Success,

    /// <summary>Something that needs attention.</summary>
    Warning,

    /// <summary>A failure, a refusal or a destructive action.</summary>
    Danger
}
