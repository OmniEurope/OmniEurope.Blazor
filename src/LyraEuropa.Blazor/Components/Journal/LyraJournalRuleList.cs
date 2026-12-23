namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>The exclusion rules, and what is known of their counts.</summary>
/// <param name="Rules">The rules, in the order they are listed.</param>
/// <param name="Failed">Whether the rules could not be read. The page says so instead of showing none.</param>
/// <param name="Truncated">Whether the counts cover only part of the log. The page says so.</param>
/// <param name="PreviewCount">How many lines the previewed rule matches; null without a preview.</param>
public sealed record LyraJournalRuleList(
    IReadOnlyList<LyraJournalRule> Rules,
    bool Failed = false,
    bool Truncated = false,
    int? PreviewCount = null);
