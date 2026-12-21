namespace LyraEuropa.Blazor.Components;

/// <summary>Which panel an <see cref="LyraHtmlEditor"/> shows under its toolbar besides the link field.</summary>
internal enum HtmlEditorPanel
{
    /// <summary>No panel.</summary>
    None,

    /// <summary>The special characters of <see cref="LyraHtmlEditorAction.InsertSpecialCharacter"/>.</summary>
    Characters,

    /// <summary>The table file of <see cref="LyraHtmlEditorAction.ImportTable"/>.</summary>
    Table
}
