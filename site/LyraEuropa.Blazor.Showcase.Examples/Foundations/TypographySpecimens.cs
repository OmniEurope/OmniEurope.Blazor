using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>The names and sample sentences the typography examples share.</summary>
public static class TypographySpecimens
{
    /// <summary>The HTML tag a heading level renders, which is technical data, not interface text.</summary>
    public static string LevelTag(LyraHeadingLevel level) => $"h{(int)level}";

    /// <summary>The HTML tag a text element renders.</summary>
    public static string ElementTag(LyraTextElement element) => element switch
    {
        LyraTextElement.Paragraph => "p",
        LyraTextElement.Strong => "strong",
        LyraTextElement.Emphasis => "em",
        LyraTextElement.Small => "small",
        LyraTextElement.Title => "strong",
        LyraTextElement.Caption => "small",
        _ => "span"
    };

    /// <summary>A sentence that shows what a text element is for.</summary>
    public static string ElementSample(LyraTextElement element) => element switch
    {
        LyraTextElement.Paragraph => "Paragraph: a block of running text",
        LyraTextElement.Strong => "Strong: important text",
        LyraTextElement.Emphasis => "Emphasis: stressed text",
        LyraTextElement.Small => "Small: side comment, fine print",
        LyraTextElement.Title => "Title: a strong block above a list or a grid",
        LyraTextElement.Caption => "Caption: a small block under a title or a field",
        _ => "Span: inline text without any particular meaning"
    };

    /// <summary>The name of a tone as a person would say it.</summary>
    public static string ToneName(LyraTextTone tone) => tone switch
    {
        LyraTextTone.Muted => "Muted",
        LyraTextTone.Accent => "Accent",
        LyraTextTone.Success => "Success",
        LyraTextTone.Danger => "Danger",
        LyraTextTone.Info => "Info",
        LyraTextTone.Warning => "Warning",
        _ => "Default"
    };
}
