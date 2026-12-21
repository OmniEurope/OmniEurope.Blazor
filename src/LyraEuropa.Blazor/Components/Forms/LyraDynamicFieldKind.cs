namespace LyraEuropa.Blazor.Components;

/// <summary>The control an <see cref="LyraDynamicField"/> is edited with.</summary>
public enum LyraDynamicFieldKind
{
    /// <summary>A line of text.</summary>
    Text,

    /// <summary>Several lines of text.</summary>
    MultilineText,

    /// <summary>A number, within <see cref="LyraDynamicField.Minimum"/> and <see cref="LyraDynamicField.Maximum"/>.</summary>
    Number,

    /// <summary>Yes or no, as a switch. A required one with no default stays unanswered until touched.</summary>
    Boolean,

    /// <summary>One of <see cref="LyraDynamicField.Options"/>.</summary>
    Choice
}
