namespace LyraEuropa.Blazor.Components;

/// <summary>
/// An element of a paragraph: an <see cref="LyraDocumentRun"/> of text or an <see cref="LyraDocumentField"/>.
/// The editor accepts these two kinds only.
/// </summary>
/// <param name="Id">The identifier of the element, unique among the runs and fields of the whole document; the change set names a change by it.</param>
public abstract record LyraDocumentInline(string Id);
