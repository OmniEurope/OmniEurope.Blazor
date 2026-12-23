namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>What a purge deleted.</summary>
/// <param name="Deleted">How many files were deleted.</param>
/// <param name="Failed">How many files could not be. The page says so.</param>
public sealed record LyraJournalPurgeResult(int Deleted, int Failed);
