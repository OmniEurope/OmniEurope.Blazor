namespace LyraEuropa.Blazor.Components;

/// <summary>What edits the code of <see cref="LyraCodeEditor"/>.</summary>
public enum LyraCodeEditorEngine
{
    /// <summary>
    /// Monaco, served by the host from <see cref="LyraCodeEditor.MonacoPath"/>. It needs the page policy
    /// to allow <c>style-src 'unsafe-inline'</c>; if its files cannot be loaded, the plain text area is kept.
    /// </summary>
    Monaco,

    /// <summary>A plain text area: no script beyond the package, valid under the strict policy.</summary>
    PlainText
}
