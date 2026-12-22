namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A log file that could not be read in full.</summary>
/// <param name="File">The name of the file.</param>
/// <param name="Failed">Whether nothing of it could be read.</param>
/// <param name="UnreadableLines">How many of its lines could not be understood.</param>
public sealed record LyraJournalIssue(string File, bool Failed, int UnreadableLines);
