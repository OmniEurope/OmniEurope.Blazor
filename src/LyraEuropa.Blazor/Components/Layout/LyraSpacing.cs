namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A step of the spacing scale, used for the gap of an <see cref="LyraRow"/> or an <see cref="LyraStack"/>.
/// Each step reads a <c>--lyra-space-*</c> token, so its size follows the theme and the density.
/// </summary>
public enum LyraSpacing
{
    /// <summary>No space.</summary>
    None,

    /// <summary>The smallest step (<c>--lyra-space-xs</c>).</summary>
    XSmall,

    /// <summary>A small step (<c>--lyra-space-sm</c>).</summary>
    Small,

    /// <summary>The middle step (<c>--lyra-space-md</c>), the default of both containers.</summary>
    Medium,

    /// <summary>A large step (<c>--lyra-space-lg</c>).</summary>
    Large,

    /// <summary>The largest step (<c>--lyra-space-xl</c>).</summary>
    ExtraLarge
}
