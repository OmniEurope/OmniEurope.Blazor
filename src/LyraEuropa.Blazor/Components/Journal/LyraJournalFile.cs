namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A log file the reader can choose.</summary>
/// <param name="Name">The name of the file, which identifies it.</param>
/// <param name="SizeBytes">Its size in bytes.</param>
/// <param name="LastModified">When it was last written.</param>
public sealed record LyraJournalFile(string Name, long SizeBytes, DateTimeOffset LastModified);
