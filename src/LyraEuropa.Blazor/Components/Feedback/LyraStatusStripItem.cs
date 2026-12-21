namespace LyraEuropa.Blazor.Components;

/// <summary>One point or segment of an <see cref="LyraStatusStrip"/>.</summary>
public sealed record LyraStatusStripItem
{
    /// <summary>The host's status key, looked up in <see cref="LyraStatusStrip.Map"/> and <see cref="LyraStatusStrip.Pulsing"/>.</summary>
    public required string Status { get; init; }

    /// <summary>What the item stands for, read as its accessible name and shown as its tooltip.</summary>
    public required string Label { get; init; }

    /// <summary>Where the item leads; null leaves it a plain mark, or a button when the strip has <see cref="LyraStatusStrip.OnItemClick"/>.</summary>
    public string? Href { get; init; }
}
