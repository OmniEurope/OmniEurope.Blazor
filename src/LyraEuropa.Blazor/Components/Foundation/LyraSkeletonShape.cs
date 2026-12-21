namespace LyraEuropa.Blazor.Components;

/// <summary>The outline an <see cref="LyraSkeleton"/> placeholder takes.</summary>
public enum LyraSkeletonShape
{
    /// <summary>Lines of text; the only shape that honours <see cref="LyraSkeleton.LineCount"/>. The default.</summary>
    Text,

    /// <summary>A single block, about two controls tall.</summary>
    Rectangle,

    /// <summary>A single disc.</summary>
    Circle
}
