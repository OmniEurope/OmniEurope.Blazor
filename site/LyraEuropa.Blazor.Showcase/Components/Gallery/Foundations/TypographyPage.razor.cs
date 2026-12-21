using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Foundations;

/// <summary>The Typography page: the settings of a heading and of a paragraph, then every level, element and tone.</summary>
public partial class TypographyPage
{
    private static readonly LyraHeadingLevel[] AllLevels = Enum.GetValues<LyraHeadingLevel>();

    private static readonly LyraTextElement[] AllElements = Enum.GetValues<LyraTextElement>();

    private static readonly LyraTextTone[] AllTones = Enum.GetValues<LyraTextTone>();

    [Inject]
    private IStringLocalizer<FoundationsStrings> Text { get; set; } = default!;

    private string HeadingText { get; set; } = string.Empty;

    private LyraHeadingLevel Level { get; set; } = LyraHeadingLevel.H2;

    private LyraTextTone HeadingTone { get; set; } = LyraTextTone.Neutral;

    private LyraTextElement Element { get; set; } = LyraTextElement.Paragraph;

    private LyraTextTone TextTone { get; set; } = LyraTextTone.Neutral;

    private bool Truncate { get; set; }

    // The HTML tag names are technical data, not interface text.
    private IReadOnlyList<LyraOption<LyraHeadingLevel>> LevelOptions =>
        [.. AllLevels.Select(level => new LyraOption<LyraHeadingLevel>(level, $"h{(int)level}"))];

    private IReadOnlyList<LyraOption<LyraTextTone>> ToneOptions =>
        [.. AllTones.Select(tone => new LyraOption<LyraTextTone>(tone, ToneLabel(tone)))];

    private IReadOnlyList<LyraOption<LyraTextElement>> ElementOptions =>
        [.. AllElements.Select(element => new LyraOption<LyraTextElement>(element, ElementLabel(element)))];

    protected override void OnInitialized() => HeadingText = Text["TypographyHeadingDefault"];

    private string ToneLabel(LyraTextTone tone) => tone switch
    {
        LyraTextTone.Muted => Text["TypographyToneMuted"],
        LyraTextTone.Accent => Text["TypographyToneAccent"],
        LyraTextTone.Success => Text["TypographyToneSuccess"],
        LyraTextTone.Danger => Text["TypographyToneDanger"],
        LyraTextTone.Info => Text["TypographyToneInfo"],
        LyraTextTone.Warning => Text["TypographyToneWarning"],
        _ => Text["TypographyToneDefault"]
    };

    private string ElementLabel(LyraTextElement element) => element switch
    {
        LyraTextElement.Paragraph => Text["TypographyElementParagraph"],
        LyraTextElement.Strong => Text["TypographyElementStrong"],
        LyraTextElement.Emphasis => Text["TypographyElementEmphasis"],
        LyraTextElement.Small => Text["TypographyElementSmall"],
        LyraTextElement.Title => Text["TypographyElementTitle"],
        LyraTextElement.Caption => Text["TypographyElementCaption"],
        _ => Text["TypographyElementSpan"]
    };
}
