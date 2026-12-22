namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A named value a log line carries besides its text.</summary>
/// <param name="Name">The name.</param>
/// <param name="Value">The value, as text.</param>
public sealed record LyraJournalProperty(string Name, string? Value);
