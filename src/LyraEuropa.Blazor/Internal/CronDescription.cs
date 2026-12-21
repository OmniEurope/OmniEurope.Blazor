namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The sentence that says what a cron schedule does, in the interface language: a full sentence for the four simple
/// kinds, a field by field reading for any other expression, which says so when both day fields must match.
/// </summary>
internal static class CronDescription
{
    /// <summary>The resource key of the name of a field.</summary>
    /// <param name="field">The field.</param>
    public static string FieldKey(CronField field) => field switch
    {
        CronField.Second => "CronFieldSecond",
        CronField.Minute => "CronFieldMinute",
        CronField.Hour => "CronFieldHour",
        CronField.DayOfMonth => "CronFieldDayOfMonth",
        CronField.Month => "CronFieldMonth",
        _ => "CronFieldDayOfWeek"
    };

    /// <summary>Describes a schedule.</summary>
    /// <param name="schedule">The schedule.</param>
    /// <param name="draft">The kind recognised in it, with its settings.</param>
    /// <param name="withSeconds">Whether the seconds field is part of the format.</param>
    /// <param name="culture">The culture of the times, the day names and the month names.</param>
    /// <param name="text">Reads a localized text from its key and arguments.</param>
    public static string Describe(CronSchedule schedule, CronDraft draft, bool withSeconds, CultureInfo culture, Func<string, object[], string> text)
    {
        var time = new TimeOnly(draft.Hour, draft.Minute).ToString("t", culture);
        return draft.Preset switch
        {
            CronPreset.Daily => text("CronDescDaily", [time]),
            CronPreset.Weekly => text("CronDescWeekly", [DayNames(draft, culture), time]),
            CronPreset.EveryHours => text("CronDescHours", [draft.EveryHours, text("FormatHour", []), draft.Minute]),
            CronPreset.Monthly => text("CronDescMonthly", [draft.DayOfMonth, time]),
            _ => ByField(schedule, withSeconds, culture, text)
        };
    }

    private static string DayNames(CronDraft draft, CultureInfo culture) =>
        string.Join(", ", Enumerable.Range(0, 7).Where(day => draft.Weekdays[day]).Select(day => culture.DateTimeFormat.GetDayName((DayOfWeek)day)));

    private static string ByField(CronSchedule schedule, bool withSeconds, CultureInfo culture, Func<string, object[], string> text)
    {
        var fields = Enum.GetValues<CronField>().Where(field => withSeconds || field != CronField.Second);
        var reading = string.Join("; ", fields.Select(field => $"{text(FieldKey(field), [])}: {Values(schedule, field, culture, text)}"));
        return schedule.IsFull(CronField.DayOfMonth) || schedule.IsFull(CronField.DayOfWeek)
            ? reading
            : $"{reading}. {text("CronDescBothDays", [])}";
    }

    private static string Values(CronSchedule schedule, CronField field, CultureInfo culture, Func<string, object[], string> text) =>
        schedule.IsFull(field)
            ? text("CronAny", [])
            : string.Join(", ", Runs(schedule.Values(field)).Select(run => Run(run, field, culture)));

    /// <summary>Splits ascending values into runs of consecutive ones.</summary>
    private static List<(int First, int Last)> Runs(IReadOnlyList<int> values)
    {
        var runs = new List<(int First, int Last)>();
        foreach (var value in values)
        {
            if (runs.Count > 0 && runs[^1].Last == value - 1)
            {
                runs[^1] = (runs[^1].First, value);
            }
            else
            {
                runs.Add((value, value));
            }
        }

        return runs;
    }

    /// <summary>A run written alone, as a range when it holds three values or more, else as its one or two values.</summary>
    private static string Run((int First, int Last) run, CronField field, CultureInfo culture) => (run.Last - run.First) switch
    {
        0 => Name(run.First, field, culture),
        1 => $"{Name(run.First, field, culture)}, {Name(run.Last, field, culture)}",
        _ => $"{Name(run.First, field, culture)}-{Name(run.Last, field, culture)}"
    };

    private static string Name(int value, CronField field, CultureInfo culture) => field switch
    {
        CronField.Month => culture.DateTimeFormat.GetMonthName(value),
        CronField.DayOfWeek => culture.DateTimeFormat.GetDayName((DayOfWeek)value),
        _ => value.ToString(CultureInfo.InvariantCulture)
    };
}
