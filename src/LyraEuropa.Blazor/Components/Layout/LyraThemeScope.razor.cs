namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A container that sets the appearance, the density and optionally the theme of everything it holds,
/// through <c>data-lyra-theme</c>, <c>data-lyra-density</c> and design tokens scoped to its element.
/// The mode actually drawn, light or dark, is carried by <c>data-lyra-theme-resolved</c>, also when
/// <see cref="Appearance"/> follows the system.
/// </summary>
/// <remarks>
/// A scope whose markup writes none of <see cref="Appearance"/>, <see cref="Density"/>, <see cref="Preset"/>,
/// <see cref="Palette"/>, <see cref="Font"/>, <see cref="Backdrop"/> and <see cref="BackdropMotion"/> follows the user's
/// <see cref="LyraAppearanceState"/>: it takes those seven from it, repaints when it changes, lays its text
/// size and size of the controls on the document root (<c>data-oe-text-size</c>, <c>data-oe-control-size</c>)
/// and keeps both levels in its snapshot. It draws nothing until the preference is read. A scope that
/// writes any of the seven is controlled by its host, as before, and leaves the state alone.
/// <para>
/// The outermost scope of the page (no scope around it), whether it follows the state or its host binds it, keeps
/// the boot copy of what it painted beside the user's appearance preference in the browser cache of
/// <see cref="LyraPreferences"/>, once that preference was read, and takes over from the copy
/// <c>lyra-boot.js</c> laid from that cache before Blazor started, in the call that first paints its tokens.
/// </para>
/// </remarks>
public partial class LyraThemeScope
{
    /// <summary>The version of the snapshot format <c>lyra-boot.js</c> replays.</summary>
    internal const int SnapshotVersion = 1;

    private ElementReference _element;
    private bool _followingSystem;
    private SnapshotState? _writtenSnapshot;
    private IJSObjectReference? _themeModule;
    private LyraThemePreset? _appliedPreset;
    private LyraThemePalette? _appliedPalette;
    private LyraThemeFont? _appliedFont;
    private LyraThemeBackdrop? _appliedBackdrop;
    private string? _canvasScript;
    private LyraAppearance _appliedAppearance;
    private ElementReference _canvas;
    private IJSObjectReference? _canvasModule;
    private bool _canvasRunning;
    private bool _canvasDrawn;
    private bool _canvasMotion;
    private bool _canvasSyncing;
    private bool _canvasSyncAgain;
    private bool _canvasTokensChanged;
    private AppearanceFollower? _shared;
    private bool _decided;
    private bool _waiting;
    private bool _rootAttached;
    private bool _disposed;
    private BootCopyState? _keptBootCopy;

    /// <summary>The scope this one is nested in, if any: only the outermost keeps the boot copy of its look.</summary>
    [CascadingParameter]
    private LyraThemeScope? Outer { get; set; }

    /// <summary>The content the scope themes. Required.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Light, dark, or following the system; <see cref="LyraAppearance.System"/> by default.</summary>
    [Parameter]
    public LyraAppearance Appearance { get; set; }

    /// <summary>How tightly the content is laid out; <see cref="LyraDensity.Comfortable"/> by default.</summary>
    [Parameter]
    public LyraDensity Density { get; set; } = LyraDensity.Comfortable;

    /// <summary>
    /// A theme from <see cref="LyraThemePresets"/> to paint this scope with, or null for the shipped
    /// look. Only the scope and what it contains change; the half used follows
    /// <see cref="Appearance"/>, and <see cref="LyraAppearance.System"/> follows the system setting
    /// as it changes.
    /// </summary>
    /// <remarks>
    /// The values are written through the CSSOM by <c>lyra-theme.js</c>, never as a style attribute,
    /// so the strict content security policy holds. A light or dark scope that never receives a
    /// preset, a palette, a font nor a <see cref="SnapshotKey"/> never loads the script; a scope that
    /// follows the system loads it to resolve the mode, without painting any token.
    /// </remarks>
    [Parameter]
    public LyraThemePreset? Preset { get; set; }

    /// <summary>
    /// A palette from <see cref="LyraThemePalettes"/> to paint this scope with. With a
    /// <see cref="Preset"/>, the theme keeps its shape and takes these colours
    /// (<see cref="LyraThemePreset.With(LyraThemePalette)"/>); without one, only the colours change and the shipped
    /// shape stays. Null keeps the preset's own palette.
    /// </summary>
    [Parameter]
    public LyraThemePalette? Palette { get; set; }

    /// <summary>
    /// A font from <see cref="LyraThemeFonts"/> for the text and the headings of this scope, laid over
    /// the theme's own. Null keeps the font the theme is drawn with.
    /// </summary>
    [Parameter]
    public LyraThemeFont? Font { get; set; }

    /// <summary>
    /// A backdrop from <see cref="LyraThemeBackdrops"/> to draw the <see cref="Preset"/> over, in place
    /// of its own (<see cref="LyraThemePreset.With(LyraThemeBackdrop)"/>); <see cref="LyraThemeBackdrops.None"/>
    /// leaves the plain page. Null keeps the theme's own backdrop. Every theme offers every backdrop of the catalogue
    /// (<see cref="LyraThemePresets.BackdropsFor"/>), Essentiel included; without a <see cref="Preset"/> the chosen backdrop is drawn over the default
    /// theme, the scope writing that backdrop's tokens alone.
    /// </summary>
    [Parameter]
    public LyraThemeBackdrop? Backdrop { get; set; }

    /// <summary>
    /// Whether a backdrop that moves (Givre, Trou noir) may move; true by default. False holds the
    /// field still (<c>data-lyra-backdrop-motion="off"</c>). A still backdrop ignores it, and a system
    /// set to reduce motion holds the field still whatever the value.
    /// </summary>
    [Parameter]
    public bool BackdropMotion { get; set; } = true;

    /// <summary>
    /// The <c>localStorage</c> key under which the scope keeps a snapshot of what it painted (mode,
    /// density, backdrop motion and both halves of its tokens), for <c>lyra-boot.js</c> to replay on
    /// the document before Blazor starts (<c>data-theme-snapshot-key</c> on that script). Null, the
    /// default, writes nothing. Give it to the one scope that paints the application.
    /// </summary>
    /// <remarks>
    /// The snapshot is rewritten whenever the look changes. When the scope paints for the first time,
    /// it takes over from the boot copy: the tokens <c>lyra-boot.js</c> laid on the document root and on
    /// this scope are removed, the root ones once the boot splash has left the page.
    /// </remarks>
    [Parameter]
    public string? SnapshotKey { get; set; }

    /// <summary>
    /// When <see cref="Preset"/>, <see cref="Palette"/>, <see cref="Font"/> or, with one of them set,
    /// <see cref="Appearance"/> changed, writes the resulting tokens on the scope through <c>lyra-theme.js</c>,
    /// or clears them when none of the three is set any more. Under <see cref="LyraAppearance.System"/>,
    /// the script also keeps <c>data-lyra-theme-resolved</c> on the system setting, and with a
    /// <see cref="SnapshotKey"/> it stores the snapshot of the look. The script is loaded on first use only.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_waiting || _disposed)
        {
            return;
        }

        // A scope disposed while a script was still loading stops after that step: the script was released on
        // arrival, so the steps that follow must not call it, nor load it again.
        var tokensChanged = await ApplyTokensAsync();
        if (_disposed)
        {
            return;
        }

        await SyncResolvedModeAsync();
        if (_disposed)
        {
            return;
        }

        await WriteSnapshotAsync();
        if (_disposed)
        {
            return;
        }

        await KeepBootCopyAsync();
        if (_disposed)
        {
            return;
        }

        await SyncCanvasAsync(tokensChanged);
        if (_disposed)
        {
            return;
        }

        await SyncDocumentRootAsync();
    }

    /// <summary>
    /// Decides, from the parameters of the first render, whether the scope follows the user's
    /// <see cref="LyraAppearanceState"/> (none of its seven appearance parameters written), then applies them.
    /// </summary>
    /// <param name="parameters">The parameters given by the renderer.</param>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_decided)
        {
            _decided = true;
            var hostControls = AppearanceFollower.Sets(parameters, nameof(Appearance), nameof(Density), nameof(Preset),
                nameof(Palette), nameof(Font), nameof(Backdrop), nameof(BackdropMotion));
            _shared = AppearanceFollower.Start(SharedAppearance, hostControls, () => InvokeAsync(() =>
            {
                FollowState();
                StateHasChanged();
            }));
        }

        return base.SetParametersAsync(parameters);
    }

    /// <summary>Following the state, waits for the preference before the first frame with content.</summary>
    protected override async Task OnInitializedAsync()
    {
        if (_shared is null)
        {
            return;
        }

        var loading = _shared.State.LoadAsync();
        if (!loading.IsCompleted)
        {
            _waiting = true;
            try
            {
                await loading;
            }
            finally
            {
                _waiting = false;
            }
        }
    }

    /// <summary>Following the state, takes the appearance from it.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        FollowState();
    }

    private void FollowState()
    {
        if (_shared?.State is not { } state)
        {
            return;
        }

        Appearance = state.Appearance;
        Density = state.Density;
        Preset = state.Preset;
        Palette = state.Palette;
        Font = state.Font;
        Backdrop = state.Backdrop;
        BackdropMotion = state.BackdropMotion;
    }

    /// <summary>Following the state, lays its text size and size of the controls on the document root.</summary>
    private async Task SyncDocumentRootAsync()
    {
        if (_shared?.State is not { } state)
        {
            return;
        }

        if (!_rootAttached)
        {
            state.DocumentRoot.Attach();
            _rootAttached = true;
        }

        await state.DocumentRoot.SyncAsync(state.TextSizeLevel, state.ControlSizeLevel);
    }

    /// <summary>The value of <c>data-lyra-theme</c>: the mode asked, or dark under a dark-only theme.</summary>
    private string AppearanceValue => EffectiveAppearance.ToString().ToLowerInvariant();

    /// <summary>
    /// The value of <c>data-lyra-theme-resolved</c> rendered with the markup: the mode itself when it is
    /// light or dark. Under <see cref="LyraAppearance.System"/> only the browser knows it, so the
    /// attribute is left out of the markup and <c>lyra-theme.js</c> writes it and follows the system.
    /// </summary>
    private string? ResolvedValue => EffectiveAppearance == LyraAppearance.System ? null : AppearanceValue;

    /// <summary>The snapshot key, or null when none is usable.</summary>
    private string? SnapshotStorageKey => string.IsNullOrWhiteSpace(SnapshotKey) ? null : SnapshotKey;

    /// <summary>The theme module, loaded on first use; null when the scope was disposed while it loaded (the module is released on arrival).</summary>
    private async Task<IJSObjectReference?> LoadThemeModuleAsync() =>
        _themeModule ??= await LyraScriptModule.ImportAsync(JavaScript, LyraModules.Theme, () => _disposed);

    /// <summary>Starts or stops following the system setting for <c>data-lyra-theme-resolved</c>.</summary>
    private async Task SyncResolvedModeAsync()
    {
        var follow = EffectiveAppearance == LyraAppearance.System;
        if (follow == _followingSystem)
        {
            return;
        }

        if (follow)
        {
            if (await LoadThemeModuleAsync() is not { } module)
            {
                return;
            }

            await module.InvokeVoidAsync("followSystem", _element);
        }
        else
        {
            // Light or dark: the markup carries the value again, the script only stops listening.
            await _themeModule!.InvokeVoidAsync("unfollowSystem", _element);
        }

        _followingSystem = follow;
    }

    /// <summary>Stores the snapshot of the look when a key is given and the look changed since the last one.</summary>
    private async Task WriteSnapshotAsync()
    {
        var key = SnapshotStorageKey;
        if (key is null)
        {
            return;
        }

        var shared = _shared?.State;
        var state = new SnapshotState(key, EffectiveAppearance, Density, BackdropMotion, Preset, Palette, Font, DrawnBackdrop,
            shared?.TextSizeLevel, shared?.ControlSizeLevel);
        if (state == _writtenSnapshot)
        {
            return;
        }

        var (light, dark) = Resolve();
        if (await LoadThemeModuleAsync() is not { } module)
        {
            return;
        }

        var density = Density.ToString().ToLowerInvariant();
        if (shared is null)
        {
            await module.InvokeVoidAsync("snapshot", _element, key, SnapshotVersion, AppearanceValue, density, BackdropMotion, light, dark);
        }
        else
        {
            // Following the state, the scope also owns the root levels: the boot copy lays them before the first paint.
            await module.InvokeVoidAsync("snapshot", _element, key, SnapshotVersion, AppearanceValue, density, BackdropMotion, light, dark,
                shared.TextSizeLevel, shared.ControlSizeLevel);
        }

        _writtenSnapshot = state;
    }

    /// <summary>
    /// The outermost scope keeps, beside the user's appearance preference in the browser cache of
    /// <see cref="LyraPreferences"/>, the boot copy of what it painted (attributes, both halves of the tokens,
    /// the two root levels), whenever that changed, for <c>lyra-boot.js</c> to lay before Blazor starts; it
    /// follows the state or its host binds it. Only once the preference was read: before, the look is not the user's.
    /// </summary>
    private async Task KeepBootCopyAsync()
    {
        if (Outer is not null || SharedAppearance is not { IsLoaded: true } state)
        {
            return;
        }

        var value = state.PreferenceValue;
        var kept = new BootCopyState(value, EffectiveAppearance, Density, BackdropMotion, Preset, Palette, Font, DrawnBackdrop);
        if (kept == _keptBootCopy)
        {
            return;
        }

        _keptBootCopy = kept;
        var (light, dark) = Resolve();
        var copy = new ThemeBootCopy(SnapshotVersion, value, AppearanceValue, Density.ToString().ToLowerInvariant(), BackdropMotion,
            light, dark, state.TextSizeLevel, state.ControlSizeLevel);
        await state.KeepBootCopyAsync(copy.ToJson());
    }

    /// <summary>What a boot copy was kept from (the preference covers the root levels); a change in any member keeps it again.</summary>
    private sealed record BootCopyState(
        string Value,
        LyraAppearance Appearance,
        LyraDensity Density,
        bool BackdropMotion,
        LyraThemePreset? Preset,
        LyraThemePalette? Palette,
        LyraThemeFont? Font,
        LyraThemeBackdrop? Backdrop);

    /// <summary>What a snapshot was written from; a change in any member writes it again.</summary>
    private sealed record SnapshotState(
        string Key,
        LyraAppearance Appearance,
        LyraDensity Density,
        bool BackdropMotion,
        LyraThemePreset? Preset,
        LyraThemePalette? Palette,
        LyraThemeFont? Font,
        LyraThemeBackdrop? Backdrop,
        int? TextSizeLevel,
        int? ControlSizeLevel);

    /// <summary>Writes or clears the tokens when the look changed; true when it did.</summary>
    private async Task<bool> ApplyTokensAsync()
    {
        var unchanged = ReferenceEquals(Preset, _appliedPreset) && ReferenceEquals(Palette, _appliedPalette) && ReferenceEquals(Font, _appliedFont)
            && ReferenceEquals(DrawnBackdrop, _appliedBackdrop);
        if (unchanged && ((Preset is null && Palette is null && Font is null) || EffectiveAppearance == _appliedAppearance))
        {
            return false;
        }

        if (await LoadThemeModuleAsync() is not { } module)
        {
            return false;
        }

        // The scope that keeps the snapshot takes over from the boot copy in the same call that paints it,
        // so no frame shows the scope between the two.
        // The outermost scope takes over the copy lyra-boot.js laid from the preference cache the same way.
        var handOver = SnapshotStorageKey is not null;
        var fromPreferences = Outer is null;
        var (light, dark) = Resolve();
        if (light is null || dark is null)
        {
            await module.InvokeVoidAsync("clear", _element, handOver, fromPreferences);
        }
        else
        {
            await module.InvokeVoidAsync("apply", _element, light, dark, AppearanceValue, handOver, fromPreferences);
        }

        _appliedPreset = Preset;
        _appliedPalette = Palette;
        _appliedFont = Font;
        _appliedBackdrop = DrawnBackdrop;
        _appliedAppearance = EffectiveAppearance;
        return true;
    }

    /// <summary>
    /// The backdrop the scope draws: <see cref="Backdrop"/> when the theme offers it, the one the preset
    /// carries otherwise (its own); without a preset, <see cref="LooseBackdrop"/>.
    /// </summary>
    private LyraThemeBackdrop? DrawnBackdrop => Preset is null ? LooseBackdrop : AppearanceChoices.EffectiveBackdrop(Preset, Backdrop);

    /// <summary>
    /// Without a preset, the default theme is the stylesheet's own (Essentiel): a <see cref="Backdrop"/> other
    /// than its own is drawn by writing that backdrop's tokens alone, so the host's own token overrides stay;
    /// null when no backdrop is chosen or the chosen one is the default theme's.
    /// </summary>
    /// <remarks>Read only where no preset is drawn (<see cref="DrawnBackdrop"/>, the colours and the canvas without <see cref="DrawnPreset"/>).</remarks>
    private LyraThemeBackdrop? LooseBackdrop =>
        Backdrop is null ? null : OtherThanTheDefaultTheme(AppearanceChoices.EffectiveBackdrop(null, Backdrop));

    private static LyraThemeBackdrop? OtherThanTheDefaultTheme(LyraThemeBackdrop backdrop) =>
        ReferenceEquals(backdrop, AppearanceChoices.EffectivePreset(null).Backdrop) ? null : backdrop;

    /// <summary>The preset as the scope draws it, over <see cref="DrawnBackdrop"/>; null without a preset.</summary>
    private LyraThemePreset? DrawnPreset => Preset?.With(DrawnBackdrop!);

    /// <summary>
    /// The script of the field a backdrop draws on a canvas rather than in CSS (`--lyra-scope-canvas`,
    /// Trou noir's black hole through `lyra-black-hole.js`), or null for every other one. The script reads
    /// the kind of the mode drawn (black-hole, white-hole) from the scope's tokens, so a change of mode
    /// only repaints. The canvas element is keyed by this script: a canvas keeps the first kind of context it
    /// gave (WebGL for Trou noir, 2D for the pixel stars of Octet), so another canvas backdrop gets a canvas of its own.
    /// </summary>
    private string? CanvasField => BackdropCatalog.CanvasScriptFor(
        (DrawnPreset?.Shape ?? LooseBackdrop?.Shape)?.GetValueOrDefault("--lyra-scope-canvas"));

    /// <summary>
    /// Starts the canvas field when the theme asks for one, restarts it when the motion setting
    /// changes, repaints it with the new colours when the tokens changed, and stops it when the theme
    /// no longer asks. While it draws, the scope drops the CSS field it replaces
    /// (`lyra-theme-scope--canvas`); without WebGL the CSS field stays. A render that comes while a
    /// previous one is still talking to the script (draws in a row) does not run alongside it: the
    /// running pass goes round once more and syncs the latest parameters, so the old script is swept
    /// and disposed once.
    /// </summary>
    private async Task SyncCanvasAsync(bool tokensChanged)
    {
        _canvasTokensChanged |= tokensChanged;
        if (_canvasSyncing)
        {
            _canvasSyncAgain = true;
            return;
        }

        _canvasSyncing = true;
        try
        {
            do
            {
                _canvasSyncAgain = false;
                var changed = _canvasTokensChanged;
                _canvasTokensChanged = false;
                await SyncCanvasOnceAsync(changed);
            }
            while (_canvasSyncAgain && !_disposed);
        }
        finally
        {
            _canvasSyncing = false;
        }
    }

    private async Task SyncCanvasOnceAsync(bool tokensChanged)
    {
        var script = CanvasField;
        if (script is null)
        {
            if (_canvasRunning)
            {
                // The canvas is already out of the page, so it cannot be named: the module stops every
                // canvas it draws that the page dropped (a still field has no loop that would notice).
                await _canvasModule!.InvokeVoidAsync("sweep");
                _canvasRunning = false;
                _canvasDrawn = false;
                StateHasChanged();
            }

            return;
        }

        if (_canvasModule is not null && _canvasScript != script)
        {
            // Another canvas backdrop draws on a new canvas (the element is keyed by its script), so the old one
            // is already out of the page and cannot be named: the previous script stops every canvas it draws
            // that the page dropped.
            await _canvasModule.InvokeVoidAsync("sweep");
            await _canvasModule.DisposeAsync();
            _canvasModule = null;
            _canvasRunning = false;
        }

        _canvasScript = script;
        _canvasModule ??= await LyraScriptModule.ImportAsync(JavaScript, script, () => _disposed);
        if (_canvasModule is null)
        {
            // Disposed while the script loaded: it was released on arrival.
            return;
        }

        if (!_canvasRunning || _canvasMotion != BackdropMotion)
        {
            var drawn = await _canvasModule.InvokeAsync<bool>("start", _canvas, _element, BackdropMotion);
            _canvasRunning = true;
            _canvasMotion = BackdropMotion;
            if (drawn != _canvasDrawn)
            {
                _canvasDrawn = drawn;
                StateHasChanged();
            }
        }
        else if (tokensChanged)
        {
            await _canvasModule.InvokeVoidAsync("refresh", _canvas);
        }
    }

    /// <summary>
    /// The mode the scope is drawn in: <see cref="Appearance"/>, except under a theme that is only ever
    /// dark (<see cref="LyraThemePreset.DarkOnly"/>), which draws its dark half whatever the mode asked.
    /// </summary>
    internal LyraAppearance EffectiveAppearance => Preset?.FixedAppearance ?? Appearance;

    private (IReadOnlyDictionary<string, string>? Light, IReadOnlyDictionary<string, string>? Dark) Resolve()
    {
        var (light, dark) = ResolveColours();
        if (Font is null)
        {
            return (light, dark);
        }

        return (WithFont(light), WithFont(dark));
    }

    /// <summary>The chosen font sets the text and the headings, over whatever the theme said.</summary>
    private Dictionary<string, string> WithFont(IReadOnlyDictionary<string, string>? tokens)
    {
        var merged = tokens is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(tokens, StringComparer.Ordinal);
        merged["--lyra-font-family"] = Font!.Family;
        merged["--lyra-heading-font-family"] = Font.Family;
        return merged;
    }

    private (IReadOnlyDictionary<string, string>? Light, IReadOnlyDictionary<string, string>? Dark) ResolveColours()
    {
        if (DrawnPreset is { } drawn)
        {
            var painted = Palette is null ? drawn : drawn.With(Palette);
            return (painted.Light, painted.Dark);
        }

        if (LooseBackdrop is { } backdrop)
        {
            var light = LyraThemePreset.Merge(Palette?.Light ?? new Dictionary<string, string>(StringComparer.Ordinal), backdrop.Shape);
            var dark = LyraThemePreset.Merge(
                LyraThemePreset.Merge(Palette?.Dark ?? new Dictionary<string, string>(StringComparer.Ordinal), backdrop.Shape),
                backdrop.DarkShape);
            return (light, dark);
        }

        return Palette is null ? (null, null) : (Palette.Light, Palette.Dark);
    }

    /// <summary>Clears the tokens written on the scope, stops following the system and releases the theme and canvas scripts, if they were loaded.</summary>
    public async ValueTask DisposeAsync()
    {
        // Several releases in turn: the limit is that of the whole disposal, not of each of them.
        _ = await ScriptCall.WithinLimitAsync(DisposeScriptsAsync);
        GC.SuppressFinalize(this);
    }

    private async Task DisposeScriptsAsync()
    {
        _disposed = true;
        _shared?.Dispose();
        if (_rootAttached)
        {
            await _shared!.State.DocumentRoot.DetachAsync();
        }

        if (_canvasModule is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _canvasModule.InvokeVoidAsync("stop", _canvas);
                await _canvasModule.DisposeAsync();
            });
        }

        if (_themeModule is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _themeModule.InvokeVoidAsync("clear", _element);
                if (_followingSystem)
                {
                    await _themeModule.InvokeVoidAsync("unfollowSystem", _element);
                }

                await _themeModule.DisposeAsync();
            });
        }
    }
}
