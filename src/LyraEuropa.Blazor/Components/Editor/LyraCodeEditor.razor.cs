namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A code editor: Monaco, with syntax colouring, a theme that follows the light or dark appearance
/// of its scope and Ctrl+click links, over a plain text area that is always there to fall back on.
/// </summary>
/// <remarks>
/// <para>
/// The package does not ship Monaco. The host serves the <c>min/vs</c> folder of the
/// <c>monaco-editor</c> package from its own origin, at <see cref="MonacoPath"/>, and allows
/// <c>style-src 'unsafe-inline'</c>, which Monaco needs for the style elements it writes. That is the
/// one exception this component makes to the strict content security policy of the package; under the
/// strict policy, set <see cref="Engine"/> to <see cref="LyraCodeEditorEngine.PlainText"/>.
/// </para>
/// <para>
/// Until Monaco is ready, and for good if it cannot be loaded, the value is edited in the text area,
/// which carries <see cref="LyraInputBase{TValue}.Id"/> and the form state.
/// </para>
/// </remarks>
public partial class LyraCodeEditor
{
    private ElementReference _root;
    private ElementReference _host;
    private MonacoHost? _monaco;
    private DotNetObjectReference<CodeEditorInteropBridge>? _bridge;
    private CodePhase _phase = CodePhase.Loading;
    private LyraCodeEditorEngine? _startedEngine;
    private string? _editorValue;
    private string? _appliedOptions;
    private string? _appliedHeight;
    private int _line = 1;
    private int _column = 1;
    private bool _disposed;
    // Set once the script is released: until then, what was typed before the removal still reaches the value.
    private bool _released;
    // Set while the editor is open and, once it locks, until the script handed over what was typed before the lock.
    private bool _takesInput;
    private readonly LateInput _late = new();
    // Set when the value comes from another record, until Monaco shows it: its undo steps belong to the former one.
    private bool _anotherRecord;

    [Inject]
    private IJSRuntime JSRuntime { get; set; } = default!;

    private MonacoHost Monaco => _monaco ??= new(JSRuntime, () => InteropModulePath, () => _disposed);

    /// <summary>
    /// The language identifier (<c>yaml</c>, <c>json</c>, <c>csharp</c>, <c>javascript</c>, <c>html</c>, <c>sql</c>...),
    /// with the same meaning as on <see cref="LyraDiffViewer"/>, <see cref="LyraCodeViewer"/> and <see cref="LyraCodeBlock"/>.
    /// Null or blank means <c>plaintext</c>.
    /// </summary>
    [Parameter] public string? Language { get; set; }

    private string EffectiveLanguage => string.IsNullOrWhiteSpace(Language) ? "plaintext" : Language;

    /// <summary>
    /// Whether the code can be read, selected and copied but not changed: Monaco is read-only and the
    /// fallback text area <c>readonly</c>, both keep the focus, and the editor is not dimmed.
    /// </summary>
    [Parameter] public bool ReadOnly { get; set; }

    /// <summary>
    /// Whether the editor is disabled: Monaco is read-only and the fallback text area is disabled, so
    /// the value can no longer be changed. The editor is drawn dimmed.
    /// </summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>The height, as a CSS length (<c>20rem</c>, <c>320px</c>, <c>50vh</c>). Null keeps 20rem.</summary>
    [Parameter] public string? Height { get; set; }

    /// <summary>
    /// Where the host serves the <c>min/vs</c> folder of monaco-editor, relative to the base address of the page
    /// (<c>assets/monaco/vs</c>) or from the root of the origin (<c>/_content/x/vs</c>). It must stay on the
    /// origin of the page: a scheme (<c>https:</c>, <c>data:</c>, <c>blob:</c>), a leading <c>//</c>, a backslash,
    /// a control character or a blank value is refused. A <c>..</c> segment is accepted, as it cannot leave the origin.
    /// </summary>
    [Parameter] public string MonacoPath { get; set; } = MonacoHost.DefaultPath;

    /// <summary>
    /// Same-origin JavaScript module implementing editor interop. The default uses Monaco in this document. A module of the
    /// host returns from <c>dispose(host, key)</c> and <c>takePending(host)</c> the text typed and not reported yet, or null;
    /// in <c>dispose</c>, <c>host</c> is null once the element left the page, and the key given to <c>mount</c> names it. In
    /// <c>setValue(host, value, anotherRecord, answered)</c>, <c>anotherRecord</c> is true when the undo history has to go with the
    /// former value, and <c>answered</c> is null or the text the value answers: when the editor holds neither that text nor the last
    /// value it was given, the reader typed since, and the module leaves it alone. When <c>answered</c> is <c>value</c>, it does so
    /// only while the editor has the focus, and reports again what the editor holds.
    /// </summary>
    [Parameter] public string InteropModulePath { get; set; } = LyraModules.CodeEditor;

    /// <summary>
    /// What edits the code: <see cref="LyraCodeEditorEngine.Monaco"/> (the default) or the plain text area
    /// alone with <see cref="LyraCodeEditorEngine.PlainText"/>. Changing it unmounts the current editor.
    /// </summary>
    [Parameter] public LyraCodeEditorEngine Engine { get; set; }

    /// <summary>Whether Monaco shows the line numbers in its margin; true by default. The fallback text area has none.</summary>
    [Parameter] public bool ShowLineNumbers { get; set; } = true;

    /// <summary>Whether long lines wrap instead of scrolling sideways. Off by default.</summary>
    [Parameter] public bool Wrap { get; set; }

    /// <summary>Width of a tab in spaces, in Monaco; 4 by default, and a value of zero or less also gives 4.</summary>
    [Parameter] public int TabSize { get; set; } = 4;

    /// <summary>Whether the line, the column and the language are shown under the editor.</summary>
    [Parameter] public bool ShowStatusBar { get; set; } = true;

    /// <summary>Patterns whose matches become Ctrl+click links (Monaco only).</summary>
    [Parameter] public IReadOnlyList<LyraCodeEditorLink> Links { get; set; } = Array.Empty<LyraCodeEditorLink>();

    /// <summary>Raised when a link produced by <see cref="Links"/> is followed.</summary>
    [Parameter] public EventCallback<LyraCodeEditorLinkEventArgs> OnLinkActivate { get; set; }

    /// <summary>
    /// The accessible name. On the fallback text area it is written as <c>aria-label</c> only when set, so
    /// that the <c>label</c> of an enclosing <see cref="LyraFormField"/> names it otherwise. Monaco draws a
    /// text area of its own that no <c>label for</c> reaches: it takes this name, or the localized "code
    /// editor" when null.
    /// </summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>Identifiers of the elements that describe the editor, written as <c>aria-describedby</c> on the fallback text area; none when null.</summary>
    [Parameter] public string? AriaDescribedBy { get; set; }

    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Localize("CodeEditorLabel") : Label;

    /// <summary>Whether the value is closed to editing, read-only or disabled.</summary>
    private bool IsLocked => ReadOnly || Disabled;

    private string PhaseName => _phase.ToString().ToLowerInvariant();

    /// <summary>
    /// Checks <see cref="Height"/>, <see cref="MonacoPath"/> and <see cref="InteropModulePath"/>, then
    /// switches to the plain text area for <see cref="LyraCodeEditorEngine.PlainText"/>, or back to
    /// loading when Monaco is chosen again.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// <see cref="Height"/> is not a number followed by px, rem, em, vh or %; <see cref="MonacoPath"/> or
    /// <see cref="InteropModulePath"/> is not a path on the origin of the page.
    /// </exception>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        _anotherRecord |= _late.Follow(ValueExpression, CurrentValue);
        if (Monaco.Mounted && !LateInput.SameText(CurrentValue, _editorValue))
        {
            _ = _late.Replace(CurrentValue);
        }

        MonacoHost.RequireParameters(nameof(LyraCodeEditor), Height, MonacoPath);
        MonacoHost.RequireInteropModulePath(InteropModulePath);

        if (Engine == LyraCodeEditorEngine.PlainText)
        {
            _phase = CodePhase.PlainText;
        }
        else if (_phase == CodePhase.PlainText)
        {
            _phase = CodePhase.Loading;
        }
    }

    /// <summary>
    /// Applies a new height, loads Monaco when the engine turned to it, mounts the editor once Monaco is
    /// ready (falling back to the text area when mounting fails), then pushes a value or options that
    /// changed since the last render.
    /// </summary>
    /// <param name="firstRender">True on the first render of the component.</param>
    /// <returns>A task that completes once the editor is up to date.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
        {
            return;
        }

        // A lost circuit, or a removal meanwhile, ends the call here: the editor is gone.
        _ = await ScriptCall.RunAsync(SyncAsync, () => _disposed);
    }

    private async Task SyncAsync()
    {
        if (!string.Equals(Height, _appliedHeight, StringComparison.Ordinal))
        {
            _appliedHeight = Height;
            if (!await Monaco.SetHeightAsync(_root, Height))
            {
                return;
            }
        }

        if (_startedEngine != Engine)
        {
            _startedEngine = Engine;
            await UnmountAsync();
            if (Engine == LyraCodeEditorEngine.Monaco)
            {
                await LoadAsync();
                return;
            }
        }

        if (_phase != CodePhase.Ready || Monaco.Module is null)
        {
            return;
        }

        if (!Monaco.Mounted)
        {
            await MountAsync(Monaco.Module);
            return;
        }

        await PushChangesAsync(Monaco.Module);
    }

    /// <summary>Mounts Monaco with the value and the options; falls back to the text area when it cannot.</summary>
    private async Task MountAsync(IJSObjectReference module)
    {
        // Claimed before the await, so a render arriving meanwhile does not mount a second editor.
        Monaco.Mounted = true;
        _takesInput = !IsLocked;
        _bridge ??= DotNetObjectReference.Create(CreateInteropBridge());
        _editorValue = CurrentValue ?? string.Empty;
        _anotherRecord = false;
        _appliedOptions = OptionsSignature();
        var mounted = false;
        await _late.ShowAsync(async _ => mounted = await module.InvokeAsync<bool>("mount", _host, _bridge, Options(_editorValue), _host.Id));
        if (!mounted)
        {
            Monaco.Mounted = false;
            _phase = CodePhase.Failed;
            StateHasChanged();
        }
    }

    /// <summary>Pushes to the mounted editor a value or options that changed since they were last given.</summary>
    private async Task PushChangesAsync(IJSObjectReference module)
    {
        var value = CurrentValue ?? string.Empty;
        // A value that changed and came back is shown again too: Monaco may hold what was typed over it meanwhile.
        if (_late.ToShow || !string.Equals(value, _editorValue, StringComparison.Ordinal))
        {
            _editorValue = value;
            var anotherRecord = _anotherRecord;
            _anotherRecord = false;
            await _late.ShowAsync(async answered => await module.InvokeVoidAsync("setValue", _host, value, anotherRecord, answered));
        }

        var signature = OptionsSignature();
        if (!string.Equals(signature, _appliedOptions, StringComparison.Ordinal))
        {
            _appliedOptions = signature;
            // Read before the call: a lock set while it runs has a call of its own, which takes in what was typed until then.
            var open = !IsLocked;
            await module.InvokeVoidAsync("configure", _host, Options(null));
            // The script sent what was typed before a lock ahead of this answer.
            _takesInput = open;
        }
    }

    private async Task LoadAsync()
    {
        _phase = CodePhase.Loading;
        var loaded = await Monaco.LoadAsync(MonacoPath);
        if (loaded is null || _disposed || Engine != LyraCodeEditorEngine.Monaco)
        {
            return;
        }

        _phase = loaded.Value ? CodePhase.Ready : CodePhase.Failed;
        StateHasChanged();
    }

    /// <summary>
    /// Takes in at once what the reader typed in Monaco and the editor has not reported yet, raised through <c>ValueChanged</c>: a host
    /// that saves, changes the record or removes the editor by code awaits it first. Text typed before a lock not complete yet
    /// is taken in too. Does nothing when nothing is waiting, when Monaco is not mounted (the plain text area holds nothing
    /// back) or once the editor is removed. Safe to call from any thread: the work runs on the renderer's dispatcher.
    /// </summary>
    /// <remarks>A module of the host (<see cref="InteropModulePath"/>) answers it with <c>takePending(host)</c>: the text, or null.</remarks>
    /// <returns>A task that completes once the text is taken in.</returns>
    public Task CommitDomAsync() => InvokeAsync(async () =>
    {
        if (!_disposed && await Monaco.TakePendingAsync("takePending", _host) is { } text)
        {
            await TakeCodeAsync(text);
        }
    });

    private Task UnmountAsync() => Monaco.UnmountAsync("dispose", _host, TakeCodeAsync);

    // What the script reports or hands over, also while the editor is being removed.
    private Task TakeCodeAsync(string value) =>
        LyraGuardedDispatch.RunAsync(InvokeAsync, () => _released, StateHasChanged, () => HandleCodeChangedAsync(value));

    // The bridge receives only the handlers it forwards to, so it does not depend on this component.
    internal CodeEditorInteropBridge CreateInteropBridge() => new(
        TakeCodeAsync,
        (line, column) => DispatchAsync(() => HandleCursorChanged(line, column)),
        (name, target, line) => DispatchAsync(() => HandleLinkActivationAsync(new LyraCodeEditorLinkEventArgs(name, target, line))));

    internal Task DispatchAsync(Func<Task> work) => LyraGuardedDispatch.RunAsync(InvokeAsync, () => _disposed, StateHasChanged, work);

    internal Task DispatchAsync(Action work) => DispatchAsync(LyraGuardedDispatch.Synchronous(work));

    internal async Task HandleCodeChangedAsync(string value)
    {
        if (IsLocked && !_takesInput)
        {
            return;
        }

        if (string.Equals(CurrentValue, value, StringComparison.Ordinal))
        {
            _late.Seen(value);
            _editorValue = value;
        }
        else if (_late.Takes(_disposed, FieldIdentifier.FieldName, Log))
        {
            _editorValue = value;
            if (_disposed)
            {
                await _late.HandOverAsync(Log, value, () => SetCurrentValueAsync(value));
            }
            else
            {
                _late.Give(value, () => CurrentValue = value);
            }
        }
    }

    internal void HandleCursorChanged(int line, int column)
    {
        _line = line;
        _column = column;
    }

    internal Task HandleLinkActivationAsync(LyraCodeEditorLinkEventArgs args) => OnLinkActivate.InvokeAsync(args);

    private Task HandleFallbackInputAsync(ChangeEventArgs args)
    {
        if (!IsLocked)
        {
            CurrentValue = args.Value?.ToString() ?? string.Empty;
        }

        return Task.CompletedTask;
    }

    private object Options(string? value) => new
    {
        value,
        monacoPath = MonacoPath,
        culture = CultureInfo.CurrentUICulture.Name,
        loadTimeoutMilliseconds = MonacoHost.LoadTimeoutMilliseconds,
        language = EffectiveLanguage,
        readOnly = IsLocked,
        lineNumbers = ShowLineNumbers,
        wordWrap = Wrap,
        tabSize = TabSize,
        label = EffectiveLabel,
        links = Links.Select(link => new
        {
            name = link.Name,
            pattern = link.Pattern,
            tooltip = link.Tooltip ?? Localize("CodeEditorLinkHint")
        }).ToArray()
    };

    private string OptionsSignature() => string.Join(
        '',
        new[] { EffectiveLanguage, IsLocked.ToString(), ShowLineNumbers.ToString(), Wrap.ToString(), TabSize.ToString(CultureInfo.InvariantCulture), EffectiveLabel }
            .Concat(Links.Select(link => $"{link.Name}{link.Pattern}{link.Tooltip}")));

    /// <summary>Takes any text as the value, null as an empty string; parsing never fails.</summary>
    /// <param name="value">The text to parse.</param>
    /// <param name="result">The text, or an empty string for null.</param>
    /// <param name="validationErrorMessage">Always null.</param>
    /// <returns>Always true.</returns>
    protected override bool TryParseValueFromString(string? value, out string result, out string validationErrorMessage)
    {
        result = value ?? string.Empty;
        validationErrorMessage = null!;
        return true;
    }

    /// <summary>
    /// Hands what was typed and not reported yet to the bound value, then releases the form subscription, the
    /// Monaco editor and its module, and the script's reference to the component; a lost circuit is ignored.
    /// </summary>
    /// <remarks>
    /// The text comes from the page, so <c>ValueChanged</c> is raised after the removal, and never when nothing was pending. A parent
    /// removed as well still gets it: its callback runs and its render request is ignored. A failure of the host never ends
    /// the page: an exception of <c>ValueChanged</c> or of an <see cref="EditContext.OnFieldChanged"/> handler is then
    /// logged as an error. The text is handed over only when the bound
    /// field still belongs to the record it was typed in; it is dropped with a warning when the field is a member of a
    /// component, is read from another object by then, was changed since, or has another editor.
    /// </remarks>
    /// <returns>A task that completes once the editor is released.</returns>
    public async ValueTask DisposeAsync()
    {
        // The text a slow page gives after the limit still reaches the host.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
        GC.SuppressFinalize(this);
    }

    private async Task DisposeScriptsAsync()
    {
        _disposed = true;
        // Blazor calls only DisposeAsync on a component that has both: the form subscription of
        // InputBase is released through its own Dispose.
        ((IDisposable)this).Dispose();
        try
        {
            await Monaco.ReleaseAsync("dispose", _host, TakeCodeAsync);
        }
        finally
        {
            _released = true;
            _bridge?.Dispose();
        }
    }

    private enum CodePhase
    {
        PlainText,
        Loading,
        Ready,
        Failed
    }
}
