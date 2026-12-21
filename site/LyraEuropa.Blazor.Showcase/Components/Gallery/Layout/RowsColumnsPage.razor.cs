using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Layout;

/// <summary>The Rows and columns page: a row of twelve units driven by its settings, then the common splits, the scales and the breakpoints.</summary>
public partial class RowsColumnsPage
{
    [Inject]
    private IStringLocalizer<LayoutStrings> Text { get; set; } = default!;

    private LyraSpacing Gap { get; set; } = LyraSpacing.Medium;

    private LyraAlignment Align { get; set; } = LyraAlignment.Stretch;

    private LyraJustification Justify { get; set; } = LyraJustification.Start;

    private bool Wrap { get; set; } = true;

    private double ColumnCount { get; set; } = 3;

    private double Span { get; set; } = 4;

    private bool Responsive { get; set; }

    private double SmallSpan { get; set; } = 6;

    private double MediumSpan { get; set; } = 4;

    private double LargeSpan { get; set; } = 3;

    private IReadOnlyList<LyraOption<LyraSpacing>> GapOptions =>
        [.. Enum.GetValues<LyraSpacing>().Select(value => new LyraOption<LyraSpacing>(value, Text[$"RowsColumnsGap{value}"]))];

    private IReadOnlyList<LyraOption<LyraAlignment>> AlignOptions =>
        [.. Enum.GetValues<LyraAlignment>().Select(value => new LyraOption<LyraAlignment>(value, Text[$"RowsColumnsAlign{value}"]))];

    private IReadOnlyList<LyraOption<LyraJustification>> JustifyOptions =>
        [.. Enum.GetValues<LyraJustification>().Select(value => new LyraOption<LyraJustification>(value, Text[$"RowsColumnsJustify{value}"]))];
}
