namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// The exclusion rules of a journal: the list, with a switch, a change and a deletion for each, and the form that
/// adds one, which counts the lines it would match while it is typed. <see cref="LyraSystemJournalPage"/> opens it in a
/// dialog. Needs a <see cref="LyraComponentsHost"/> in the application, which draws the confirmation of a deletion and
/// the notification of what a change became: a change goes to its end, on the source it was asked on, and is told, even
/// once the rules are closed or show another source.
/// </summary>
public partial class LyraJournalRules : IDisposable
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(400);

    private readonly CancellationTokenSource _left = new();
    private readonly string _patternId = $"lyra-journal-{Guid.NewGuid():N}";
    private readonly string _categoryId = $"lyra-journal-{Guid.NewGuid():N}";
    private ILyraJournalSource? _opened;
    // Counts the sources shown, one that comes back included: a change asked before says nothing to the form of now.
    private int _opening;
    private LyraJournalRuleList? _list;
    private LyraJournalRule? _edited;
    private string? _pattern;
    private string? _category;
    private LyraJournalRuleMatch _match;
    private string? _failure;
    private bool _busy;
    private int _reading;
    private ElementReference _root;
    private bool _refocus;

    [Inject]
    private LyraOverlayService Overlays { get; set; } = default!;

    /// <summary>Where the rules are read and changed. Another source starts them over.</summary>
    [Parameter, EditorRequired]
    public ILyraJournalSource Source { get; set; } = default!;

    /// <summary>
    /// What the source declares: whether a rule can be changed in place, how the category of a new one is compared and
    /// how long its texts may be. The defaults of <see cref="LyraJournalCapabilities"/> when not given.
    /// </summary>
    [Parameter]
    public LyraJournalCapabilities Capabilities { get; set; } = new();

    /// <summary>The text the form opens with, for a rule proposed from a line. Null, the default, opens it empty.</summary>
    [Parameter]
    public string? InitialPattern { get; set; }

    /// <summary>
    /// Raised once a change applies, even when the rules are closed or show another source by then: the lines the rules
    /// filter out are no longer the same. The callback is the one given with the source the change was asked on.
    /// </summary>
    [Parameter]
    public EventCallback OnChanged { get; set; }

    // The rule the form describes; null while it has no text.
    private LyraJournalRuleDraft? Draft => string.IsNullOrWhiteSpace(_pattern)
        ? null
        : new LyraJournalRuleDraft(
            _pattern.Trim(),
            string.IsNullOrWhiteSpace(_category) ? null : _category.Trim(),
            _match,
            _edited?.Rule.Enabled ?? true);

    // Taken when an action starts, before anything is awaited.
    private Target Shown => new(_opened!, _opening, OnChanged);

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        if (ReferenceEquals(_opened, Source))
        {
            return Task.CompletedTask;
        }

        _opened = Source;
        _opening++;
        _list = null;
        _failure = null;
        _busy = false;
        _refocus = false;
        Fill(null, null);
        _pattern = InitialPattern;
        return ReadAsync();
    }

    /// <summary>Stops what is still being read.</summary>
    public void Dispose()
    {
        _left.Cancel();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The button just pressed is gone or disabled: without this the focus falls to the page, where neither Tab nor
        // Escape reaches the dialog any more.
        if (_refocus && !_busy && !_left.IsCancellationRequested)
        {
            _refocus = false;
            _ = await ScriptCall.RunAsync(() => _root.FocusAsync(preventScroll: true).AsTask());
        }
    }

    private Task PatternChangedAsync(string? value)
    {
        _pattern = value;
        return ReadAsync();
    }

    private Task CategoryChangedAsync(string? value)
    {
        _category = value;
        return ReadAsync();
    }

    private Task EditAsync(LyraJournalRule rule)
    {
        Fill(rule, rule.Rule);
        _refocus = true;
        return ReadAsync();
    }

    private Task StopEditingAsync()
    {
        Fill(null, null);
        _refocus = true;
        return ReadAsync();
    }

    private void Fill(LyraJournalRule? edited, LyraJournalRuleDraft? draft)
    {
        _edited = edited;
        _pattern = draft?.Pattern;
        _category = draft?.Category;
        // A rule on every category compares none: naming one later follows the way of a new rule.
        _match = draft?.Category is null ? Capabilities.NewRuleMatch : draft.CategoryMatch;
    }

    private Task SaveAsync()
    {
        // The button is disabled without a text, so the form describes a rule here.
        var draft = Draft!;
        var edited = _edited;
        return ChangeAsync(
            Shown,
            source => edited is null
                ? source.AddRuleAsync(draft, CancellationToken.None)
                : source.UpdateRuleAsync(edited.Id, draft, CancellationToken.None),
            edited is null ? "JournalRuleAdded" : "JournalRuleSaved",
            () =>
            {
                Fill(null, null);
                _refocus = true;
            });
    }

    private Task SwitchAsync(LyraJournalRule rule, bool enabled) => ChangeAsync(
        Shown,
        source => source.SetRuleEnabledAsync(rule.Id, enabled, CancellationToken.None),
        enabled ? "JournalRuleOn" : "JournalRuleOff");

    private async Task DeleteAsync(LyraJournalRule rule)
    {
        // What the reader confirms is the rule of the source on screen now, whatever comes on screen meanwhile.
        var target = Shown;
        var confirmed = await Overlays.ConfirmAsync(new LyraConfirmRequest(Localize("JournalRuleDelete"), Localize("JournalRuleDeleteConfirm", rule.Rule.Pattern))
        {
            ConfirmText = Localize("SettingsDangerActionText"),
            ConfirmVariant = LyraButtonVariant.Danger,
            ConfirmIcon = LyraIconName.Delete
        });
        if (!confirmed)
        {
            return;
        }

        await ChangeAsync(
            target,
            source => source.DeleteRuleAsync(rule.Id, CancellationToken.None),
            "JournalRuleDeleted",
            () =>
            {
                _refocus = true;
                if (_edited?.Id == rule.Id)
                {
                    Fill(null, null);
                }
            });
    }

    // A change, then the list as the source now holds it: what is shown is never what was hoped for.
    // The form, and what the change leaves in it (applied), only while it is still the one the change was asked in.
    private async Task ChangeAsync(Target target, Func<ILyraJournalSource, Task> change, string done, Action? applied = null)
    {
        if (IsShown(target))
        {
            _busy = true;
        }

        string? refusal = null;
        try
        {
            await change(target.Source);
            Overlays.Notify(Localize(done), LyraSeverity.Success);
        }
        catch (Exception exception)
        {
            Log.LogWarning(exception, "A change of the exclusion rules failed.");
            refusal = JournalWords.FailureKey(exception);
        }

        if (IsShown(target))
        {
            _busy = false;
            if (refusal is null)
            {
                applied?.Invoke();
            }
        }
        else if (refusal is not null)
        {
            // The reader closed the rules or saw another source open meanwhile: the refusal is told where they are now.
            Overlays.Notify(Localize(refusal), LyraSeverity.Danger, Localize("JournalRules"));
        }

        if (refusal is null)
        {
            await target.Changed.InvokeAsync();
        }

        if (ReferenceEquals(target.Source, _opened))
        {
            await ReadAsync();
        }

        if (refusal is not null && IsShown(target))
        {
            _failure = refusal;
        }
    }

    private bool IsShown(Target target) => target.Opening == _opening && !_left.IsCancellationRequested;

    private async Task ReadAsync()
    {
        if (_left.IsCancellationRequested)
        {
            return;
        }

        var reading = ++_reading;
        LyraJournalRuleList? list = null;
        string? failure = null;
        try
        {
            list = await _opened!.GetRulesAsync(Draft, _left.Token);
        }
        catch (Exception exception)
        {
            if (_left.IsCancellationRequested)
            {
                return;
            }

            Log.LogWarning(exception, "The exclusion rules could not be read.");
            failure = JournalWords.FailureKey(exception);
        }

        // A slower answer to an earlier text, a failure included, never replaces the one of the text on screen.
        if (reading == _reading)
        {
            _list = list ?? _list;
            _failure = failure;
        }
    }

    /// <summary>What an action was asked on: the source, the form it was shown with and who is told of a change.</summary>
    private sealed record Target(ILyraJournalSource Source, int Opening, EventCallback Changed);
}
