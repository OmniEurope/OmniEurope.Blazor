namespace LyraEuropa.Blazor.Components;

/// <summary>Where the change reported by <see cref="LyraPreferences.Changed"/> comes from.</summary>
public enum LyraPreferenceChangeOrigin
{
    /// <summary>A write of this circuit, through <see cref="LyraPreferences.SetAsync{T}"/> or <see cref="LyraPreferences.RemoveAsync"/>.</summary>
    Local,

    /// <summary>A later value read from the host's <see cref="ILyraPreferenceStore"/>, written on another device or another session.</summary>
    Store,

    /// <summary>Another tab of the same browser, which wrote the shared browser cache.</summary>
    OtherTab,

    /// <summary>The value of the user who just signed in, read again by <see cref="LyraPreferences.ResetUserAsync"/>; null when that user has none.</summary>
    UserChanged
}
