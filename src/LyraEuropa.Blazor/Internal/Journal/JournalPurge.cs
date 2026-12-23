namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// What a purge asks before it deletes anything: the days, and what the source says it would delete for them. The
/// confirmation stays closed to a click until that answer is there and names at least one file.
/// </summary>
internal sealed class JournalPurge
{
    internal const int DefaultDays = 30;
    private const string DaysId = "lyra-journal-purge-days";

    private readonly ILyraJournalSource _source;
    private readonly Func<string, object[], string> _localize;
    private readonly Func<long, string> _size;
    private readonly CancellationToken _left;
    private LyraJournalPurgePlan? _plan;
    private string? _failure;
    private int _reading;

    internal JournalPurge(ILyraJournalSource source, int days, Func<string, object[], string> localize, Func<long, string> size, CancellationToken left)
    {
        _source = source;
        _localize = localize;
        _size = size;
        _left = left;
        Days = days;
        Request = new LyraConfirmRequest(Text("JournalPurge"), Text("JournalPurgeMessage"))
        {
            ConfirmText = Text("SettingsDangerActionText"),
            ConfirmVariant = LyraButtonVariant.Danger,
            ConfirmIcon = LyraIconName.Broom,
            CanConfirm = () => _plan is { FileCount: > 0 },
            // Tab leaves the days for this button at the very moment their change closes it.
            KeepsConfirmFocusable = true,
            Details = Details
        };
    }

    /// <summary>The age, in days, past which a file goes.</summary>
    internal int Days { get; private set; }

    /// <summary>The question to put to the reader.</summary>
    internal LyraConfirmRequest Request { get; }

    /// <summary>Asks the source what the days now chosen would delete.</summary>
    internal async Task PreviewAsync(int days)
    {
        Days = days;
        _plan = null;
        _failure = null;
        var reading = ++_reading;
        Request.Refresh();
        LyraJournalPurgePlan? plan = null;
        string? failure = null;
        try
        {
            plan = await _source.PreviewPurgeAsync(days, _left);
        }
        catch (Exception exception)
        {
            // Once the reader left, the question is gone with the page and this is drawn nowhere.
            failure = JournalWords.FailureKey(exception);
        }

        // The answer about other days would let the reader confirm what is not on screen.
        if (reading == _reading)
        {
            _plan = plan;
            _failure = failure;
            Request.Refresh();
        }
    }

    private string Text(string key, params object[] arguments) => _localize(key, arguments);

    private string Outcome => (_failure, _plan) switch
    {
        ({ } failure, _) => Text(failure),
        (_, null) => Text("Loading"),
        (_, { FileCount: 0 }) => Text("JournalPurgeNothing", Days),
        (_, { } plan) => Text("JournalPurgePlan", Days, plan.FileCount, _size(plan.Bytes))
    };

    private void Details(RenderTreeBuilder builder)
    {
        builder.OpenComponent<LyraFormField>(0);
        builder.AddComponentParameter(1, nameof(LyraFormField.For), DaysId);
        builder.AddComponentParameter(2, nameof(LyraFormField.Label), Text("JournalPurgeDays"));
        builder.AddComponentParameter(3, nameof(LyraFormField.ChildContent), (RenderFragment)(field =>
        {
            field.OpenComponent<LyraNumeric<int>>(0);
            field.AddComponentParameter(1, nameof(LyraNumeric<int>.Id), DaysId);
            field.AddComponentParameter(2, nameof(LyraNumeric<int>.Minimum), 1d);
            field.AddComponentParameter(3, nameof(LyraNumeric<int>.Clamp), true);
            field.AddComponentParameter(4, nameof(LyraNumeric<int>.Value), Days);
            field.AddComponentParameter(5, nameof(LyraNumeric<int>.ValueChanged), EventCallback.Factory.Create<int>(this, PreviewAsync));
            field.AddComponentParameter(6, nameof(LyraNumeric<int>.ValueExpression), (Expression<Func<int>>)(() => Days));
            field.CloseComponent();
        }));
        builder.CloseComponent();
        builder.OpenElement(4, "p");
        builder.AddAttribute(5, "role", "status");
        builder.AddContent(6, Outcome);
        builder.CloseElement();
    }
}
