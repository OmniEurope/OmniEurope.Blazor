namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>An exclusion rule the source holds.</summary>
/// <param name="Id">What identifies the rule.</param>
/// <param name="Rule">What it says.</param>
/// <param name="MatchCount">How many lines it matches; null when unknown.</param>
public sealed record LyraJournalRule(string Id, LyraJournalRuleDraft Rule, int? MatchCount = null);
