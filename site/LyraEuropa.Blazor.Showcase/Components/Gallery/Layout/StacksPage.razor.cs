using LyraEuropa.Blazor.Showcase.Examples.Layout;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Layout;

/// <summary>The Stacks page: one stack driven by its settings, then the scales, alignments, distributions, orientations, overflows and dividers.</summary>
public partial class StacksPage
{
    [Inject]
    private IStringLocalizer<LayoutStrings> Text { get; set; } = default!;

    private LyraOrientation Orientation { get; set; } = LyraOrientation.Horizontal;

    private LyraSpacing Gap { get; set; } = LyraSpacing.Medium;

    private LyraAlignment Align { get; set; } = LyraAlignment.Center;

    private LyraJustification Justify { get; set; } = LyraJustification.Start;

    private LyraStackOverflow Overflow { get; set; } = LyraStackOverflow.None;

    private double ItemCount { get; set; } = 4;

    private bool Narrow { get; set; }

    private double MaximumItems => StackItem.All.Count;

    private IReadOnlyList<LyraOption<LyraOrientation>> OrientationOptions =>
        [.. Enum.GetValues<LyraOrientation>().Select(value => new LyraOption<LyraOrientation>(value, Text[$"StacksOrientation{value}"]))];

    private IReadOnlyList<LyraOption<LyraSpacing>> GapOptions =>
        [.. Enum.GetValues<LyraSpacing>().Select(value => new LyraOption<LyraSpacing>(value, Text[$"StacksGap{value}"]))];

    private IReadOnlyList<LyraOption<LyraAlignment>> AlignOptions =>
        [.. Enum.GetValues<LyraAlignment>().Select(value => new LyraOption<LyraAlignment>(value, Text[$"StacksAlign{value}"]))];

    private IReadOnlyList<LyraOption<LyraJustification>> JustifyOptions =>
        [.. Enum.GetValues<LyraJustification>().Select(value => new LyraOption<LyraJustification>(value, Text[$"StacksJustify{value}"]))];

    private IReadOnlyList<LyraOption<LyraStackOverflow>> OverflowOptions =>
        [.. Enum.GetValues<LyraStackOverflow>().Select(value => new LyraOption<LyraStackOverflow>(value, Text[$"StacksOverflow{value}"]))];
}
