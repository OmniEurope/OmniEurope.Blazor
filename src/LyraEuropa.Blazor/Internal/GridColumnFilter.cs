
namespace LyraEuropa.Blazor.Components;

/// <summary>Filter state held by the grid for one column: up to two conditions joined by AND or OR.</summary>
internal sealed record GridColumnFilter(
    LyraDataGridFilterOperator Operator,
    string Value,
    LyraDataGridLogicalOperator LogicalOperator,
    LyraDataGridFilterOperator SecondOperator,
    string SecondValue)
{
    internal static GridColumnFilter Empty { get; } = new(
        LyraDataGridFilterOperator.Contains,
        string.Empty,
        LyraDataGridLogicalOperator.And,
        LyraDataGridFilterOperator.Contains,
        string.Empty);

    /// <summary>An operator such as <c>IsNull</c> filters without a typed value.</summary>
    internal static bool IsValueless(LyraDataGridFilterOperator candidate) => candidate
        is LyraDataGridFilterOperator.IsNull
        or LyraDataGridFilterOperator.IsNotNull
        or LyraDataGridFilterOperator.IsEmpty
        or LyraDataGridFilterOperator.IsNotEmpty;

    internal bool HasFirst => IsValueless(Operator) || !string.IsNullOrWhiteSpace(Value);

    internal bool HasSecond => IsValueless(SecondOperator) || !string.IsNullOrWhiteSpace(SecondValue);

    internal bool IsActive => HasFirst || HasSecond;
}
