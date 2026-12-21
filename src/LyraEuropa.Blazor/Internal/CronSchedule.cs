namespace LyraEuropa.Blazor.Components;

/// <summary>The six fields of a cron expression, in the order they are written when the seconds are present.</summary>
internal enum CronField
{
    Second,
    Minute,
    Hour,
    DayOfMonth,
    Month,
    DayOfWeek
}

/// <summary>Why a text is not a cron expression.</summary>
internal enum CronErrorKind
{
    None,
    Empty,
    FieldCount,
    Field
}

/// <summary>The reason a text was refused: the kind, the field that holds the fault and the number of fields expected.</summary>
/// <param name="Kind">What is wrong.</param>
/// <param name="Field">The faulty field when <paramref name="Kind"/> is <see cref="CronErrorKind.Field"/>.</param>
/// <param name="ExpectedFields">The number of fields the format asks for when <paramref name="Kind"/> is <see cref="CronErrorKind.FieldCount"/>.</param>
internal readonly record struct CronError(CronErrorKind Kind, CronField Field = default, int ExpectedFields = 0);

/// <summary>
/// A parsed cron expression of five fields (minute, hour, day of the month, month, day of the week) or six
/// (the seconds first), with the next occurrences it gives in a time zone.
/// </summary>
/// <remarks>
/// Each field takes <c>*</c>, a value, a range (<c>a-b</c>), a list (<c>a,b</c>) and steps (<c>*/n</c>,
/// <c>a-b/n</c>, <c>a/n</c>); the month and the day of the week also take their three-letter English names, and 7 is
/// a Sunday. <c>?</c> stands for <c>*</c> in the two day fields. When both day fields are restricted, a day
/// matches if either does, as in the classic cron; otherwise both must match. The extensions of some
/// schedulers (<c>L</c>, <c>W</c>, <c>#</c>, macros such as <c>@daily</c>) are refused.
/// </remarks>
internal sealed class CronSchedule
{
    private const int HorizonDays = 366 * 9;

    private static readonly string[] MonthNames = ["JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"];
    private static readonly string[] WeekdayNames = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];

    private readonly bool[][] _masks = new bool[6][];
    private readonly int[][] _values = new int[6][];
    private readonly bool _daysOr;

    private CronSchedule(bool[][] masks, bool daysOr)
    {
        _daysOr = daysOr;
        for (var field = 0; field < _masks.Length; field++)
        {
            _masks[field] = masks[field];
            _values[field] = Enumerable.Range(0, masks[field].Length).Where(value => masks[field][value]).ToArray();
        }
    }

    /// <summary>The values a field matches, in ascending order.</summary>
    /// <param name="field">The field.</param>
    public IReadOnlyList<int> Values(CronField field) => _values[(int)field];

    /// <summary>Whether a field matches every one of its possible values.</summary>
    /// <param name="field">The field.</param>
    public bool IsFull(CronField field) => _values[(int)field].Length == Span(field);

    /// <summary>The number of values a field can take.</summary>
    /// <param name="field">The field.</param>
    public static int Span(CronField field) => field switch
    {
        CronField.Second or CronField.Minute => 60,
        CronField.Hour => 24,
        CronField.DayOfMonth => 31,
        CronField.Month => 12,
        _ => 7
    };

    /// <summary>The lowest value of a field.</summary>
    /// <param name="field">The field.</param>
    public static int Lowest(CronField field) => field is CronField.DayOfMonth or CronField.Month ? 1 : 0;

    /// <summary>Reads a cron expression.</summary>
    /// <param name="text">The expression: five fields, or six when <paramref name="withSeconds"/> is true.</param>
    /// <param name="withSeconds">Whether the first field is the seconds.</param>
    /// <param name="schedule">The schedule read, or null.</param>
    /// <param name="error">What is wrong when the text is refused, else <see cref="CronErrorKind.None"/>.</param>
    /// <returns>True when the text is an expression of the format.</returns>
    public static bool TryParse(string? text, bool withSeconds, out CronSchedule? schedule, out CronError error)
    {
        schedule = null;
        var parts = (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var expected = withSeconds ? 6 : 5;
        if (parts.Length == 0)
        {
            error = new CronError(CronErrorKind.Empty);
            return false;
        }

        if (parts.Length != expected)
        {
            error = new CronError(CronErrorKind.FieldCount, ExpectedFields: expected);
            return false;
        }

        var masks = new bool[6][];
        masks[(int)CronField.Second] = withSeconds ? [] : Single(60, 0);
        var offset = withSeconds ? 0 : 1;
        for (var index = withSeconds ? 0 : 1; index < 6; index++)
        {
            var field = (CronField)index;
            var mask = ParseField(parts[index - offset], field);
            if (mask is null)
            {
                error = new CronError(CronErrorKind.Field, field);
                return false;
            }

            masks[index] = mask;
        }

        error = default;
        schedule = new CronSchedule(masks, !IsStar(parts[(int)CronField.DayOfMonth - offset]) && !IsStar(parts[(int)CronField.DayOfWeek - offset]));
        return true;
    }

    /// <summary>The next occurrences after an instant, in ascending order, read in a time zone, over about nine years.</summary>
    /// <remarks>
    /// A wall-clock time that does not exist (the hour skipped when the clocks go forward) happens at the first
    /// instant after the gap; a time that exists twice (the hour repeated when they go back) happens once, at its first
    /// instant. The enumeration is lazy: take only what is needed.
    /// </remarks>
    /// <param name="after">The instant the occurrences must follow, excluded.</param>
    /// <param name="zone">The time zone the fields are read in.</param>
    public IEnumerable<DateTimeOffset> Occurrences(DateTimeOffset after, TimeZoneInfo zone)
    {
        var start = TimeZoneInfo.ConvertTime(after, zone).DateTime;
        var last = after;
        for (var offset = 0; offset < HorizonDays; offset++)
        {
            var day = start.Date.AddDays(offset);
            if (!MatchesDay(day))
            {
                continue;
            }

            foreach (var wall in TimesOf(day, offset == 0 ? start.Hour : 0))
            {
                var instant = ToInstant(wall, zone);
                if (instant > last)
                {
                    last = instant;
                    yield return instant;
                }
            }
        }
    }

    /// <summary>The instant of a wall-clock time in a zone, following the rules of <see cref="Occurrences"/> for a gap and a repeated hour.</summary>
    /// <param name="wall">The wall-clock time, of unspecified kind.</param>
    /// <param name="zone">The time zone.</param>
    internal static DateTimeOffset ToInstant(DateTime wall, TimeZoneInfo zone)
    {
        while (zone.IsInvalidTime(wall))
        {
            wall = new DateTime(wall.Year, wall.Month, wall.Day, wall.Hour, wall.Minute, 0, DateTimeKind.Unspecified).AddMinutes(1);
        }

        var offset = zone.IsAmbiguousTime(wall) ? zone.GetAmbiguousTimeOffsets(wall).Max() : zone.GetUtcOffset(wall);
        return new DateTimeOffset(wall, offset);
    }

    private bool MatchesDay(DateTime day)
    {
        if (!_masks[(int)CronField.Month][day.Month])
        {
            return false;
        }

        var ofMonth = _masks[(int)CronField.DayOfMonth][day.Day];
        var ofWeek = _masks[(int)CronField.DayOfWeek][(int)day.DayOfWeek];
        return _daysOr ? ofMonth || ofWeek : ofMonth && ofWeek;
    }

    private IEnumerable<DateTime> TimesOf(DateTime day, int fromHour)
    {
        foreach (var hour in _values[(int)CronField.Hour].Where(hour => hour >= fromHour))
        {
            foreach (var minute in _values[(int)CronField.Minute])
            {
                foreach (var second in _values[(int)CronField.Second])
                {
                    yield return new DateTime(day.Year, day.Month, day.Day, hour, minute, second, DateTimeKind.Unspecified);
                }
            }
        }
    }

    private static bool IsStar(string text) => text.StartsWith('*') || text.StartsWith('?');

    private static bool[] Single(int length, int value)
    {
        var mask = new bool[length];
        mask[value] = true;
        return mask;
    }

    /// <summary>The mask of the values a field text selects, indexed by value, or null when the text is not valid.</summary>
    private static bool[]? ParseField(string text, CronField field)
    {
        var last = field == CronField.DayOfWeek ? 7 : Lowest(field) + Span(field) - 1;
        var mask = new bool[last + 1];
        foreach (var part in text.Split(','))
        {
            if (!TryParsePart(part, field, last, mask))
            {
                return null;
            }
        }

        if (field == CronField.DayOfWeek)
        {
            // 7 is a second name for Sunday.
            mask[0] |= mask[7];
            mask = mask[..7];
        }

        return mask;
    }

    private static bool TryParsePart(string part, CronField field, int last, bool[] mask)
    {
        var halves = part.Split('/');
        var step = 1;
        if (halves.Length > 2 || (halves.Length == 2 && !TryNumber(halves[1], 1, last, out step)))
        {
            return false;
        }

        if (!TryRange(halves[0], field, last, halves.Length == 2, out var from, out var to))
        {
            return false;
        }

        for (var value = from; value <= to; value += step)
        {
            mask[value] = true;
        }

        return true;
    }

    private static bool TryRange(string text, CronField field, int last, bool hasStep, out int from, out int to)
    {
        var first = Lowest(field);
        from = first;
        to = field == CronField.DayOfWeek ? 6 : last;
        var dayField = field is CronField.DayOfMonth or CronField.DayOfWeek;
        if (text == "*" || (text == "?" && dayField && !hasStep))
        {
            return true;
        }

        var ends = text.Split('-');
        if (ends.Length > 2 || !TryValue(ends[0], field, last, out from))
        {
            return false;
        }

        if (ends.Length == 2)
        {
            return TryValue(ends[1], field, last, out to) && from <= to;
        }

        // A single value runs to the end of the field only when a step follows (5/10), else it is itself.
        to = hasStep ? last : from;
        return true;
    }

    private static bool TryValue(string text, CronField field, int last, out int value)
    {
        var names = field switch
        {
            CronField.Month => MonthNames,
            CronField.DayOfWeek => WeekdayNames,
            _ => null
        };
        var index = names is null ? -1 : Array.FindIndex(names, name => string.Equals(name, text, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            value = index + Lowest(field);
            return true;
        }

        return TryNumber(text, Lowest(field), last, out value);
    }

    private static bool TryNumber(string text, int minimum, int maximum, out int value)
    {
        value = 0;
        if (text.Length is 0 or > 2 || !text.All(char.IsAsciiDigit))
        {
            return false;
        }

        value = int.Parse(text, CultureInfo.InvariantCulture);
        return value >= minimum && value <= maximum;
    }
}
