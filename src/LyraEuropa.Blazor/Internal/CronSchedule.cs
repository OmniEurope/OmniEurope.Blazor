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

/// <summary>Why a text gives no schedule.</summary>
internal enum CronErrorKind
{
    None,
    Empty,
    FieldCount,
    Field,

    /// <summary>Not wrong for every scheduler, but not read here: <c>L</c>, <c>W</c>, <c>#</c> or a macro.</summary>
    Unsupported
}

/// <summary>The reason a text was refused: the kind, the field that holds the fault and the number of fields expected.</summary>
/// <param name="kind">What is wrong.</param>
/// <param name="field">The faulty field when <paramref name="kind"/> is <see cref="CronErrorKind.Field"/>.</param>
/// <param name="expectedFields">The number of fields the format asks for when <paramref name="kind"/> is <see cref="CronErrorKind.FieldCount"/>.</param>
internal readonly struct CronError(CronErrorKind kind, CronField field = default, int expectedFields = 0)
{
    public CronErrorKind Kind { get; } = kind;
    public CronField Field { get; } = field;
    public int ExpectedFields { get; } = expectedFields;
}

/// <summary>
/// A parsed cron expression of five fields (minute, hour, day of the month, month, day of the week) or six
/// (the seconds first), with the next occurrences it gives in a time zone.
/// </summary>
/// <remarks>
/// The syntax and the instants are those of Cronos, the scheduler the expressions are written for. Each field takes
/// <c>*</c> (or <c>?</c>, its synonym) alone or with a step (<c>*/n</c>), or a list of values, ranges (<c>a-b</c>) and
/// steps (<c>a-b/n</c>, <c>a/n</c>); a range whose end is before its start wraps (<c>22-2</c>). The month and the day of
/// the week also take their three-letter English names, and 7 is a Sunday. Fields are separated by spaces or tabs.
/// A day matches when both day fields match it: <c>0 0 13 * 5</c> is Friday the 13th. The well-formed extensions
/// <c>L</c>, <c>W</c> and <c>#</c> of the day fields and the macros such as <c>@daily</c> are recognised but not
/// read (<see cref="CronErrorKind.Unsupported"/>); the <c>H</c> jitter, which Cronos refuses without a seed, is an error.
/// </remarks>
internal sealed class CronSchedule
{
    private const int HorizonDays = 366 * 9;

    private static readonly string[] MonthNames = ["JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"];
    private static readonly string[] WeekdayNames = ["SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"];
    private static readonly string[] Macros = ["@every_second", "@every_minute", "@hourly", "@daily", "@midnight", "@weekly", "@monthly", "@yearly", "@annually"];

    private readonly bool[][] _masks = new bool[6][];
    private readonly int[][] _values = new int[6][];
    private readonly bool _interval;

    private CronSchedule(bool[][] masks, bool interval)
    {
        _interval = interval;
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
        var parts = (text ?? string.Empty).Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        var expected = withSeconds ? 6 : 5;
        if (parts.Length == 0)
        {
            error = new CronError(CronErrorKind.Empty);
            return false;
        }

        if (parts.Length == 1 && Macros.Contains(parts[0], StringComparer.OrdinalIgnoreCase))
        {
            error = new CronError(CronErrorKind.Unsupported);
            return false;
        }

        if (parts.Length != expected)
        {
            error = new CronError(CronErrorKind.FieldCount, expectedFields: expected);
            return false;
        }

        var masks = new bool[6][];
        masks[(int)CronField.Second] = withSeconds ? [] : Single(60, 0);
        var offset = withSeconds ? 0 : 1;
        var unsupported = false;
        for (var index = withSeconds ? 0 : 1; index < 6; index++)
        {
            var field = (CronField)index;
            if (IsDayExtension(parts[index - offset], field))
            {
                unsupported = true;
                continue;
            }

            var mask = ParseField(parts[index - offset], field);
            if (mask is null)
            {
                error = new CronError(CronErrorKind.Field, field);
                return false;
            }

            masks[index] = mask;
        }

        if (unsupported)
        {
            error = new CronError(CronErrorKind.Unsupported);
            return false;
        }

        error = default;
        // A star, a range or a step in the time fields makes an interval, which also runs in the repeated hour.
        schedule = new CronSchedule(masks, parts[..((int)CronField.Hour - offset + 1)].Any(part => part.AsSpan().ContainsAny("*?-/")));
        return true;
    }

    /// <summary>The next occurrences after an instant, in ascending order, read in a time zone, over about nine years.</summary>
    /// <remarks>
    /// As in Cronos: a wall-clock time that does not exist (the hour skipped when the clocks go forward) happens at
    /// the first instant after the gap. In the hour repeated when they go back, fixed times (<c>30 2 * * *</c>) happen
    /// once, at their first instant, and intervals (a star, a range or a step in the seconds, the minutes or the hours,
    /// as in <c>30 * * * *</c>) happen in both. The enumeration is lazy: take only what is needed.
    /// </remarks>
    /// <param name="after">The instant the occurrences must follow, excluded.</param>
    /// <param name="zone">The time zone the fields are read in.</param>
    public IEnumerable<DateTimeOffset> Occurrences(DateTimeOffset after, TimeZoneInfo zone)
    {
        var last = after;
        // The second instants of the times met in a repeated hour, given once the first pass over that hour is done.
        var repeated = new Queue<DateTimeOffset>();
        foreach (var wall in WallTimes(after, zone))
        {
            var instant = ToInstant(wall, zone);
            while (repeated.TryPeek(out var second) && second < instant)
            {
                last = repeated.Dequeue();
                yield return last;
            }

            if (_interval && zone.IsAmbiguousTime(wall))
            {
                var again = new DateTimeOffset(wall, zone.GetAmbiguousTimeOffsets(wall).Min());
                if (again > after)
                {
                    repeated.Enqueue(again);
                }
            }

            if (instant > last)
            {
                last = instant;
                yield return instant;
            }
        }

        while (repeated.TryDequeue(out var second))
        {
            yield return second;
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

    /// <summary>The matching wall-clock times in ascending order, from the hour of an instant to the end of the horizon.</summary>
    private IEnumerable<DateTime> WallTimes(DateTimeOffset after, TimeZoneInfo zone)
    {
        var start = TimeZoneInfo.ConvertTime(after, zone).DateTime;
        // Inside a repeated period, the times already passed once may still have their second instant to come.
        var firstHour = zone.IsAmbiguousTime(start) ? 0 : start.Hour;
        for (var offset = 0; offset < HorizonDays; offset++)
        {
            var day = start.Date.AddDays(offset);
            if (!MatchesDay(day))
            {
                continue;
            }

            foreach (var wall in TimesOf(day, offset == 0 ? firstHour : 0))
            {
                yield return wall;
            }
        }
    }

    private bool MatchesDay(DateTime day) =>
        _masks[(int)CronField.Month][day.Month]
        && _masks[(int)CronField.DayOfMonth][day.Day]
        && _masks[(int)CronField.DayOfWeek][(int)day.DayOfWeek];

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

    /// <summary>
    /// Whether a day field is a well-formed extension: <c>L</c>, <c>L-3</c>, <c>LW</c>, <c>L-3W</c> or <c>15W</c> for the
    /// day of the month, <c>5L</c> or <c>5#2</c> for the day of the week.
    /// </summary>
    private static bool IsDayExtension(string text, CronField field)
    {
        var upper = text.ToUpperInvariant();
        if (field == CronField.DayOfMonth)
        {
            var day = upper.EndsWith('W') ? upper[..^1] : upper;
            return day == "L"
                || (day.StartsWith("L-", StringComparison.Ordinal) && TryNumber(day[2..], 0, 30, out _))
                || (day.Length < upper.Length && TryNumber(day, 1, 31, out _));
        }

        var halves = upper.Split('#');
        return field == CronField.DayOfWeek
            && (halves.Length == 2
                ? TryValue(halves[0], field, 7, out _) && TryNumber(halves[1], 1, 5, out _)
                : upper.EndsWith('L') && TryValue(upper[..^1], field, 7, out _));
    }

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
        var parts = text.Split(',');
        foreach (var part in parts)
        {
            // A star is a whole field, never an item of a list.
            if ((parts.Length > 1 && part.AsSpan().ContainsAny('*', '?')) || !TryParsePart(part, field, last, mask))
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

        // A range written backwards wraps past the end of the field. The week wraps at Saturday: its 0 and its 7 are one day.
        var wraps = to < from;
        var length = Span(field);
        // Cronos leaves out the Sunday of a backward range that starts at 7 with a step (7-2/2 is Tuesday alone).
        var first = wraps && step > 1 && field == CronField.DayOfWeek && from == 7 ? from + step : from;
        for (var value = first; value <= (wraps ? to + length : to); value += step)
        {
            mask[wraps && value - Lowest(field) >= length ? value - length : value] = true;
        }

        return true;
    }

    private static bool TryRange(string text, CronField field, int last, bool hasStep, out int from, out int to)
    {
        var first = Lowest(field);
        from = first;
        to = field == CronField.DayOfWeek ? 6 : last;
        if (text is "*" or "?")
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
            return TryValue(ends[1], field, last, out to);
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
