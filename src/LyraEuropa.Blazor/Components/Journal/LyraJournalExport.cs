namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>The lines of a journal as a file.</summary>
/// <param name="FileName">The name the browser proposes, extension included.</param>
/// <param name="ContentType">The media type of the file, for example <c>text/csv</c>.</param>
/// <param name="Content">The readable content; the page disposes it.</param>
public sealed record LyraJournalExport(string FileName, string ContentType, Stream Content);
