using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>Each <see cref="LyraTone"/> with the class modifier the components write for it, written out by hand.</summary>
public static class ToneClassNames
{
    /// <summary>Every tone with its lower-case modifier, for the theories that check a tone class.</summary>
    public static TheoryData<LyraTone, string> All => new()
    {
        { LyraTone.Neutral, "neutral" },
        { LyraTone.Accent, "accent" },
        { LyraTone.Info, "info" },
        { LyraTone.Success, "success" },
        { LyraTone.Warning, "warning" },
        { LyraTone.Danger, "danger" },
    };
}
