namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>How the category of an exclusion rule is compared with the one of a line.</summary>
public enum LyraJournalRuleMatch
{
    /// <summary>The category of the line contains the text.</summary>
    Contains,

    /// <summary>The category of the line is the text.</summary>
    Exact
}
