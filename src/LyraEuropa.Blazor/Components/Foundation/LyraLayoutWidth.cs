namespace LyraEuropa.Blazor.Components;

/// <summary>How wide the content of <see cref="LyraMain"/> may grow.</summary>
public enum LyraLayoutWidth
{
    /// <summary>The whole width of the main area. The default.</summary>
    FullWidth,

    /// <summary>Capped at 90rem (the <c>--lyra-layout-wide-width</c> token) and centred.</summary>
    Wide,

    /// <summary>Capped at 72rem (the <c>--lyra-layout-content-width</c> token) and centred, a comfortable reading width.</summary>
    Content
}
