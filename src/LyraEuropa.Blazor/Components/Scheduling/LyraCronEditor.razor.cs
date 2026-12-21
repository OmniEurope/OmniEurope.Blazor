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
/// gap in hours that divides the day, a day of the month), that choice is selected with its settings; any other
/// expression selects the raw expression and is described field by field. A simple choice writes its expression as
/// soon as it is picked, and until a setting is edited the expression it replaced is kept: picking the raw
/// expression, or the choice that expression came from, puts it back as it was, so moving through the choices with
/// the arrow keys loses nothing. A null or empty value selects no choice, says that no schedule is set and stays as
/// it is until a choice is picked.
/// </para>
/// <para>
/// Typing in the raw expression rewrites the bound value only when the text is a valid expression of the
/// <see cref="Format"/>. Until then the error is shown under the field, the bound value stays as it was, and the
/// <see cref="EditContext"/> of the form holds the error, so the form does not submit the former value in place of the
/// text shown. A bound value that is not valid is shown in the raw field with its error, and kept.
/// </para>
/// <para>
/// What the editor shows is what the host holds. While <c>ValueChanged</c> runs (a host that saves before it assigns, or
/// that assigns at once and goes back when its save fails), the editor keeps what the reader chose or typed, whatever
/// value the host renders meanwhile, one from elsewhere included; only another <see cref="Format"/> shows the value of the
/// host at once. Once the last call has ended, the editor shows the last value the host passed: the one raised, the one
/// the host wrote instead, or, when the host refused it or its handler failed, the former one. A host that has not
/// rendered since the choice has refused nothing: its next render tells, or the failure of its handler. An exception of
/// the handler goes to the enclosing error boundary. While a save is in progress, a host that assigns the value only at
/// the end still holds the former one, and a form submitted then submits that one: the host disables submission until then.
/// </para>
/// <para>
/// A host whose handler is asynchronous returns its task. With one it does not return (<c>async void</c>), the call ends
/// at once: the former value comes back as after a refusal, and the value assigned later is shown like one from
/// elsewhere, so an expression that a simple choice writes selects that choice and the raw field goes away.
/// </para>
/// <para>
/// A typed text that is not the bound value stays, and holds the form, whatever value the host passes; a simple choice
/// picked next starts from that value, or, while a save is in progress, from the expression being saved. A locked editor
/// (<see cref="Disabled"/> or <see cref="ReadOnly"/>), where nobody can
/// finish the text, shows the value in its place, or the expression being saved; another <see cref="Format"/> replaces the
/// text too. To show the value in place of the text without either, the host marks the field as unmodified in the <see cref="EditContext"/>
/// (<see cref="EditContext.MarkAsUnmodified()"/>) and renders, or gives the editor another <c>@key</c>. A mark set while
/// <c>ValueChanged</c> runs does not do it, since a handler that has saved sets the same one: when the last call ends with
/// such a text, the editor marks its field as modified again, and a mark set from then on is followed.
/// </para>
/// <para>
/// The syntax and the runs are those of the Cronos library, not of a Linux crontab: <c>*</c> and <c>?</c>, values,
/// ranges (<c>22-2</c> wraps), lists and steps, the English three-letter names of the months and of the weekdays, and 7
/// for Sunday. When both day fields are restricted a day must match both, where a crontab runs when either one does:
/// <c>0 0 13 * 5</c> is Friday the 13th here, every 13th and every Friday there. The extensions <c>L</c>, <c>W</c> and
/// <c>#</c> and macros such as <c>@daily</c> are not read: the editor says that it has no preview for them, keeps a
/// bound one untouched and does not write a typed one. The next occurrences are computed in the editor, in
/// <see cref="TimeZone"/>, from the clock of the host (<see cref="TimeProvider"/>), over about nine years: a rarer
/// schedule shows fewer than five. A wall-clock time skipped when the clocks go forward happens at the first instant after the
/// gap; in the hour repeated when they go back, a fixed time happens once and an interval (a star, a range or a step in
/// the seconds, the minutes or the hours) happens in both.
/// </para>
/// </remarks>
public partial class LyraCronEditor
{
    private const int OccurrenceCount = 5;

    private readonly string _generatedId = $"lyra-cron-{Guid.NewGuid():N}";
    // What is shown comes from four values. _synced is the expression the editor holds: the one raised last, or the one
    // of the host once it has answered. _draft is the expression the simple choices start from with its settings, one
    // value that is replaced or edited as a whole. _preset is the choice, and _synced is what _draft gives for it. _text
    // is _synced, except while a typed text is not an expression yet (IsTextUnbound), which only the raw field shows.
    private CronPreset? _preset;
    private CronDraft _draft = new();
    private CronSchedule? _schedule;
    private CronError _error;
    private string _text = string.Empty;
    private string? _synced;
    // The last expression the host passed.
    private string? _received;
    // The calls of ValueChanged still running, whether the last expression raised still waits for the answer of the
    // host, and whether the host has passed its parameters since.
    private int _saving;
    private bool _unanswered;
    private bool _heard;
    private bool _disposed;
    private bool _syncedFormatWithSeconds;
    private int _revision;
    private string _description = string.Empty;
    private IReadOnlyList<DateTimeOffset> _next = [];
    private ValidationMessageStore? _messages;
    private string? _refusal;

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

    /// <summary>Whether the text is wrong, rather than an expression the editor only cannot read.</summary>
    private bool IsWrong => _error.Kind is not (CronErrorKind.None or CronErrorKind.Unsupported);

    private int? HourValue => _draft.Hour;

    private int? MinuteValue => _draft.Minute;

    private int? DayOfMonthValue => _draft.DayOfMonth;

    private string FieldNames => string.Join(", ", Enum.GetValues<CronField>()
        .Where(each => WithSeconds || each != CronField.Second)
        .Select(each => Localize(CronDescription.FieldKey(each))));

    private string? ErrorText => _error.Kind switch
    {
        CronErrorKind.Empty => Localize("CronErrorEmpty"),
        CronErrorKind.FieldCount => Localize("CronErrorFieldCount", _error.ExpectedFields),
        CronErrorKind.Field => Localize("CronErrorField", Localize(CronDescription.FieldKey(_error.Field))),
        CronErrorKind.Unsupported => Localize("CronUnsupported"),
        _ => null
    };

    private IReadOnlyList<LyraOption<CronPreset?>> PresetOptions =>
    [
        new(CronPreset.Daily, Localize("CronPresetDaily")),
        new(CronPreset.Weekly, Localize("CronPresetWeekly")),
        new(CronPreset.EveryHours, Localize("CronPresetHours")),
        new(CronPreset.Monthly, Localize("CronPresetMonthly")),
        new(CronPreset.Custom, Localize("CronPresetCustom"))
    ];

    private static readonly IReadOnlyList<LyraOption<int>> HourGapOptions =
        [.. CronDraft.HourGaps.Select(gap => new LyraOption<int>(gap, gap.ToString(CultureInfo.InvariantCulture)))];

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
        var changed = CurrentValue != _received;
        _heard = true;
        _received = CurrentValue;

        // While a save runs, no value of the host is an answer yet, even a new one (a former save that ends, a host that
        // goes back, a value from elsewhere): OnAfterRender takes the last one once the last save has ended. Another
        // format does not wait: what is shown, and what is being saved, is written in the former one.
        if (_syncedFormatWithSeconds != WithSeconds)
        {
            _syncedFormatWithSeconds = WithSeconds;
            Load(_received);
        }
        else if (_saving == 0 && ((changed && _received != _synced) || IsReset))
        {
            TakeValueOfHost();
        }

        // Nobody can finish the text of a locked editor.
        if (Locked && IsTextUnbound)
        {
            Load(_synced);
        }

        // The parameter may still be a value older than the one raised: the editor goes on from its own until the host
        // has answered.
        Value = _synced;
        Refresh();
        ReportRefusal();
    }

    /// <summary>
    /// Shows the value the host holds. A text the reader is typing, which is not a value yet, is not cut: it holds the
    /// form and claims nothing, so only what the simple choices start from changes, unless the host reset its form.
    /// </summary>
    private void TakeValueOfHost()
    {
        if (!IsTextUnbound || IsReset)
        {
            Load(_received);
            return;
        }

        Hold(_received);
        // An emptied text is no error once the host has no value either.
        Read(_text);
    }

    /// <summary>
    /// Whether the host marked the field as unmodified while a text that is not its value holds the form: the same value
    /// passed again says nothing by itself, any render of the host does it. Typing such a text marks the field modified.
    /// </summary>
    private bool IsReset => EditContext is not null && IsTextUnbound && !EditContext.IsModified(FieldIdentifier);

    /// <summary>
    /// Shows what the host holds once it has answered the last expression raised. Only a finished render tells: within
    /// one, an enclosing field can pass the former value before the host passes the new one.
    /// </summary>
    /// <param name="firstRender">True on the first render of the component.</param>
    protected override void OnAfterRender(bool firstRender)
    {
        base.OnAfterRender(firstRender);
        if (!_unanswered || !_heard || _saving > 0)
        {
            return;
        }

        if (_received == _synced)
        {
            _unanswered = false;
            return;
        }

        TakeValueOfHost();
        _unanswered = false;
        Value = _synced;
        Refresh();
        ReportRefusal();
        StateHasChanged();
    }

    /// <summary>Withdraws the message of a refused text from the form and disposes the input.</summary>
    /// <param name="disposing">True when called from <see cref="IDisposable.Dispose"/>.</param>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _disposed = true;
        if (disposing && _refusal is not null)
        {
            _messages!.Clear();
            EditContext.NotifyValidationStateChanged();
        }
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

    /// <summary>
    /// Shows a value: the choice it is written with, or the raw expression when none fits or when the value answers what
    /// was typed in it, whose field would lose the focus.
    /// </summary>
    private void Load(string? value)
    {
        Hold(value);
        Read(value);
        if (!_unanswered || _preset != CronPreset.Custom)
        {
            _preset = _draft.Expression is null ? null : _draft.Preset;
        }
    }

    /// <summary>Holds a value and starts the simple choices from it.</summary>
    private void Hold(string? value)
    {
        _synced = value;
        _draft = CronDraft.Read(value, WithSeconds);
    }

    /// <summary>Reads a text into the schedule or its error; an empty text is no error while there is no value.</summary>
    private void Read(string? text)
    {
        _text = text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(_text) && string.IsNullOrWhiteSpace(_synced))
        {
            _schedule = null;
            _error = default;
        }
        else
        {
            CronSchedule.TryParse(_text, WithSeconds, out _schedule, out _error);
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

    /// <summary>Whether the text shown is not the expression the editor holds: it was typed and could not be raised.</summary>
    private bool IsTextUnbound => _text.Trim() != (_synced ?? string.Empty).Trim();

    /// <summary>
    /// Holds in the edit context of the form the message of a text that is not the bound value, or not an expression,
    /// so that the form does not submit something else than what is shown. A locked editor, which nobody can correct,
    /// holds none.
    /// </summary>
    private void ReportRefusal()
    {
        var refused = !Locked && (IsWrong || (_error.Kind == CronErrorKind.Unsupported && IsTextUnbound));
        var message = refused ? ErrorText : null;
        if (EditContext is null || message == _refusal)
        {
            return;
        }

        _refusal = message;
        _messages ??= new ValidationMessageStore(EditContext);
        _messages.Clear();
        if (message is not null)
        {
            _messages.Add(FieldIdentifier, message);
        }

        EditContext.NotifyValidationStateChanged();
    }

    private bool Locked => ReadOnly || Disabled;

    private void SelectPreset(CronPreset? preset)
    {
        if (Locked || preset is not { } chosen || preset == _preset)
        {
            return;
        }

        _preset = preset;
        Write(chosen);
    }

    private void SetText(string? typed)
    {
        if (Locked)
        {
            return;
        }

        // A space pasted from a page may be a non-breaking one, which no scheduler reads.
        Read(string.Concat((typed ?? string.Empty).Select(each => char.IsWhiteSpace(each) ? ' ' : each)));
        if (_schedule is not null)
        {
            var expression = _text.Trim();
            _draft = CronDraft.Read(expression, WithSeconds);
            Raise(expression);
        }
        else
        {
            // What the form shows changed although its value did not.
            MarkModified();
        }

        Refresh();
        ReportRefusal();
    }

    private void SetHour(int? typed) => SetNumber(typed, 0, 23, (draft, value) => draft.Hour = value);

    private void SetMinute(int? typed) => SetNumber(typed, 0, 59, (draft, value) => draft.Minute = value);

    private void SetEveryHours(int gap)
    {
        if (!Locked)
        {
            Edit(draft => draft.EveryHours = gap);
        }
    }

    private void SetDayOfMonth(int? typed) => SetNumber(typed, 1, 31, (draft, value) => draft.DayOfMonth = value);

    private void SetNumber(int? typed, int minimum, int maximum, Action<CronDraft, int> apply)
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

        Edit(draft => apply(draft, held));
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

        Edit(draft => draft.Weekdays[day] = selected);
    }

    /// <summary>Changes a setting of the choice shown and writes its expression, which replaces the original one: from here there is no going back to it.</summary>
    private void Edit(Action<CronDraft> change)
    {
        if (_preset is { } shown && shown != CronPreset.Custom)
        {
            _draft.Edit(shown, WithSeconds, change);
            Write(shown);
        }
    }

    /// <summary>Shows the expression of a choice and hands it to the host; while there is no original one, the raw expression is the one held.</summary>
    private void Write(CronPreset chosen)
    {
        var expression = _draft.Choose(chosen, WithSeconds) ?? _synced;
        Read(expression);
        if (!string.IsNullOrWhiteSpace(expression))
        {
            Raise(expression);
        }

        Refresh();
        ReportRefusal();
    }

    private void Raise(string expression)
    {
        if (expression == _synced)
        {
            return;
        }

        _synced = expression;
        Value = expression;
        _unanswered = true;
        _heard = false;
        _ = HandToHostAsync(expression);
        MarkModified();
    }

    /// <summary>
    /// Hands an expression to the host and waits until it has done with it, which <see cref="InputBase{TValue}.CurrentValue"/>
    /// does not. A failure reaches the renderer as it would from an event of the host, after the editor went back.
    /// </summary>
    private async Task HandToHostAsync(string expression)
    {
        Exception? failure = null;
        _saving++;
        try
        {
            await ValueChanged.InvokeAsync(expression);
        }
        catch (Exception exception) when (!_disposed)
        {
            // Nothing more to wait for: the host may not render after a failure.
            failure = exception;
            _heard = true;
        }

        // The form was marked unmodified while a text that is not saved was typed: by the handler that saved the former
        // expression or by a reset, which nothing tells apart. The text stays, so the field is modified.
        if (--_saving == 0 && !_disposed && IsReset)
        {
            try
            {
                MarkModified();
            }
            catch (Exception exception)
            {
                // The host listens to the changes of its form: nothing awaits this task, so its failure is handed over too.
                await DispatchExceptionAsync(exception);
            }
        }

        StateHasChanged();
        if (failure is not null)
        {
            await DispatchExceptionAsync(failure);
        }
    }

    private void MarkModified() => EditContext?.NotifyFieldChanged(FieldIdentifier);
}
