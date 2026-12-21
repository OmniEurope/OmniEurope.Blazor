namespace LyraEuropa.Blazor.Components;

/// <summary>
/// An editor for a cron expression, bound to a string by <c>Value</c>/<c>ValueChanged</c>/<c>ValueExpression</c>, so it
/// works in an <c>EditForm</c> like the other fields. A choice of schedule (every day, chosen weekdays, every few
/// hours, every month, or the raw expression) shows only the few settings of that choice and writes the expression;
/// below, a sentence in the interface language says what the expression means and the next five times it runs.
/// </summary>
/// <remarks>
/// <para>
/// An expression already bound is read: when it is one the simple choices write (a time of day, chosen weekdays, a
/// regular gap in hours, a day of the month), that choice is selected with its settings; any other valid expression
/// selects the raw expression and is described field by field. Selecting the raw expression, or typing in it, never
/// rewrites the bound value until the text is a valid expression of the <see cref="Format"/>: an invalid text shows its
/// error under the field and leaves the bound value as it was. A bound value that is not valid is shown in the raw
/// field with its error, and kept. A null or empty value shows the simple choices with a neutral time, says that no
/// schedule is set and stays null until a setting is changed.
/// </para>
/// <para>
/// The fields accept <c>*</c>, values, ranges, lists and steps, the English three-letter names of the months and of
/// the weekdays, and 7 for Sunday; <c>?</c>, the extensions <c>L</c>, <c>W</c> and <c>#</c>, and macros such as
/// <c>@daily</c> are not read. When both day fields are restricted a day matches if either does, as in the classic
/// cron. The next occurrences are computed in the editor, in <see cref="TimeZone"/>, from the clock of the host
/// (<see cref="TimeProvider"/>): a wall-clock time skipped when the clocks go forward happens at the first instant
/// after the gap, and one repeated when they go back happens once, at its first instant.
/// </para>
/// </remarks>
public partial class LyraCronEditor
{
    private const int OccurrenceCount = 5;

    private readonly string _generatedId = $"lyra-cron-{Guid.NewGuid():N}";
    private CronDraft _draft = new();
    private CronSchedule? _schedule;
    private CronError _error;
    private string _text = string.Empty;
    private string? _synced;
    private bool _first = true;
    private bool _syncedFormatWithSeconds;
    private int _revision;
    private string _description = string.Empty;
    private IReadOnlyList<DateTimeOffset> _next = [];

    /// <summary>
    /// Names the group. Null uses the label of an enclosing <see cref="LyraFormField"/> whose <c>For</c> is
    /// <see cref="LyraInputBase{TValue}.Id"/> (through <c>aria-labelledby</c>), else the localized "Schedule".
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Disables every field of the editor.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Shows the schedule, its meaning and its next runs without letting the expression change.</summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>The fields of the expressions read and written: five (<see cref="LyraCronFormat.Standard"/>, the default) or six with the seconds first.</summary>
    [Parameter]
    public LyraCronFormat Format { get; set; } = LyraCronFormat.Standard;

    /// <summary>
    /// The time zone the fields are read in, which is the zone of the next runs shown. UTC when null (the default).
    /// </summary>
    [Parameter]
    public TimeZoneInfo? TimeZone { get; set; }

    /// <summary>
    /// The name of the time zone written under the meaning of the schedule. The identifier of <see cref="TimeZone"/>
    /// (<c>UTC</c> by default) when null; a host that shows the zone under another name passes it here.
    /// </summary>
    [Parameter]
    public string? TimeZoneLabel { get; set; }

    private bool WithSeconds => Format == LyraCronFormat.WithSeconds;

    private TimeZoneInfo Zone => TimeZone ?? TimeZoneInfo.Utc;

    private string ZoneLabel => string.IsNullOrWhiteSpace(TimeZoneLabel) ? Zone.Id : TimeZoneLabel;

    private static CultureInfo Culture => CultureInfo.CurrentCulture;

    private string? GroupLabelledBy => string.IsNullOrWhiteSpace(Label) ? FormFieldLabelId : null;

    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Localize("CronLabel") : Label;

    private string BaseId => Id ?? _generatedId;

    private string ExpressionId => BaseId + "-expression";

    private string HintId => BaseId + "-hint";

    private string ErrorId => BaseId + "-error";

    private string NextId => BaseId + "-next";

    private string ExpressionDescribedBy => _error.Kind == CronErrorKind.None ? HintId : HintId + " " + ErrorId;

    private int? HourValue => _draft.Hour;

    private int? MinuteValue => _draft.Minute;

    private int? EveryHoursValue => _draft.EveryHours;

    private int? DayOfMonthValue => _draft.DayOfMonth;

    private string FieldNames => string.Join(", ", Enum.GetValues<CronField>()
        .Where(each => WithSeconds || each != CronField.Second)
        .Select(each => Localize(CronDescription.FieldKey(each))));

    private string? ErrorText => _error.Kind switch
    {
        CronErrorKind.Empty => Localize("CronErrorEmpty"),
        CronErrorKind.FieldCount => Localize("CronErrorFieldCount", _error.ExpectedFields),
        CronErrorKind.Field => Localize("CronErrorField", Localize(CronDescription.FieldKey(_error.Field))),
        _ => null
    };

    private IReadOnlyList<LyraOption<CronPreset>> PresetOptions =>
    [
        new(CronPreset.Daily, Localize("CronPresetDaily")),
        new(CronPreset.Weekly, Localize("CronPresetWeekly")),
        new(CronPreset.EveryHours, Localize("CronPresetHours")),
        new(CronPreset.Monthly, Localize("CronPresetMonthly")),
        new(CronPreset.Custom, Localize("CronPresetCustom"))
    ];

    /// <summary>The seven days from the first day of the week of the current culture, as indexes from Sunday.</summary>
    private static IEnumerable<int> DaysInOrder
    {
        get
        {
            var first = (int)Culture.DateTimeFormat.FirstDayOfWeek;
            return Enumerable.Range(0, 7).Select(offset => (first + offset) % 7);
        }
    }

    private static string FullDayName(int day) => Culture.DateTimeFormat.GetDayName((DayOfWeek)day);

    private static string ShortDayName(int day) => Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)day);

    private string FormatOccurrence(DateTimeOffset occurrence)
    {
        var format = Culture.DateTimeFormat;
        var time = WithSeconds ? format.LongTimePattern : format.ShortTimePattern;
        return occurrence.ToString($"ddd {format.ShortDatePattern} {time}", Culture);
    }

    /// <summary>Checks the parameters and shows a value or a format that changed from outside.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (_first || CurrentValue != _synced || _syncedFormatWithSeconds != WithSeconds)
        {
            _first = false;
            _syncedFormatWithSeconds = WithSeconds;
            Load(CurrentValue);
        }

        Refresh();
    }

    /// <summary>Takes the text as it is: the editor reads and checks the expression itself, in <see cref="SetText"/>.</summary>
    /// <param name="value">The text.</param>
    /// <param name="result">The text, empty when null.</param>
    /// <param name="validationErrorMessage">Always empty.</param>
    /// <returns>Always true.</returns>
    protected override bool TryParseValueFromString(string? value, out string result, out string validationErrorMessage)
    {
        result = value ?? string.Empty;
        validationErrorMessage = string.Empty;
        return true;
    }

    private void Load(string? value)
    {
        _synced = value;
        _text = value ?? string.Empty;
        _error = default;
        _schedule = null;
        _draft = new CronDraft();
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (CronSchedule.TryParse(value, WithSeconds, out var schedule, out _error))
        {
            _schedule = schedule;
            _draft = CronDraft.From(schedule!);
        }
        else
        {
            _draft.Preset = CronPreset.Custom;
        }
    }

    private void Refresh()
    {
        if (_schedule is null)
        {
            _description = string.Empty;
            _next = [];
            return;
        }

        var recognised = CronDraft.From(_schedule);
        _description = CronDescription.Describe(_schedule, recognised, WithSeconds, Culture, Localize);
        _next = _schedule.Occurrences(Clock.GetUtcNow(), Zone).Take(OccurrenceCount).ToList();
    }

    private bool Locked => ReadOnly || Disabled;

    private void SelectPreset(CronPreset preset)
    {
        if (Locked || preset == _draft.Preset)
        {
            return;
        }

        _draft.Preset = preset;
        if (preset == CronPreset.Custom)
        {
            // Leaving the simple choices for the raw text changes nothing in the value: it shows what it holds.
            _text = _synced ?? string.Empty;
            return;
        }

        Commit();
    }

    private void SetText(string? typed)
    {
        if (Locked)
        {
            return;
        }

        _text = typed ?? string.Empty;
        if (CronSchedule.TryParse(_text, WithSeconds, out var schedule, out _error))
        {
            _schedule = schedule;
            _synced = _text.Trim();
            CurrentValue = _synced;
        }
        else
        {
            _schedule = null;
        }

        Refresh();
    }

    private void SetHour(int? typed) => SetNumber(typed, 0, 23, value => _draft.Hour = value);

    private void SetMinute(int? typed) => SetNumber(typed, 0, 59, value => _draft.Minute = value);

    private void SetEveryHours(int? typed) => SetNumber(typed, 1, 23, value => _draft.EveryHours = value);

    private void SetDayOfMonth(int? typed) => SetNumber(typed, 1, 31, value => _draft.DayOfMonth = value);

    private void SetNumber(int? typed, int minimum, int maximum, Action<int> apply)
    {
        if (Locked)
        {
            return;
        }

        var held = Math.Clamp(typed ?? minimum, minimum, maximum);
        // An empty or out of range entry is not what the group now holds: draw the fields again so the
        // browser shows the held number.
        if (typed != held)
        {
            _revision++;
        }

        apply(held);
        Commit();
    }

    private void SetDay(int day, bool selected)
    {
        if (Locked)
        {
            return;
        }

        // At least one weekday stays chosen: an empty selection would be no schedule.
        if (!selected && _draft.Weekdays.Count(chosen => chosen) == 1)
        {
            return;
        }

        _draft.Weekdays[day] = selected;
        Commit();
    }

    private void Commit()
    {
        var expression = _draft.Build(WithSeconds);
        CronSchedule.TryParse(expression, WithSeconds, out _schedule, out _error);
        _text = expression;
        _synced = expression;
        CurrentValue = expression;
        Refresh();
    }
}
