namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// The filter of one column. A timestamp is written in UTC as <c>yyyy-MM-ddTHH:mm:ssZ</c>, a level by the name
/// of its <see cref="LyraLogLevel"/>, and the values of <see cref="LyraDataGridFilterOperator.In"/> and
/// <see cref="LyraDataGridFilterOperator.NotIn"/> are read with <see cref="LyraDataGridFilterValues"/>.
/// </summary>
/// <param name="Field">The column.</param>
/// <param name="Operator">How the column is compared.</param>
/// <param name="Value">What it is compared with.</param>
/// <param name="Logic">How the second condition joins the first.</param>
/// <param name="SecondOperator">The second condition; null when there is none.</param>
/// <param name="SecondValue">What the second condition compares with.</param>
public sealed record LyraJournalFilter(
    LyraJournalField Field,
    LyraDataGridFilterOperator Operator,
    string? Value,
    LyraDataGridLogicalOperator Logic = LyraDataGridLogicalOperator.And,
    LyraDataGridFilterOperator? SecondOperator = null,
    string? SecondValue = null);
