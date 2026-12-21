
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Computes the cells of one sheet. Each cell is computed once and remembered, so a formula read by
/// many others costs one evaluation; a cell met again while it is still being computed is a cycle
/// and reads <see cref="LyraSpreadsheetValue.CircularError"/>. One instance serves one immutable
/// sheet: a new sheet gets a new evaluator.
/// </summary>
internal sealed class SpreadsheetEvaluator : ISpreadsheetCells
{
    private readonly IReadOnlyList<IReadOnlyList<string>> _rows;
    private readonly int _columnCount;
    private readonly Dictionary<(int Row, int Column), LyraSpreadsheetValue> _values = [];
    private readonly HashSet<(int Row, int Column)> _pending = [];
    private int _depth;

    internal SpreadsheetEvaluator(IReadOnlyList<IReadOnlyList<string>> rows, int columnCount)
    {
        _rows = rows;
        _columnCount = columnCount;
    }

    /// <summary>The current nesting of the computation in progress, kept by <see cref="SpreadsheetFormula"/>.</summary>
    int ISpreadsheetCells.Depth { get => _depth; set => _depth = value; }

    bool ISpreadsheetCells.Contains(int row, int column) => Contains(row, column);

    LyraSpreadsheetValue ISpreadsheetCells.Evaluate(int row, int column) => Evaluate(row, column);

    // Same reading as the sheet's own GetInput, for a position Evaluate has found inside the sheet: a short row or a
    // null cell is empty.
    private string InputOf(int row, int column) =>
        column < _rows[row].Count ? _rows[row][column] ?? string.Empty : string.Empty;

    internal bool Contains(int row, int column) =>
        row >= 0 && column >= 0 && row < _rows.Count && column < _columnCount;

    internal LyraSpreadsheetValue Evaluate(int row, int column)
    {
        if (!Contains(row, column))
        {
            return LyraSpreadsheetValue.Empty;
        }

        var key = (row, column);
        if (_values.TryGetValue(key, out var known))
        {
            return known;
        }

        if (!_pending.Add(key))
        {
            return LyraSpreadsheetValue.FromError(LyraSpreadsheetValue.CircularError);
        }

        var value = Read(InputOf(row, column));
        _pending.Remove(key);
        _values[key] = value;
        return value;
    }

    /// <summary>
    /// What an input reads as: nothing, a formula after <c>=</c>, forced text after an apostrophe, a
    /// number (in the current culture or with a point, a trailing <c>%</c> dividing by a hundred), or
    /// text.
    /// </summary>
    private LyraSpreadsheetValue Read(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return LyraSpreadsheetValue.Empty;
        }

        if (input[0] == '=')
        {
            return SpreadsheetFormula.Evaluate(input[1..], this);
        }

        if (input[0] == '\'')
        {
            return LyraSpreadsheetValue.FromText(input[1..]);
        }

        return SpreadsheetNumber.TryRead(input, out var number)
            ? LyraSpreadsheetValue.FromNumber(number)
            : LyraSpreadsheetValue.FromText(input);
    }
}
