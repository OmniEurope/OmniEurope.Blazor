namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Orders what a grid reads from its rows, of any type, for sorting, grouping and the minimum and maximum
/// of a column: null first, two values of one type by their own order, anything else by their texts. It
/// never throws for values that have no order.
/// </summary>
internal sealed class GridObjectComparer : IComparer<object?>
{
    private readonly bool _byText;

    private GridObjectComparer(bool byText) => _byText = byText;

    internal static GridObjectComparer Instance { get; } = new(byText: false);

    private static GridObjectComparer ByText { get; } = new(byText: true);

    /// <summary>
    /// The comparer that gives all of <paramref name="values"/> one order. Values of several types are
    /// compared by their texts alone: mixing their own order with the order of their texts has cycles
    /// (9 before 10, "10" before "5", "5" before "9"), which would break a group into several pieces.
    /// </summary>
    internal static IComparer<object?> For(IEnumerable<object?> values) =>
        values.OfType<object>().Select(value => value.GetType()).Distinct().Take(2).Count() > 1 ? ByText : Instance;

    public int Compare(object? left, object? right)
    {
        if (ReferenceEquals(left, right)) return 0;
        if (left is null) return -1;
        if (right is null) return 1;
        if (!_byText && left is IComparable comparable && left.GetType() == right.GetType())
        {
            try
            {
                return comparable.CompareTo(right);
            }
            catch (ArgumentException)
            {
                // A comparable container (a tuple) of objects that have no order: their texts decide.
                return CompareTexts(left, right);
            }
        }

        return CompareTexts(left, right);
    }

    private static int CompareTexts(object left, object right) =>
        string.Compare(left.ToString(), right.ToString(), StringComparison.CurrentCulture);
}
