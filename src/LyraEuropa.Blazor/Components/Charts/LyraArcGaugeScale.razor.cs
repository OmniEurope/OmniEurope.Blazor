namespace LyraEuropa.Blazor.Components;

/// <summary>The track of an <see cref="LyraArcGauge"/> with its bounds written under both ends; its values take these bounds.</summary>
/// <remarks>
/// A chart part: it derives from <see cref="ComponentBase"/>, not <see cref="LyraComponentBase"/>, on
/// purpose. It draws SVG inside its gauge, so it takes no <c>Id</c>, <c>Class</c> or extra attributes.
/// </remarks>
public partial class LyraArcGaugeScale
{
    /// <summary>The value at the left end of the track.</summary>
    [Parameter] public double Minimum { get; set; }

    /// <summary>The value at the right end of the track.</summary>
    [Parameter] public double Maximum { get; set; } = 100;

    /// <summary>The values drawn on the scale, <see cref="LyraArcGaugeScaleValue"/> components.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
