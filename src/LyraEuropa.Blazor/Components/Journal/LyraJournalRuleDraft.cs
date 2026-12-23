namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>An exclusion rule as it is written: the lines it matches leave the journal for the filtered tab.</summary>
/// <param name="Pattern">The text the message contains.</param>
/// <param name="Category">The category compared; null for every category.</param>
/// <param name="CategoryMatch">How the category is compared.</param>
/// <param name="Enabled">Whether the rule applies.</param>
public sealed record LyraJournalRuleDraft(
    string Pattern,
    string? Category = null,
    LyraJournalRuleMatch CategoryMatch = LyraJournalRuleMatch.Contains,
    bool Enabled = true);
