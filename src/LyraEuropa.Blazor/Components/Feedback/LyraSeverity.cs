namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The severity of a message, shared by <see cref="LyraAlert"/>, <see cref="LyraNotification"/> and
/// <see cref="LyraOverlayService.Notify(string, LyraSeverity, string?, TimeSpan?)"/>. The member names
/// are those of the intentions of <see cref="LyraButtonVariant"/> and <see cref="LyraTone"/>.
/// </summary>
public enum LyraSeverity
{
    /// <summary>Neutral information, the default.</summary>
    Info,

    /// <summary>An operation that succeeded.</summary>
    Success,

    /// <summary>Something that needs attention without having failed.</summary>
    Warning,

    /// <summary>A failure or a refusal. A notification of this severity is announced assertively.</summary>
    Danger
}
