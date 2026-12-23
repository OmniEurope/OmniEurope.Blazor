namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>A refusal or a failure of a journal source, told to the reader in words by the page.</summary>
/// <param name="error">Why the source refused or failed.</param>
/// <param name="message">A technical text for the logs; never shown. Null for the name of the error.</param>
/// <param name="innerException">The cause; null when there is none.</param>
public sealed class LyraJournalException(LyraJournalError error, string? message = null, Exception? innerException = null)
    : Exception(message ?? $"The journal source answered {error}.", innerException)
{
    /// <summary>Why the source refused or failed.</summary>
    public LyraJournalError Error { get; } = error;
}
