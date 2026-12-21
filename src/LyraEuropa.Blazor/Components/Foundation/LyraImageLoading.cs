namespace LyraEuropa.Blazor.Components;

/// <summary>When the browser loads an <see cref="LyraImage"/>: its <c>loading</c> attribute.</summary>
public enum LyraImageLoading
{
    /// <summary>Loads at once, wherever the image is on the page (<c>loading="eager"</c>).</summary>
    Eager,

    /// <summary>Waits until the image nears the viewport (<c>loading="lazy"</c>).</summary>
    Lazy
}
