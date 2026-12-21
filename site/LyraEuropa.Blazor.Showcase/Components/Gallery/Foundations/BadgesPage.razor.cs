using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Foundations;

/// <summary>The Badges page: the settings of one badge, then every tone, fill, ink, icon and width.</summary>
public partial class BadgesPage
{
    private static readonly LyraTone[] AllVariants = Enum.GetValues<LyraTone>();

    private static readonly LyraFill[] AllFills = Enum.GetValues<LyraFill>();

    private static readonly LyraBadgeShape[] AllShapes = Enum.GetValues<LyraBadgeShape>();

    [Inject]
    private IStringLocalizer<FoundationsStrings> Text { get; set; } = default!;

    private LyraTone Variant { get; set; } = LyraTone.Accent;

    private LyraFill Fill { get; set; } = LyraFill.Tonal;

    private LyraBadgeShape Shape { get; set; } = LyraBadgeShape.Pill;

    private string BadgeText { get; set; } = string.Empty;

    private bool WithIcon { get; set; }

    private IReadOnlyList<LyraOption<LyraTone>> VariantOptions =>
        [.. AllVariants.Select(variant => new LyraOption<LyraTone>(variant, VariantLabel(variant)))];

    private IReadOnlyList<LyraOption<LyraFill>> FillOptions =>
        [.. AllFills.Select(fill => new LyraOption<LyraFill>(fill, FillLabel(fill)))];

    private IReadOnlyList<LyraOption<LyraBadgeShape>> ShapeOptions =>
        [.. AllShapes.Select(shape => new LyraOption<LyraBadgeShape>(shape, ShapeLabel(shape)))];

    protected override void OnInitialized() => BadgeText = Text["BadgesLabelDefault"];

    private string VariantLabel(LyraTone variant) => variant switch
    {
        LyraTone.Accent => Text["BadgesVariantAccent"],
        LyraTone.Info => Text["BadgesVariantInfo"],
        LyraTone.Success => Text["BadgesVariantSuccess"],
        LyraTone.Warning => Text["BadgesVariantWarning"],
        LyraTone.Danger => Text["BadgesVariantDanger"],
        _ => Text["BadgesVariantNeutral"]
    };

    private string ShapeLabel(LyraBadgeShape shape) => shape switch
    {
        LyraBadgeShape.Rounded => Text["BadgesShapeRounded"],
        LyraBadgeShape.Square => Text["BadgesShapeSquare"],
        _ => Text["BadgesShapePill"]
    };

    private string FillLabel(LyraFill fill) => fill switch
    {
        LyraFill.Solid => Text["BadgesFillSolid"],
        LyraFill.Outline => Text["BadgesFillOutline"],
        _ => Text["BadgesFillTonal"]
    };
}
