using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>Each <see cref="OmniTone"/> with the class modifier the components write for it, written out by hand.</summary>
public static class ToneClassNames
{
    /// <summary>Every tone with its lower-case modifier, for the theories that check a tone class.</summary>
    public static TheoryData<OmniTone, string> All => new()
    {
        { OmniTone.Neutral, "neutral" },
        { OmniTone.Accent, "accent" },
        { OmniTone.Info, "info" },
        { OmniTone.Success, "success" },
        { OmniTone.Warning, "warning" },
        { OmniTone.Danger, "danger" },
    };
}
