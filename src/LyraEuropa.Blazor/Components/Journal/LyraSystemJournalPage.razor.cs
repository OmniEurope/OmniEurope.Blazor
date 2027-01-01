namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// The system journal of an application as a complete page: the log lines and, apart, those the exclusion rules
/// filtered out, with their filters, the detail of a line, the rules, the download of a file and the purge of the
/// old ones. New lines come in by themselves, without a loading state and without moving what is read.
/// </summary>
/// <remarks>
/// The page declares no route and protects nothing: the host puts it in a page of its own, with its address and
/// its authorization, and the service behind <see cref="Source"/> checks the rights again. It shows only what the
/// source declares (<see cref="LyraJournalCapabilities"/>). Needs a <see cref="LyraComponentsHost"/> in the
/// application, which draws its dialogs and notifications.
/// </remarks>
public partial class LyraSystemJournalPage : IJournalRulesHost, IAsyncDisposable
{
    private const string JournalTab = "journal";
    private const string ExcludedTab = "excluded";
    private const int BlockSize = 50;
    private const int HeldBlocks = 24;
    private const int ShownLength = 300;

    private static readonly LyraLogLevel[] Levels = Enum.GetValues<LyraLogLevel>();
    private static readonly string[] LevelNames = Enum.GetNames<LyraLogLevel>();
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan NewLineMark = TimeSpan.FromSeconds(4);
    private static readonly LyraJournalCapabilities Nothing = new();

    private readonly CancellationTokenSource _left = new();
    // Ends with the page, or when another source takes the place of the one on screen: past that, nothing the old
    // source answers or throws is of interest any more.
    private CancellationTokenSource _session = new();
    private readonly string _fieldPrefix = $"lyra-journal-{Guid.NewGuid():N}";
    // True inside a turn of the live updates, for the loads the grid makes on its behalf and for them only.
    private readonly AsyncLocal<bool> _following = new();
    // The blocks last read, which a turn that fails gives back to the grid instead of an error.
    private readonly Dictionary<int, LyraDataGridResult<LyraJournalEntry>> _held = [];
    private ElementReference _root;
    private LyraDataGrid<LyraJournalEntry>? _grid;
    private JournalBrowser? _browser;
    private JournalFollower? _follower;
    private IAsyncDisposable? _watch;
    private LyraClipboardCopy? _clipboard;
    private ILyraJournalSource? _opened;
    private LyraJournalCapabilities? _capabilities;
    private IReadOnlyList<LyraJournalFile> _files = [];
    private LyraJournalQuery _query = new();
    // Counts the times the reader asked for other lines: what was read for the previous ones is then out of date.
    private int _asked;
    private LyraJournalAnswer? _answer;
    // The lines written after this instant are left out of every block, so that no block shifts under another.
    private DateTimeOffset? _anchor;
    private string? _version;
    private string? _failure;
    private string? _file;
    private string? _text;
    private string? _initialText;
    private LyraLogLevel? _level;
    private DateTime? _from;
    private DateTime? _to;
    private bool _excluded;
    private bool _paused;
    private bool _interrupted;
    private bool _turnFailed;
    private bool _downloading;
    private bool _exporting;
    private int _waiting;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    private LyraOverlayService Overlays { get; set; } = default!;

    [Inject]
    private LyraFileDownloader Downloader { get; set; } = default!;

    [Inject]
    private LyraValueFormatter Formatter { get; set; } = default!;

    /// <summary>
    /// Where the lines come from. Another source starts the page over: from the top, live, with the filters of a page
    /// just opened. Give the same object at each render, or the page starts over each time.
    /// </summary>
    [Parameter, EditorRequired]
    public ILyraJournalSource Source { get; set; } = default!;

    /// <summary>The title of the page. Null, the default, is the localized "System journal".</summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>
    /// The line of explanation of the header (<see cref="LyraPageHeader.Subtitle"/>): on its second line, or under it when
    /// the header shows the breadcrumb of the application there. Null, the default, shows none.
    /// </summary>
    [Parameter]
    public string? Subtitle { get; set; }

    /// <summary>
    /// How far back the page starts, 72 hours by default; null for no start, the whole journal. The reader changes the
    /// period freely.
    /// </summary>
    [Parameter]
    public TimeSpan? Period { get; set; } = TimeSpan.FromHours(72);

    /// <summary>
    /// The text searched for when the page opens, for a link that leads to the lines of one thing. The reader changes it
    /// freely; another value given later replaces what they typed. Null, the default, searches for nothing.
    /// </summary>
    [Parameter]
    public string? InitialText { get; set; }

    /// <summary>
    /// The time zone the times are told and typed in. Null, the default, is the one of the machine that runs the
    /// component: the reader's in WebAssembly, the server's in Blazor Server, where the host gives the reader's.
    /// </summary>
    [Parameter]
    public TimeZoneInfo? TimeZone { get; set; }

    /// <summary>Whether the tab of the filtered lines is shown rather than the journal, for a host that keeps it in the address.</summary>
    [Parameter]
    public bool Excluded { get; set; }

    /// <summary>Raised when the reader changes tab.</summary>
    [Parameter]
    public EventCallback<bool> ExcludedChanged { get; set; }

    /// <summary>
    /// The key the columns, sorts and filters of the grid are kept under (<see cref="LyraDataGrid{TItem}.StateKey"/>).
    /// Null, the default, keeps nothing, unless the application keeps the state of every grid
    /// (<see cref="LyraPreferencesOptions.PersistGridState"/>): the key is then drawn from the address of the page.
    /// What is kept comes back with another source too.
    /// </summary>
    [Parameter]
    public string? StateKey { get; set; }

    /// <summary>
    /// What the host adds to the header, before the actions of the page: a choice of the organization whose lines are
    /// shown, for example, which then gives another <see cref="Source"/>.
    /// </summary>
    [Parameter]
    public RenderFragment? ActionsContent { get; set; }

    /// <summary>What the host adds above the exclusion rules, in their dialog. Another <see cref="Source"/> given from there reaches the open dialog.</summary>
    [Parameter]
    public RenderFragment? RulesContent { get; set; }

    // What the open rules dialog follows: it reads the page through IJournalRulesHost alone.
    private event Action? RulesChanged;

    event Action? IJournalRulesHost.RulesChanged
    {
        add => RulesChanged += value;
        remove => RulesChanged -= value;
    }

    LyraJournalCapabilities? IJournalRulesHost.Capabilities => _capabilities;

    Task IJournalRulesHost.RereadAsync(ILyraJournalSource source) => RereadAsync(source);

    private LyraJournalCapabilities Can => _capabilities ?? Nothing;

    // The grid of the lines, while there is one.
    private LyraDataGrid<LyraJournalEntry>? Grid => _capabilities is null || _left.IsCancellationRequested ? null : _grid;

    private TimeZoneInfo Zone => TimeZone ?? TimeZoneInfo.Local;

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (!ReferenceEquals(_opened, Source))
        {
            _opened = Source;
            _excluded = Excluded;
            _file = null;
            _level = null;
            _text = _initialText = InitialText;
            _from = JournalQueries.Start(Period, Clock.GetUtcNow(), Zone);
            _to = null;
            _paused = false;
            await OpenAsync();
            return;
        }

        // What the host changed since: the tab it keeps in the address, the text of another link.
        var tab = _excluded != Excluded && ExcludedChanged.HasDelegate;
        var text = _initialText != InitialText;
        if (tab)
        {
            _excluded = Excluded;
        }

        if (text)
        {
            _text = _initialText = InitialText;
        }

        RulesChanged?.Invoke();
        if (tab || text)
        {
            await RestartAsync();
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _browser = new JournalBrowser(JavaScript, () => InvokeAsync(BrowserChanged));
            await _browser.AttachAsync(_root);
        }

        if (_capabilities is { } capabilities && _follower is null && !_left.IsCancellationRequested)
        {
            var source = _opened!;
            _follower = new JournalFollower(cancellationToken => FollowAsync(source, cancellationToken), capabilities.FollowInterval, Clock);
            Suspend();
            await Task.WhenAll(_browser!.StartOverAsync(), WatchAsync(source, _follower, _session.Token));
        }
    }

    /// <summary>Stops the live updates and releases what the page holds. What a source still has to answer is not waited for.</summary>
    /// <returns>A task that completes once the page holds nothing.</returns>
    public async ValueTask DisposeAsync()
    {
        // Several releases in turn: the limit is that of the whole disposal, not of each of them.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
        GC.SuppressFinalize(this);
    }

    private async Task DisposeScriptsAsync()
    {
        if (_left.IsCancellationRequested)
        {
            return;
        }

        await _left.CancelAsync();
        StopFollowing();
        await LyraClipboardCopy.DisposeIfCreatedAsync(_clipboard);
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }
    }

    private static object KeyOf(LyraJournalEntry entry) => (entry.File, entry.Sequence);

    private string FieldId(string field) => $"{_fieldPrefix}-{field}";

    private string LevelText(LyraLogLevel level) => Localize(JournalWords.LevelKey(level));

    private string Counted(string key, int? count) =>
        count is { } known ? $"{Localize(key)} ({known.ToString("N0", CultureInfo.CurrentCulture)})" : Localize(key);

    private bool Sorts(LyraJournalField field) => Can.SortFields.Contains(field);

    private bool Filters(LyraJournalField field) => Can.FilterFields.Contains(field);

    // Once per interruption: a server that is down would otherwise write a warning at every turn.
    private void LogFailure(Exception exception)
    {
        if (!_following.Value || !_interrupted)
        {
            Log.LogWarning(exception, "The system journal could not be read.");
        }
    }

    // ---- reading ----------------------------------------------------------------------------

    private async Task OpenAsync()
    {
        // Before anything is awaited: what is drawn meanwhile belongs to no source.
        _capabilities = null;
        _failure = null;
        _answer = null;
        _interrupted = false;
        _downloading = false;
        _exporting = false;
        Forget();
        StopFollowing();
        _session = CancellationTokenSource.CreateLinkedTokenSource(_left.Token);
        var session = _session.Token;
        var source = Source;
        RulesChanged?.Invoke();
        LyraJournalCapabilities? capabilities = null;
        IReadOnlyList<LyraJournalFile> files = [];
        string? failure = null;
        try
        {
            capabilities = await source.GetCapabilitiesAsync(session);
            files = await source.GetFilesAsync(session);
        }
        catch (Exception exception)
        {
            if (session.IsCancellationRequested)
            {
                return;
            }

            LogFailure(exception);
            capabilities = null;
            failure = JournalWords.FailureKey(exception);
        }

        // A late answer of a source just left says nothing about the one now on screen.
        if (!session.IsCancellationRequested)
        {
            _files = files;
            _capabilities = capabilities;
            _failure = failure;
            RulesChanged?.Invoke();
        }
    }

    // The reader asked for other lines: the first block again, from the top, with the loading bar.
    private async Task RestartAsync()
    {
        if (Grid is { } grid && await ScrollToTopAsync(grid))
        {
            // Not before: an answer that lands while the browser scrolls would set the instant again, and the lines
            // written since would be left out of what is asked now.
            Forget();
            await grid.ReloadAsync();
        }
    }

    // False when there is nothing left to read there: the circuit was lost, or the page or its source left, meanwhile.
    private async Task<bool> ScrollToTopAsync(LyraDataGrid<LyraJournalEntry> grid) =>
        await ScriptCall.RunAsync(() => grid.ScrollToIndexAsync(0)) == ScriptCallOutcome.Completed && ReferenceEquals(grid, Grid);

    private void Forget()
    {
        _asked++;
        _anchor = null;
        _version = null;
        _waiting = 0;
        _held.Clear();
    }

    private async Task<LyraDataGridResult<LyraJournalEntry>> LoadAsync(LyraDataGridLoadRequest request)
    {
        _query = JournalQueries.With(
            new LyraJournalQuery
            {
                Excluded = _excluded && Can.Rules,
                File = _file,
                Level = _level,
                From = _from is { } from ? JournalQueries.Instant(from, Zone) : null,
                To = _to is { } to ? JournalQueries.Instant(to, Zone) : null,
                Text = string.IsNullOrWhiteSpace(_text) ? null : JournalLineText.Cut(_text.Trim(), Can.MaxTextLength)
            },
            request,
            Zone);
        try
        {
            var end = _query.To is { } chosen && !(_anchor < chosen) ? chosen : _anchor;
            var answer = await _opened!.ReadAsync(_query with { To = end }, request.CancellationToken);
            request.CancellationToken.ThrowIfCancellationRequested();
            _answer = answer;
            if (_anchor is null)
            {
                // Only the reading that sets the instant sets the version: a later block says nothing of the lines left out.
                _anchor = answer.ReadAt;
                _version = answer.Version;
            }

            var result = new LyraDataGridResult<LyraJournalEntry>(answer.Entries, answer.TotalCount);
            Hold(request.Page, result);
            // A source that answers at once would have the page drawn inside the grid's own request, before the grid
            // knows that this block is on its way: it would ask for it again, without end.
            await Task.Yield();
            StateHasChanged();
            return result;
        }
        catch (Exception exception) when (!request.CancellationToken.IsCancellationRequested)
        {
            // The next turn reads again, whatever the version says.
            _version = null;
            if (!_following.Value)
            {
                throw;
            }

            LogFailure(exception);
            _turnFailed = true;
            if (_held.TryGetValue(request.Page, out var held))
            {
                return held;
            }

            throw;
        }
    }

    private void Hold(int page, LyraDataGridResult<LyraJournalEntry> result)
    {
        _held[page] = result;
        if (_held.Count > HeldBlocks)
        {
            _held.Remove(_held.Keys.MaxBy(held => Math.Abs(held - page)));
        }
    }

    private async Task ShowTabAsync(string? tab)
    {
        var source = _opened;
        _excluded = tab == ExcludedTab;
        // The host first: its next render then carries the tab just chosen, not the one being left.
        await ExcludedChanged.InvokeAsync(_excluded);
        if (ReferenceEquals(source, _opened))
        {
            await RestartAsync();
        }
    }

    // ---- live updates -----------------------------------------------------------------------

    private async Task WatchAsync(ILyraJournalSource source, JournalFollower follower, CancellationToken session)
    {
        try
        {
            var watch = await source.WatchAsync(follower.Signal, session);
            if (watch is null)
            {
                return;
            }

            if (session.IsCancellationRequested)
            {
                // The page or its source was left while the signal was being set up.
                await ReleaseAsync(watch);
                return;
            }

            _watch = watch;
            follower.UseSignal();
        }
        catch (Exception exception)
        {
            if (!session.IsCancellationRequested)
            {
                // The timer goes on: the lines still come in, a little later.
                Log.LogWarning(exception, "The change signal of the system journal is not available; the page asks at intervals instead.");
            }
        }
    }

    // Waits for nothing: a source that ignores the cancellation must not hold back the next one, nor the way out.
    private void StopFollowing()
    {
        _session.Cancel();
        _session.Dispose();
        _follower?.Dispose();
        _follower = null;
        if (_watch is { } watch)
        {
            _watch = null;
            _ = ReleaseAsync(watch);
        }
    }

    private async Task ReleaseAsync(IAsyncDisposable watch)
    {
        try
        {
            await watch.DisposeAsync();
        }
        catch (Exception exception)
        {
            Log.LogWarning(exception, "The change signal of the system journal could not be released.");
        }
    }

    private void BrowserChanged()
    {
        Suspend();
        if (_browser!.AtTop && _waiting > 0)
        {
            // Back at the top: the lines that waited come in at the next turn.
            _version = null;
            _follower?.Signal();
        }
    }

    private void TogglePause()
    {
        _paused = !_paused;
        Suspend();
    }

    private void Suspend() => _follower?.Suspend(_paused || !_browser!.Visible);

    private Task FollowAsync(ILyraJournalSource source, CancellationToken cancellationToken) => InvokeAsync(async () =>
    {
        using var background = LyraLoadingState.Background();
        _following.Value = true;
        _turnFailed = false;
        try
        {
            var version = await source.GetVersionAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (version is null || version != _version)
            {
                await (_browser!.AtTop ? RefreshAsync() : CountNewLinesAsync(source, cancellationToken));
                cancellationToken.ThrowIfCancellationRequested();
            }

            if (_answer?.FileCount is { } count && count != _files.Count)
            {
                var files = await source.GetFilesAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                _files = files;
            }
        }
        catch (Exception exception)
        {
            // A page, or a source, that is being left has nothing more to say.
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            LogFailure(exception);
            _turnFailed = true;
        }

        _interrupted = _turnFailed;
        if (_turnFailed)
        {
            _version = null;
        }

        StateHasChanged();
    });

    // The first blocks as they are now. The rows, the scroll position and the open dialogs stay.
    private async Task RefreshAsync()
    {
        var asked = _asked;
        var anchor = _anchor;
        _anchor = null;
        _waiting = 0;
        await _grid!.RefreshAsync();
        // Nothing was read: the lines on screen are still those of that instant. Unless the reader asked for others
        // meanwhile, which are being read as of now.
        if (asked == _asked)
        {
            _anchor ??= anchor;
        }
    }

    // The reader is further down: the new lines are counted, and wait.
    private async Task CountNewLinesAsync(ILyraJournalSource source, CancellationToken cancellationToken)
    {
        var asked = _asked;
        var answer = await source.ReadAsync(_query with { Page = 1, PageSize = 1 }, cancellationToken);
        // The page, or its source, left meanwhile: the turn ends here, whether the source heeded the cancellation or not.
        cancellationToken.ThrowIfCancellationRequested();
        if (asked != _asked)
        {
            // Counted for lines that are no longer the ones on screen.
            return;
        }

        _waiting = Math.Max(0, answer.TotalCount - (_answer?.TotalCount ?? 0));
        _version = answer.Version;
    }

    private async Task ShowNewestAsync()
    {
        if (await ScrollToTopAsync(_grid!))
        {
            await RefreshAsync();
        }
    }

    // ---- actions ----------------------------------------------------------------------------

    private Task OpenEntryAsync(LyraJournalEntry entry) => Overlays.OpenDialogAsync<LyraJournalEntryView>(
        Localize("JournalView"),
        new Dictionary<string, object?>
        {
            [nameof(LyraJournalEntryView.Entry)] = entry,
            [nameof(LyraJournalEntryView.TimeZone)] = Zone
        },
        LyraDialogSize.Large);

    private Task OpenRulesAsync(string? message) => Overlays.OpenDialogAsync<JournalRulesDialog>(
        Localize("JournalRules"),
        new Dictionary<string, object?>
        {
            [nameof(JournalRulesDialog.Page)] = this,
            [nameof(JournalRulesDialog.InitialPattern)] = message is null ? null : JournalLineText.SuggestPattern(message, Can.MaxRulePatternLength)
        },
        LyraDialogSize.Large);

    private async Task PurgeAsync()
    {
        // What the reader confirms is what the source on screen now would delete, whatever comes on screen meanwhile.
        var source = _opened!;
        var purge = new JournalPurge(source, Can.RetentionDays ?? JournalPurge.DefaultDays, Localize, bytes => Formatter.FileSize(bytes), _left.Token);
        var confirmation = Overlays.ConfirmAsync(purge.Request);
        await purge.PreviewAsync(purge.Days);
        if (!await confirmation)
        {
            return;
        }

        await ActAsync(
            async () =>
            {
                var result = await source.PurgeAsync(purge.Days, CancellationToken.None);
                Overlays.Notify(
                    result.Failed == 0 ? Localize("JournalPurged", result.Deleted) : Localize("JournalPurgedPartly", result.Deleted, result.Failed),
                    result.Failed == 0 ? LyraSeverity.Success : LyraSeverity.Warning);
            },
            CancellationToken.None);
        if (!_left.IsCancellationRequested && ReferenceEquals(source, _opened))
        {
            var session = _session.Token;
            await ActAsync(() => ReadFilesAsync(source, session), session);
            await RereadAsync(source);
        }
    }

    // The files left after a purge; the one the reader had chosen may be gone.
    private async Task ReadFilesAsync(ILyraJournalSource source, CancellationToken session)
    {
        var files = await source.GetFilesAsync(session);
        session.ThrowIfCancellationRequested();
        _files = files;
        if (_files.All(file => file.Name != _file))
        {
            _file = null;
        }
    }

    private async Task DownloadAsync()
    {
        var session = _session.Token;
        var source = _opened!;
        var file = _file!;
        _downloading = true;
        await ActAsync(
            async () =>
            {
                await using var content = await source.OpenFileAsync(file, _left.Token);
                await Downloader.DownloadAsync(content, file, "text/plain", _left.Token);
            },
            _left.Token);
        if (!session.IsCancellationRequested)
        {
            _downloading = false;
        }
    }

    private async Task ExportAsync()
    {
        var session = _session.Token;
        var source = _opened!;
        _exporting = true;
        await ActAsync(
            async () =>
            {
                var export = await source.ExportAsync(_query, _left.Token);
                await using var content = export.Content;
                await Downloader.DownloadAsync(content, export.FileName, export.ContentType, _left.Token);
            },
            _left.Token);
        if (!session.IsCancellationRequested)
        {
            _exporting = false;
        }
    }

    private async Task CopyAsync(string text)
    {
        _clipboard ??= new LyraClipboardCopy(JavaScript, () => Task.CompletedTask);
        var copied = await _clipboard.CopyAsync(text, NewLineMark, Clock);
        Overlays.Notify(Localize(LyraClipboardCopy.LabelKey(copied)), copied ? LyraSeverity.Success : LyraSeverity.Danger);
    }

    // The rules or the files of a source changed: the same blocks again, where the reader is, while they are its own.
    private Task RereadAsync(ILyraJournalSource source) =>
        ReferenceEquals(source, _opened) && Grid is { } grid ? grid.RefreshAsync() : Task.CompletedTask;

    // Once the token is cancelled nobody waits for the outcome: a failure, which may only be that cancellation in the
    // words of the source, is then dropped.
    private async Task ActAsync(Func<Task> action, CancellationToken cancellationToken)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            Log.LogWarning(exception, "An action on the system journal failed.");
            Overlays.Notify(Localize(JournalWords.FailureKey(exception)), LyraSeverity.Danger);
        }
    }
}
