namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>Why a journal source refused or failed, which the page puts into words.</summary>
public enum LyraJournalError
{
    /// <summary>The service did not answer, or not as expected.</summary>
    Unavailable,

    /// <summary>The user has no right to this.</summary>
    Forbidden,

    /// <summary>The source does not offer this action.</summary>
    Unsupported,

    /// <summary>What the action is about is gone.</summary>
    NotFound,

    /// <summary>The same rule already exists.</summary>
    Conflict,

    /// <summary>The service refused what was asked (a text too long, a period too wide).</summary>
    Refused
}
