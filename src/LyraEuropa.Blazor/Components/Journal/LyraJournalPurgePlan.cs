namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>What a purge would delete.</summary>
/// <param name="FileCount">How many files.</param>
/// <param name="Bytes">Their total size in bytes.</param>
public sealed record LyraJournalPurgePlan(int FileCount, long Bytes);
