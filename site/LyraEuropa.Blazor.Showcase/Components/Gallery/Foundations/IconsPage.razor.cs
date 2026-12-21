using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Foundations;

/// <summary>The Icons page: one icon with its size and accessible label, the glyph path and the whole set.</summary>
public partial class IconsPage
{
    private static readonly LyraControlSize[] AllSizes = Enum.GetValues<LyraControlSize>();

    // The enumeration names are the data shown, not interface text.
    private static readonly IReadOnlyList<LyraOption<LyraIconName>> IconOptions =
        [.. Enum.GetValues<LyraIconName>().Select(name => new LyraOption<LyraIconName>(name, name.ToString()))];

    [Inject]
    private IStringLocalizer<FoundationsStrings> Text { get; set; } = default!;

    private LyraControlSize Size { get; set; } = LyraControlSize.Large;

    private LyraIconName SelectedIcon { get; set; } = LyraIconName.Star;

    private string LabelText { get; set; } = string.Empty;

    private IReadOnlyList<LyraOption<LyraControlSize>> SizeOptions =>
        [.. AllSizes.Select(size => new LyraOption<LyraControlSize>(size, SizeLabel(size)))];

    protected override void OnInitialized() => LabelText = Text["IconsLabelDefault"];

    private string SizeLabel(LyraControlSize size) => size switch
    {
        LyraControlSize.Small => Text["IconsSizeSmall"],
        LyraControlSize.Medium => Text["IconsSizeMedium"],
        _ => Text["IconsSizeLarge"]
    };
}
