using System.Globalization;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The value of one spreadsheet cell: what its input reads as, or what its formula computes to.
/// </summary>
/// <remarks>
/// The error codes are the ones spreadsheet users already know: <c>#REF!</c> for a reference outside
/// the sheet, <c>#DIV/0!</c> for a division by zero, <c>#NAME?</c> for an unknown function,
/// <c>#VALUE!</c> for text where a number is expected, <c>#NUM!</c> for a result too large to hold,
/// <c>#CIRC!</c> for a formula that depends on itself and <c>#ERROR!</c> for a formula that cannot be
/// read or that nests too deeply to compute.
/// </remarks>
public sealed record LyraSpreadsheetValue
{
    /// <summary>A reference to a cell outside the sheet.</summary>
    public const string ReferenceError = "#REF!";

    /// <summary>A division by zero, or an average of nothing.</summary>
    public const string DivisionByZeroError = "#DIV/0!";

    /// <summary>A function the sheet does not know.</summary>
    public const string NameError = "#NAME?";

    /// <summary>Text, or a range, where a single number is expected.</summary>
    public const string ValueError = "#VALUE!";

    /// <summary>A result that is not a finite number.</summary>
    public const string NumberError = "#NUM!";

    /// <summary>A formula that reaches back to its own cell.</summary>
    public const string CircularError = "#CIRC!";

    /// <summary>A formula that cannot be read, or that nests too deeply to compute.</summary>
    public const string SyntaxError = "#ERROR!";

    private LyraSpreadsheetValue(LyraSpreadsheetValueKind kind, double number, string text)
    {
        Kind = kind;
        Number = number;
        Text = text;
    }

    /// <summary>An empty cell.</summary>
    public static LyraSpreadsheetValue Empty { get; } = new(LyraSpreadsheetValueKind.Empty, 0d, string.Empty);

    /// <summary>What the cell holds: nothing, a number, text or an error.</summary>
    public LyraSpreadsheetValueKind Kind { get; }

    /// <summary>The number, when <see cref="Kind"/> is <see cref="LyraSpreadsheetValueKind.Number"/>; zero otherwise.</summary>
    public double Number { get; }

    /// <summary>The text, or the error code; empty for a number or an empty cell.</summary>
    public string Text { get; }

    /// <summary>True when <see cref="Kind"/> is <see cref="LyraSpreadsheetValueKind.Error"/>; the code is then in <see cref="Text"/>.</summary>
    public bool IsError => Kind == LyraSpreadsheetValueKind.Error;

    /// <summary>A number value, or a <see cref="NumberError"/> when <paramref name="number"/> is not finite (infinity or NaN).</summary>
    /// <param name="number">The computed or typed number.</param>
    /// <returns>The number value, or the error value.</returns>
    public static LyraSpreadsheetValue FromNumber(double number) => double.IsFinite(number)
        ? new(LyraSpreadsheetValueKind.Number, number, string.Empty)
        : FromError(NumberError);

    /// <summary>A text value; a <c>null</c> text becomes empty text.</summary>
    /// <param name="text">The text as typed.</param>
    /// <returns>The text value.</returns>
    public static LyraSpreadsheetValue FromText(string text) => new(LyraSpreadsheetValueKind.Text, 0d, text ?? string.Empty);

    /// <summary>An error value carrying <paramref name="code"/>, one of the error constants of this type.</summary>
    /// <param name="code">The error code shown in the cell.</param>
    /// <returns>The error value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is empty or white space.</exception>
    public static LyraSpreadsheetValue FromError(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return new(LyraSpreadsheetValueKind.Error, 0d, code);
    }

    /// <summary>
    /// What the cell shows: a number in the given culture, grouped by thousands and with up to ten
    /// decimals, the text as typed, or the error code; empty for an empty cell.
    /// </summary>
    /// <param name="provider">Culture of the number; the current culture when <c>null</c>.</param>
    /// <returns>The display text.</returns>
    public string ToDisplayString(IFormatProvider? provider = null) => Kind switch
    {
        LyraSpreadsheetValueKind.Number => Number.ToString("#,##0.##########", provider ?? CultureInfo.CurrentCulture),
        LyraSpreadsheetValueKind.Empty => string.Empty,
        _ => Text
    };
}
