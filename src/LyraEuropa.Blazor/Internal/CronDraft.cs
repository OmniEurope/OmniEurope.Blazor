namespace LyraEuropa.Blazor.Components;

/// <summary>The kinds of schedule the simple mode of <see cref="LyraCronEditor"/> builds; <see cref="Custom"/> is the raw expression.</summary>
internal enum CronPreset
{
    Daily,
    Weekly,
    EveryHours,
    Monthly,
    Custom
}

/// <summary>
/// What the simple mode of <see cref="LyraCronEditor"/> holds: the chosen kind and its few settings. It writes
/// the expression of the kind and recognises a kind in an expression already written.
/// </summary>
internal sealed class CronDraft
{
    /// <summary>The kind of schedule.</summary>
    public CronPreset Preset { get; set; } = CronPreset.Daily;

    /// <summary>The hour of the day, 0 to 23.</summary>
    public int Hour { get; set; }

    /// <summary>The minute of the hour, 0 to 59.</summary>
    public int Minute { get; set; }

    /// <summary>The days of the week of <see cref="CronPreset.Weekly"/>, indexed from Sunday (0); Monday by default.</summary>
    public bool[] Weekdays { get; } = [false, true, false, false, false, false, false];

    /// <summary>The gap in hours of <see cref="CronPreset.EveryHours"/>, 1 to 23.</summary>
    public int EveryHours { get; set; } = 6;

    /// <summary>The day of the month of <see cref="CronPreset.Monthly"/>, 1 to 31.</summary>
    public int DayOfMonth { get; set; } = 1;

    /// <summary>The expression of the chosen kind; for <see cref="CronPreset.Custom"/> nothing can be built and the result is empty.</summary>
    /// <param name="withSeconds">Whether the expression has the seconds field, written as 0.</param>
    public string Build(bool withSeconds)
    {
        var minute = Minute.ToString(CultureInfo.InvariantCulture);
        var hour = Hour.ToString(CultureInfo.InvariantCulture);
        var body = Preset switch
        {
            CronPreset.Daily => $"{minute} {hour} * * *",
            CronPreset.Weekly => $"{minute} {hour} * * {WeekdayList()}",
            CronPreset.EveryHours => $"{minute} {(EveryHours == 1 ? "*" : "*/" + EveryHours.ToString(CultureInfo.InvariantCulture))} * * *",
            CronPreset.Monthly => $"{minute} {hour} {DayOfMonth.ToString(CultureInfo.InvariantCulture)} * *",
            _ => string.Empty
        };
        return body.Length == 0 ? body : withSeconds ? "0 " + body : body;
    }

    /// <summary>Reads the kind and the settings of a schedule; a schedule no kind describes is <see cref="CronPreset.Custom"/>.</summary>
    /// <param name="schedule">The schedule to recognise.</param>
    public static CronDraft From(CronSchedule schedule)
    {
        var draft = new CronDraft();
        var minutes = schedule.Values(CronField.Minute);
        var hours = schedule.Values(CronField.Hour);
        if (minutes.Count == 1)
        {
            draft.Minute = minutes[0];
        }

        if (hours.Count == 1)
        {
            draft.Hour = hours[0];
        }

        draft.Preset = draft.Recognise(schedule);
        return draft;
    }

    private CronPreset Recognise(CronSchedule schedule)
    {
        var minutes = schedule.Values(CronField.Minute);
        var hours = schedule.Values(CronField.Hour);
        var simple = schedule.Values(CronField.Second) is [0] && schedule.IsFull(CronField.Month) && minutes.Count == 1;
        if (!simple)
        {
            return CronPreset.Custom;
        }

        var everyDay = schedule.IsFull(CronField.DayOfMonth);
        var everyWeekday = schedule.IsFull(CronField.DayOfWeek);
        if (hours.Count == 1)
        {
            return RecogniseAtTime(schedule, everyDay, everyWeekday);
        }

        return everyDay && everyWeekday && TryEveryHours(hours, out var gap) ? Adopt(CronPreset.EveryHours, gap) : CronPreset.Custom;
    }

    private CronPreset RecogniseAtTime(CronSchedule schedule, bool everyDay, bool everyWeekday)
    {
        if (everyDay && everyWeekday)
        {
            return CronPreset.Daily;
        }

        if (everyDay)
        {
            Array.Clear(Weekdays);
            foreach (var day in schedule.Values(CronField.DayOfWeek))
            {
                Weekdays[day] = true;
            }

            return CronPreset.Weekly;
        }

        var days = schedule.Values(CronField.DayOfMonth);
        if (everyWeekday && days.Count == 1)
        {
            DayOfMonth = days[0];
            return CronPreset.Monthly;
        }

        return CronPreset.Custom;
    }

    private CronPreset Adopt(CronPreset preset, int gap)
    {
        EveryHours = gap;
        return preset;
    }

    /// <summary>Whether the hours are 0, n, 2n... below 24 for some n from 1 to 23, which is what <c>*/n</c> selects.</summary>
    private static bool TryEveryHours(IReadOnlyList<int> hours, out int gap)
    {
        gap = hours[1];
        for (var index = 0; index < hours.Count; index++)
        {
            if (hours[index] != index * gap)
            {
                return false;
            }
        }

        return hours[^1] + gap >= 24;
    }

    private string WeekdayList() =>
        string.Join(',', Enumerable.Range(0, 7).Where(day => Weekdays[day]).Select(day => day.ToString(CultureInfo.InvariantCulture)));
}
