namespace LyraEuropa.Blazor.Components;

/// <summary>The kinds of schedule <see cref="LyraCronEditor"/> offers; <see cref="Custom"/> is the raw expression.</summary>
internal enum CronPreset
{
    Daily,
    Weekly,
    EveryHours,
    Monthly,
    Custom
}

/// <summary>
/// The few settings behind the simple choices of <see cref="LyraCronEditor"/>, with the expression and the kind they come
/// from. It writes the expression of a kind and recognises a kind in an expression already written. The settings and the
/// expression are one value: <see cref="Read"/> takes both from a text, <see cref="Edit"/> changes both.
/// </summary>
internal sealed class CronDraft
{
    /// <summary>
    /// The gaps in hours that divide the day, the only ones a cron step keeps regular: <c>*/7</c> runs at 0, 7, 14 and
    /// 21 h, then three hours later at midnight.
    /// </summary>
    public static readonly IReadOnlyList<int> HourGaps = [1, 2, 3, 4, 6, 8, 12];

    /// <summary>
    /// The kind of the expression the settings come from: the one it was recognised as, or the one last edited;
    /// <see cref="CronPreset.Custom"/> while they come from none.
    /// </summary>
    public CronPreset Preset { get; private set; } = CronPreset.Custom;

    /// <summary>The expression the settings come from, as it was written, even one that cannot be read; null while there is none.</summary>
    public string? Expression { get; private set; }

    /// <summary>The hour of the day, 0 to 23.</summary>
    public int Hour { get; set; }

    /// <summary>The minute of the hour, 0 to 59.</summary>
    public int Minute { get; set; }

    /// <summary>The days of the week of <see cref="CronPreset.Weekly"/>, indexed from Sunday (0); Monday by default.</summary>
    public bool[] Weekdays { get; } = [false, true, false, false, false, false, false];

    /// <summary>The gap in hours of <see cref="CronPreset.EveryHours"/>, one of <see cref="HourGaps"/>.</summary>
    public int EveryHours { get; set; } = 6;

    /// <summary>The day of the month of <see cref="CronPreset.Monthly"/>, 1 to 31.</summary>
    public int DayOfMonth { get; set; } = 1;

    /// <summary>The expression of a simple kind with these settings; for <see cref="CronPreset.Custom"/> nothing can be built and the result is empty.</summary>
    /// <param name="preset">The kind to write.</param>
    /// <param name="withSeconds">Whether the expression has the seconds field, written as 0.</param>
    public string Build(CronPreset preset, bool withSeconds)
    {
        var minute = Minute.ToString(CultureInfo.InvariantCulture);
        var hour = Hour.ToString(CultureInfo.InvariantCulture);
        var body = preset switch
        {
            CronPreset.Daily => $"{minute} {hour} * * *",
            CronPreset.Weekly => $"{minute} {hour} * * {WeekdayList()}",
            CronPreset.EveryHours => $"{minute} {(EveryHours == 1 ? "*" : "*/" + EveryHours.ToString(CultureInfo.InvariantCulture))} * * *",
            CronPreset.Monthly => $"{minute} {hour} {DayOfMonth.ToString(CultureInfo.InvariantCulture)} * *",
            _ => string.Empty
        };
        return body.Length == 0 ? body : withSeconds ? "0 " + body : body;
    }

    /// <summary>Takes an expression with the settings it gives, the default ones when it cannot be read.</summary>
    /// <param name="expression">The expression, null or blank for none.</param>
    /// <param name="withSeconds">Whether the expression has the seconds field.</param>
    public static CronDraft Read(string? expression, bool withSeconds)
    {
        var draft = CronSchedule.TryParse(expression, withSeconds, out var schedule, out _) ? From(schedule!) : new CronDraft();
        draft.Expression = string.IsNullOrWhiteSpace(expression) ? null : expression;
        return draft;
    }

    /// <summary>
    /// The expression of a choice: the one the settings come from for its own kind and for <see cref="CronPreset.Custom"/>
    /// (null while there is none), else the one these settings write.
    /// </summary>
    /// <param name="preset">The choice.</param>
    /// <param name="withSeconds">Whether the expression has the seconds field.</param>
    public string? Choose(CronPreset preset, bool withSeconds) =>
        preset == CronPreset.Custom || preset == Preset ? Expression : Build(preset, withSeconds);

    /// <summary>
    /// Changes a setting of a simple kind, whose expression then replaces the one the settings came from. An edit that
    /// changes nothing leaves that one as it was written.
    /// </summary>
    /// <param name="preset">The kind whose setting is edited.</param>
    /// <param name="withSeconds">Whether the expression has the seconds field.</param>
    /// <param name="change">Changes the setting.</param>
    public void Edit(CronPreset preset, bool withSeconds, Action<CronDraft> change)
    {
        var before = Build(preset, withSeconds);
        change(this);
        var after = Build(preset, withSeconds);
        if (after != before)
        {
            Preset = preset;
            Expression = after;
        }
    }

    /// <summary>
    /// Reads the kind of a schedule, <see cref="CronPreset.Custom"/> when no simple kind describes it, and every setting
    /// one of its fields gives, so that a simple choice made next starts from the expression.
    /// </summary>
    /// <param name="schedule">The schedule to recognise.</param>
    public static CronDraft From(CronSchedule schedule)
    {
        var draft = new CronDraft();
        draft.Minute = OnlyValue(schedule, CronField.Minute) ?? draft.Minute;
        draft.Hour = OnlyValue(schedule, CronField.Hour) ?? draft.Hour;
        draft.DayOfMonth = OnlyValue(schedule, CronField.DayOfMonth) ?? draft.DayOfMonth;

        var weekdays = schedule.Values(CronField.DayOfWeek);
        if (weekdays.Count > 0 && !schedule.IsFull(CronField.DayOfWeek))
        {
            for (var index = 0; index < draft.Weekdays.Length; index++)
            {
                draft.Weekdays[index] = weekdays.Contains(index);
            }
        }

        if (RegularGap(schedule.Values(CronField.Hour)) is { } gap)
        {
            draft.EveryHours = gap;
        }

        draft.Preset = Recognise(schedule);
        return draft;
    }

    /// <summary>The value of a field that selects a single one, or null.</summary>
    private static int? OnlyValue(CronSchedule schedule, CronField field)
    {
        var values = schedule.Values(field);
        return values.Count == 1 ? values[0] : null;
    }

    private static CronPreset Recognise(CronSchedule schedule)
    {
        if (OnlyValue(schedule, CronField.Second) != 0 || !schedule.IsFull(CronField.Month) || schedule.Values(CronField.Minute).Count != 1)
        {
            return CronPreset.Custom;
        }

        var everyDay = schedule.IsFull(CronField.DayOfMonth);
        var everyWeekday = schedule.IsFull(CronField.DayOfWeek);
        if (schedule.Values(CronField.Hour).Count != 1)
        {
            return everyDay && everyWeekday && RegularGap(schedule.Values(CronField.Hour)) is not null ? CronPreset.EveryHours : CronPreset.Custom;
        }

        if (everyDay)
        {
            return everyWeekday ? CronPreset.Daily
                : schedule.Values(CronField.DayOfWeek).Count > 0 ? CronPreset.Weekly
                : CronPreset.Custom;
        }

        return everyWeekday && schedule.Values(CronField.DayOfMonth).Count == 1 ? CronPreset.Monthly : CronPreset.Custom;
    }

    /// <summary>The gap of <see cref="HourGaps"/> whose multiples are exactly these hours, or null.</summary>
    private static int? RegularGap(IReadOnlyList<int> hours)
    {
        foreach (var gap in HourGaps)
        {
            if (hours.Count == 24 / gap && hours.All(hour => hour % gap == 0))
            {
                return gap;
            }
        }

        return null;
    }

    private string WeekdayList() =>
        string.Join(',', Enumerable.Range(0, 7).Where(day => Weekdays[day]).Select(day => day.ToString(CultureInfo.InvariantCulture)));
}
