namespace LyraEuropa.Blazor.Components;

/// <summary>How <see cref="LyraHtmlEditor"/> presents its value.</summary>
public enum LyraHtmlEditorMode
{
    /// <summary>The formatted document, edited in place (WYSIWYG).</summary>
    Visual,

    /// <summary>The HTML source, edited as text, with an optional sanitised preview.</summary>
    Source
}
