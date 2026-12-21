using System.Globalization;

namespace LyraEuropa.Blazor.Components;

/// <summary>A labelled stretch of the time header, in pixels from the chart's left edge.</summary>
internal sealed class GanttHeaderCell(double x, double width, string label)
{
    public double X { get; } = x;
    public double Width { get; } = width;
    public string Label { get; } = label;
}

/// <summary>One row of the chart: a group heading or a task.</summary>
internal sealed class GanttRow(double top, string label, LyraGanttTask? task, GanttBar? bar, bool isGroup)
{
    public double Top { get; } = top;
    public string Label { get; } = label;
    public LyraGanttTask? Task { get; } = task;
    public GanttBar? Bar { get; } = bar;
    public bool IsGroup { get; } = isGroup;
}

/// <summary>Where a task's bar, or a group's summary bar, is drawn.</summary>
internal sealed class GanttBar(double x, double y, double width, double height, double progressWidth, bool labelInside)
{
    public double X { get; } = x;
    public double Y { get; } = y;
    public double Width { get; } = width;
    public double Height { get; } = height;
    public double ProgressWidth { get; } = progressWidth;
    public bool LabelInside { get; } = labelInside;
}

/// <summary>
/// Everything an <see cref="LyraGantt"/> draws, in pixels: the rows, the two header tiers, the
/// week-end columns, the today line and the dependency arrows. Pure, so every placement rule is tested
/// without a render. Pixels rather than percentages because an arrow's path cannot mix the two, and
/// because a zoom is a width per day: the chart grows and its container scrolls.
/// </summary>
internal sealed class GanttLayout
{
    internal const double RowHeight = 36;
    internal const double HeaderHeight = 44;
    internal const double TierHeight = HeaderHeight / 2;
    internal const double BarHeight = 20;
    internal const double SummaryHeight = 8;

    /// <summary>Approximate width of one character of a 12px label, to tell whether it fits in its bar.</summary>
    private const double CharacterWidth = 7;

    private const double LabelPadding = 6;

    /// <summary>Width of one day in pixels, per zoom.</summary>
    internal static double DayWidth(LyraCalendarView scale) => scale switch
    {
        LyraCalendarView.Day => 32,
        LyraCalendarView.Week => 14,
        _ => 4
    };

    private GanttLayout(LyraCalendarView scale, DateOnly start, DateOnly end)
    {
        Scale = scale;
        RangeStart = start;
        RangeEnd = end;
        PixelsPerDay = DayWidth(scale);
    }

    internal LyraCalendarView Scale { get; }

    /// <summary>First day drawn.</summary>
    internal DateOnly RangeStart { get; }

    /// <summary>Day after the last day drawn.</summary>
    internal DateOnly RangeEnd { get; }

    internal double PixelsPerDay { get; }

    internal double Width => (RangeEnd.DayNumber - RangeStart.DayNumber) * PixelsPerDay;

    internal double Height => HeaderHeight + (Rows.Count * RowHeight);

    internal List<GanttRow> Rows { get; } = [];

    internal List<GanttHeaderCell> TopTier { get; } = [];

    internal List<GanttHeaderCell> BottomTier { get; } = [];

    /// <summary>Left edges of the Saturday and Sunday columns, shaded at the day zoom only.</summary>
    internal List<double> WeekEnds { get; } = [];

    /// <summary>The middle of today's column, or null when today falls outside the chart.</summary>
    internal double? TodayX { get; private set; }

    internal List<string> Dependencies { get; } = [];

    /// <summary>Distance of a day's left edge from the chart's left edge.</summary>
    internal double X(DateOnly day) => (day.DayNumber - RangeStart.DayNumber) * PixelsPerDay;

    // The right edge of a day, saturated at the end of the axis: the axis stops at the last day of the calendar,
    // so a day after it does not exist and a bar on that very day ends where the chart does.
    private double XAfter(DateOnly day) => (Math.Min(day.DayNumber + 1, RangeEnd.DayNumber) - RangeStart.DayNumber) * PixelsPerDay;

    /// <summary>Most days between the first and the last day of the tasks: a century. Beyond, a chart is not a chart.</summary>
    internal const int MaximumSpanDays = 36_500;

    /// <summary>
    /// Refuses what no chart can draw, with a message that names the problem: two tasks sharing an identifier
    /// (the identifier is how <c>Value</c> and <c>DependsOn</c> name a task) and a span so wide that its header alone would be millions
    /// of cells (a placeholder date such as 0001-01-01 next to real ones).
    /// </summary>
    private static void Validate(IReadOnlyList<LyraGanttTask> tasks, DateOnly first, DateOnly last)
    {
        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var task in tasks)
        {
            if (!identifiers.Add(task.Id))
            {
                throw new ArgumentException(
                    $"Two tasks share the id '{task.Id}': the id names a task for Value and DependsOn, so each id must be unique.",
                    nameof(tasks));
            }
        }

        if (tasks.Count == 0)
        {
            return;
        }

        var span = last.DayNumber - first.DayNumber;
        if (span > MaximumSpanDays)
        {
            throw new ArgumentException(
                $"The tasks span {span} days ({first:yyyy-MM-dd} to {last:yyyy-MM-dd}); a chart draws at most {MaximumSpanDays} days. A placeholder date (0001-01-01 for \"unknown\") is the usual cause.",
                nameof(tasks));
        }
    }

    internal static GanttLayout Build(IReadOnlyList<LyraGanttTask> tasks, LyraCalendarView scale, bool grouped, DateOnly today, CultureInfo culture, Func<int, string> weekLabel)
    {
        var (first, last) = tasks.Count == 0
            ? (today, today)
            : (tasks.Min(task => Earliest(task)), tasks.Max(task => Latest(task)));
        Validate(tasks, first, last);
        var (start, end) = Range(first, last, scale);
        var layout = new GanttLayout(scale, start, end);
        layout.PlaceRows(tasks, grouped);
        layout.PlaceHeader(culture, weekLabel);
        layout.PlaceDependencies();
        if (today >= start && today < end)
        {
            layout.TodayX = layout.X(today) + (layout.PixelsPerDay / 2);
        }

        return layout;
    }

    /// <summary>
    /// The days drawn: the tasks' span with a margin, and whole weeks or whole months at those zooms
    /// so the header never starts on a cut column. The margins stop at the first and the last day of the
    /// calendar instead of overflowing it, as the pickers do.
    /// </summary>
    internal static (DateOnly Start, DateOnly End) Range(DateOnly first, DateOnly last, LyraCalendarView scale)
    {
        switch (scale)
        {
            case LyraCalendarView.Day:
                return (PickerCalendar.AddDays(first, -2), PickerCalendar.AddDays(last, 3));
            case LyraCalendarView.Week:
                var monday = PickerCalendar.AddDays(first, -(((int)first.DayOfWeek + 6) % 7));
                var nextMonday = PickerCalendar.AddDays(last, 7 - (((int)last.DayOfWeek + 6) % 7));
                return (PickerCalendar.AddDays(monday, -7), PickerCalendar.AddDays(nextMonday, 7));
            default:
                var month = new DateOnly(first.Year, first.Month, 1);
                var after = PickerCalendar.AddMonths(new DateOnly(last.Year, last.Month, 1), 1);
                return (month, after);
        }
    }

    private static DateOnly Earliest(LyraGanttTask task) => task.End < task.Start ? task.End : task.Start;

    private static DateOnly Latest(LyraGanttTask task) => task.End < task.Start ? task.Start : task.End;

    private void PlaceRows(IReadOnlyList<LyraGanttTask> tasks, bool grouped)
    {
        if (!grouped || tasks.All(task => task.Group is null))
        {
            foreach (var task in tasks)
            {
                AddTask(task);
            }

            return;
        }

        foreach (var task in tasks.Where(task => task.Group is null))
        {
            AddTask(task);
        }

        foreach (var group in tasks.Where(task => task.Group is not null).GroupBy(task => task.Group!, StringComparer.Ordinal))
        {
            var members = group.ToArray();
            var x = X(members.Min(Earliest));
            var width = XAfter(members.Max(Latest)) - x;
            var top = HeaderHeight + (Rows.Count * RowHeight);
            var bar = new GanttBar(x, top + ((RowHeight - SummaryHeight) / 2), width, SummaryHeight, 0, false);
            Rows.Add(new GanttRow(top, group.Key, null, bar, true));
            foreach (var task in members)
            {
                AddTask(task);
            }
        }
    }

    private void AddTask(LyraGanttTask task)
    {
        var top = HeaderHeight + (Rows.Count * RowHeight);
        var x = X(Earliest(task));
        var width = XAfter(Latest(task)) - x;
        var progress = double.IsFinite(task.Progress) ? Math.Clamp(task.Progress, 0, 1) : 0;
        var fits = (task.Title.Length * CharacterWidth) + (LabelPadding * 2) <= width;
        Rows.Add(new GanttRow(top, task.Title, task, new GanttBar(x, top + ((RowHeight - BarHeight) / 2), width, BarHeight, width * progress, fits), false));
    }

    private void PlaceHeader(CultureInfo culture, Func<int, string> weekLabel)
    {
        if (Scale == LyraCalendarView.Month)
        {
            AddSpans(TopTier, day => new DateOnly(day.Year, 1, 1), day => PickerCalendar.AddMonths(day, 12), day => day.Year.ToString(culture));
            AddSpans(BottomTier, day => new DateOnly(day.Year, day.Month, 1), day => PickerCalendar.AddMonths(day, 1), day => day.ToString("MMM", culture));
            return;
        }

        AddSpans(TopTier, day => new DateOnly(day.Year, day.Month, 1), day => PickerCalendar.AddMonths(day, 1), day => day.ToString("MMMM yyyy", culture));
        if (Scale == LyraCalendarView.Week)
        {
            AddSpans(
                BottomTier,
                day => PickerCalendar.AddDays(day, -(((int)day.DayOfWeek + 6) % 7)),
                day => PickerCalendar.AddDays(day, 7),
                day => weekLabel(ISOWeek.GetWeekOfYear(day.ToDateTime(TimeOnly.MinValue))));
            return;
        }

        for (var day = RangeStart; day < RangeEnd; day = PickerCalendar.AddDays(day, 1))
        {
            BottomTier.Add(new GanttHeaderCell(X(day), PixelsPerDay, day.Day.ToString(culture)));
            if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            {
                WeekEnds.Add(X(day));
            }
        }
    }

    /// <summary>Cuts the range into periods, the first and last clipped to the chart's edges.</summary>
    private void AddSpans(List<GanttHeaderCell> tier, Func<DateOnly, DateOnly> periodStart, Func<DateOnly, DateOnly> next, Func<DateOnly, string> label)
    {
        for (var period = periodStart(RangeStart); period < RangeEnd; period = next(period))
        {
            var from = period < RangeStart ? RangeStart : period;
            var to = next(period) > RangeEnd ? RangeEnd : next(period);
            tier.Add(new GanttHeaderCell(X(from), X(to) - X(from), label(period)));
        }
    }

    /// <summary>
    /// A finish-to-start arrow from the end of each prerequisite to the start of the task that waits
    /// for it: right, down to the task's row, right again; when the task starts too soon after, the
    /// arrow steps back along the gap between the two rows before coming in from the left.
    /// </summary>
    private void PlaceDependencies()
    {
        var rows = Rows.Where(row => row.Task is not null).ToDictionary(row => row.Task!.Id, StringComparer.Ordinal);
        foreach (var row in Rows.Where(row => row.Task is not null))
        {
            foreach (var id in row.Task!.DependsOn.Distinct(StringComparer.Ordinal))
            {
                if (!rows.TryGetValue(id, out var before) || ReferenceEquals(before, row))
                {
                    continue;
                }

                var x1 = before.Bar!.X + before.Bar.Width;
                var y1 = before.Top + (RowHeight / 2);
                var x2 = row.Bar!.X;
                var y2 = row.Top + (RowHeight / 2);
                var bend = x1 + 8;
                Dependencies.Add(x2 - x1 >= 16
                    ? $"M {N(x1)} {N(y1)} H {N(bend)} V {N(y2)} H {N(x2)}"
                    : $"M {N(x1)} {N(y1)} H {N(bend)} V {N(y2 > y1 ? row.Top : row.Top + RowHeight)} H {N(x2 - 8)} V {N(y2)} H {N(x2)}");
            }
        }
    }

    internal static string N(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
