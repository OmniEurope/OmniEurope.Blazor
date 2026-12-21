namespace LyraEuropa.Blazor.Components;

/// <summary>A run of text in one of the typographic elements, with a colour and an optional truncation.</summary>
public partial class LyraText
{
    /// <summary>The text.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// The element drawn: a span by default, or a paragraph, strong, emphasis or small text; a title or a
    /// caption is a strong or small text drawn as a block, so its spacing utilities apply.
    /// </summary>
    [Parameter]
    public LyraTextElement Element { get; set; }

    /// <summary>The colour of the text; <see cref="LyraTextTone.Neutral"/> by default.</summary>
    [Parameter]
    public LyraTextTone Tone { get; set; }

    /// <summary>Keeps the text on one line, cut with an ellipsis when it does not fit.</summary>
    [Parameter]
    public bool Truncate { get; set; }

    private string TextClass => Css(
        "lyra-text",
        $"lyra-text--{Tone.ToString().ToLowerInvariant()}",
        Element is LyraTextElement.Title or LyraTextElement.Caption ? "lyra-text--block" : null,
        Truncate ? "lyra-text--truncate" : null);
}
