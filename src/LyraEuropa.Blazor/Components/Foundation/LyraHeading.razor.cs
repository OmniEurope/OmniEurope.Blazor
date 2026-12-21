namespace LyraEuropa.Blazor.Components;

/// <summary>A heading of the level the document outline needs, drawn at the size of that level.</summary>
public partial class LyraHeading
{
    /// <summary>The text of the heading.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The heading level, <c>h1</c> to <c>h6</c>; <see cref="LyraHeadingLevel.H2"/> by default.</summary>
    [Parameter]
    public LyraHeadingLevel Level { get; set; } = LyraHeadingLevel.H2;

    /// <summary>The colour of the heading; <see cref="LyraTextTone.Neutral"/> by default.</summary>
    [Parameter]
    public LyraTextTone Tone { get; set; }

    /// <summary>
    /// A help text for the heading, behind a "?" after it, drawn and behaving as <see cref="LyraFormField.Help"/>:
    /// it shows on hover and on keyboard focus (the mark is in the Tab order), and is the mark's accessible
    /// description, never a part of the heading's name. The heading and the mark are then wrapped in a
    /// <c>div.lyra-heading-row</c>, which carries the heading's bottom margin. Given an
    /// <see cref="LyraComponentBase.Id"/>, the text has the id <c>{Id}-help-content</c>. Null or blank, the
    /// default, renders no mark and leaves the markup unchanged.
    /// </summary>
    [Parameter]
    public string? Help { get; set; }

    private string? HelpId => string.IsNullOrWhiteSpace(Id) ? null : $"{Id}-help";

    private string RowClass => $"lyra-heading-row lyra-heading-row--{Level.ToString().ToLowerInvariant()}";

    private string HeadingClass => Css(
        "lyra-heading",
        $"lyra-heading--{Level.ToString().ToLowerInvariant()}",
        $"lyra-text--{Tone.ToString().ToLowerInvariant()}");
}
