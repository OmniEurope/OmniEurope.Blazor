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
public partial class LyraSystemJournalPage : IAsyncDisposable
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
    private ILyraJournalSource? _opened;
    private LyraJournalCapabilities? _capabilities;
    private IReadOnlyList<LyraJournalFile> _files = [];
    private LyraJournalQuery _query = new();
    private LyraJournalAnswer? _answer;
    // The lines written after this instant are left out of every block, so that no block shifts under another.
    private DateTimeOffset? _anchor;
    private string? _version;
    private string? _failure;
    private string? _file;
    private string? _text;
    private LyraLogLevel? _level;
    private DateTime? _from;
    private DateTime? _to;
    private bool _excluded;
    private bool _paused;
    private bool _interrupted;
    private bool _turnFailed;
    private bool _downloading;
    private int _waiting;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    private LyraOverlayService Overlays { get; set; } = default!;

    [Inject]
    private LyraFileDownloader Downloader { get; set; } = default!;

    [Inject]
    private LyraValueFormatter Formatter { get; set; } = default!;

    /// <summary>Where the lines come from. Another source starts the page over.</summary>
    [Parameter, EditorRequired]
    public ILyraJournalSource Source { get; set; } = default!;

    /// <summary>The title of the page. Null, the default, is the localized "System journal".</summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>How far back the page starts, 72 hours by default. The reader changes the period freely.</summary>
    [Parameter]
    public TimeSpan Period { get; set; } = TimeSpan.FromHours(72);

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

    /// <summary>The key the columns, sorts and filters of the grid are kept under (<see cref="LyraDataGrid{TItem}.StateKey"/>). Null, the default, keeps nothing.</summary>
    [Parameter]
    public string? StateKey { get; set; }

    private LyraJournalCapabilities Can => _capabilities ?? Nothing;

    private TimeZoneInfo Zone => TimeZone ?? TimeZoneInfo.Local;

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (!ReferenceEquals(_opened, Source))
        {
            _opened = Source;
            _excluded = Excluded;
            _file = null;
            _from = TimeZoneInfo.ConvertTime(Clock.GetUtcNow() - Period, Zone).DateTime;
            await OpenAsync();
        }
        else if (_excluded != Excluded && ExcludedChanged.HasDelegate)
        {
            _excluded = Excluded;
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
            _follower = new JournalFollower(FollowAsync, capabilities.FollowInterval, Clock);
            Suspend();
            await WatchAsync(_follower);
        }
    }

    /// <summary>Stops the live updates and releases what the page holds.</summary>
    /// <returns>A task that completes once nothing runs any more.</returns>
    public async ValueTask DisposeAsync()
    {
        await _left.CancelAsync();
        await StopFollowingAsync();
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        GC.SuppressFinalize(this);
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
        Forget();
        await StopFollowingAsync();
        var source = Source;
        LyraJournalCapabilities? capabilities = null;
        IReadOnlyList<LyraJournalFile> files = [];
        string? failure = null;
        try
        {
            capabilities = await source.GetCapabilitiesAsync(_left.Token);
            files = await source.GetFilesAsync(_left.Token);
        }
        catch (Exception exception) when (!_left.IsCancellationRequested)
        {
            LogFailure(exception);
            capabilities = null;
            failure = JournalWords.FailureKey(exception);
        }

        // A late answer of a source just left says nothing about the one now on screen.
        if (ReferenceEquals(source, _opened))
        {
            _files = files;
            _capabilities = capabilities;
            _failure = failure;
        }
    }

    // The reader asked for other lines: the first block again, from the top, with the loading bar.
    private async Task RestartAsync()
    {
        Forget();
        if (_grid is { } grid)
        {
            await grid.ScrollToIndexAsync(0);
            await grid.ReloadAsync();
        }
    }

    private void Forget()
    {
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
                Excluded = _excluded,
                File = _file,
                Level = _level,
                From = _from is { } from ? JournalQueries.Instant(from, Zone) : null,
                To = _to is { } to ? JournalQueries.Instant(to, Zone) : null,
                Text = string.IsNullOrWhiteSpace(_text) ? null : _text.Trim()
            },
            request,
            Zone);
        try
        {
            var end = _query.To is { } chosen && !(_anchor < chosen) ? chosen : _anchor;
            var answer = await Source.ReadAsync(_query with { To = end }, request.CancellationToken);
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
        _excluded = tab == ExcludedTab;
        // The host first: its next render then carries the tab just chosen, not the one being left.
        await ExcludedChanged.InvokeAsync(_excluded);
        await RestartAsync();
    }

    // ---- live updates -----------------------------------------------------------------------

    private async Task WatchAsync(JournalFollower follower)
    {
        try
        {
            var watch = await Source.WatchAsync(follower.Signal, _left.Token);
            if (watch is null)
            {
                return;
            }

            if (!ReferenceEquals(follower, _follower))
            {
                // The page or its source was left while the signal was being set up.
                await watch.DisposeAsync();
                return;
            }

            _watch = watch;
            follower.UseSignal();
        }
        catch (Exception exception) when (!_left.IsCancellationRequested)
        {
            // The timer goes on: the lines still come in, a little later.
            Log.LogWarning(exception, "The change signal of the system journal is not available; the page asks at intervals instead.");
        }
    }

    private async Task StopFollowingAsync()
    {
        if (_watch is { } watch)
        {
            _watch = null;
            await watch.DisposeAsync();
        }

        if (_follower is { } follower)
        {
            _follower = null;
            await follower.DisposeAsync();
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

    private Task FollowAsync(CancellationToken cancellationToken) => InvokeAsync(async () =>
    {
        using var background = LyraLoadingState.Background();
        _following.Value = true;
        _turnFailed = false;
        try
        {
            var version = await Source.GetVersionAsync(cancellationToken);
            if (version is null || version != _version)
            {
                await (_browser!.AtTop ? RefreshAsync() : CountNewLinesAsync(cancellationToken));
            }

            if (_answer?.FileCount is { } count && count != _files.Count)
            {
                _files = await Source.GetFilesAsync(cancellationToken);
            }
        }
        catch (Exception exception)
        {
            // A page that is being left has nothing more to say.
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
        var anchor = _anchor;
        _anchor = null;
        _waiting = 0;
        await _grid!.RefreshAsync();
        _anchor ??= anchor;
    }

    // The reader is further down: the new lines are counted, and wait.
    private async Task CountNewLinesAsync(CancellationToken cancellationToken)
    {
        var answer = await Source.ReadAsync(_query with { Page = 1, PageSize = 1 }, cancellationToken);
        _waiting = Math.Max(0, answer.TotalCount - (_answer?.TotalCount ?? 0));
        _version = answer.Version;
    }

    private async Task ShowNewestAsync()
    {
        await _grid!.ScrollToIndexAsync(0);
        await RefreshAsync();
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

    private async Task OpenRulesAsync(string? message)
    {
        await Overlays.OpenDialogAsync<LyraJournalRules>(
            Localize("JournalRules"),
            new Dictionary<string, object?>
            {
                [nameof(LyraJournalRules.Source)] = Source,
                [nameof(LyraJournalRules.Capabilities)] = Can,
                [nameof(LyraJournalRules.InitialPattern)] = message is null ? null : JournalLineText.SuggestPattern(message, Can.MaxRuleLength)
            },
            LyraDialogSize.Large);
        await RereadAsync();
    }

    private async Task PurgeAsync()
    {
        var purge = new JournalPurge(Source, Can.RetentionDays ?? JournalPurge.DefaultDays, Localize, bytes => Formatter.FileSize(bytes), _left.Token);
        var confirmation = Overlays.ConfirmAsync(purge.Request);
        await purge.PreviewAsync(purge.Days);
        if (!await confirmation)
        {
            return;
        }

        await ActAsync(async () =>
        {
            var result = await Source.PurgeAsync(purge.Days, _left.Token);
            Overlays.Notify(
                result.Failed == 0 ? Localize("JournalPurged", result.Deleted) : Localize("JournalPurgedPartly", result.Deleted, result.Failed),
                result.Failed == 0 ? LyraSeverity.Success : LyraSeverity.Warning);
            _files = await Source.GetFilesAsync(_left.Token);
            if (_files.All(file => file.Name != _file))
            {
                _file = null;
            }
        });
        await RereadAsync();
    }

    private async Task DownloadAsync()
    {
        _downloading = true;
        var file = _file!;
        await ActAsync(async () =>
        {
            await using var content = await Source.OpenFileAsync(file, _left.Token);
            await Downloader.DownloadAsync(content, file, "text/plain", _left.Token);
        });
        _downloading = false;
    }

    // The rules or the files changed: the same blocks again, where the reader is.
    private Task RereadAsync() => _grid is { } grid && !_left.IsCancellationRequested ? grid.RefreshAsync() : Task.CompletedTask;

    private async Task ActAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception) when (!_left.IsCancellationRequested)
        {
            Log.LogWarning(exception, "An action on the system journal failed.");
            Overlays.Notify(Localize(JournalWords.FailureKey(exception)), LyraSeverity.Danger);
        }
    }
}
