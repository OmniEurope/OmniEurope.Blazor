using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The user's appearance (mode, theme, palette, font, backdrop, density, backdrop motion, text size, size of the
/// controls, content width), kept as one user preference through <see cref="LyraPreferences"/>, under
/// <see cref="PreferenceKey"/>. Registered as scoped by <c>AddLyraEuropaBlazor</c>.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="LyraThemeScope"/>, <see cref="LyraAppearanceWindow"/>, <see cref="LyraAppearanceSettings"/>,
/// <see cref="LyraAppMenu"/> and the outermost <see cref="LyraMain"/> follow this state on their own
/// when the host does not control them (see each component), so an application needs no appearance
/// service of its own: a change made in the window repaints the scope and is kept, and a change that
/// arrives from the host's <see cref="ILyraPreferenceStore"/> (another device) or from another tab
/// repaints the page without any action.
/// </para>
/// <para>
/// The defaults are the parameter defaults of those components: system mode, the shipped theme,
/// the theme's own backdrop, comfortable density, a moving backdrop, levels 5 and the host's centred column. The preference is
/// JSON with the enumerations and the catalogue entries (<see cref="LyraThemePresets"/>,
/// <see cref="LyraThemePalettes"/>, <see cref="LyraThemeFonts"/>, <see cref="LyraThemeBackdrops"/>) by name; a name the catalogue does not
/// hold, or a level out of 1 to 10, keeps that setting's default. A theme, palette, font or backdrop built by the
/// host holds for the session but reads back as the default.
/// </para>
/// <para>
/// While the page is prerendered, <see cref="LyraPreferences"/> reads the store directly, so a host with a
/// store renders the user's look from the first byte (the attributes of the scope; the tokens follow
/// with the script, and the snapshot of <see cref="LyraThemeScope.SnapshotKey"/> covers the first paint).
/// </para>
/// </remarks>
public sealed class LyraAppearanceState : IDisposable
{
    /// <summary>The key of the preference that holds the appearance.</summary>
    public const string PreferenceKey = "omni.appearance";

    private readonly LyraPreferences _preferences;
    private readonly ILogger<LyraAppearanceState> _logger;
    private readonly Lock _gate = new();
    private AppearanceLook _look = AppearanceLook.Default;
    private Task? _loading;
    private int _localChanges;
    private int _batches;
    private bool _writePending;

    internal LyraAppearanceState(LyraPreferences preferences, IJSRuntime javaScript, ILogger<LyraAppearanceState> logger)
    {
        _preferences = preferences;
        _logger = logger;
        DocumentRoot = new AppearanceDocumentRoot(javaScript, logger);
        _preferences.Changed += OnPreferenceChangedAsync;
    }

    /// <summary>Where the components that follow the state log what they could not apply.</summary>
    internal ILogger Logger => _logger;

    /// <summary>
    /// Raised after any setting changed: set here, loaded, or received from the store or another tab. It
    /// may be raised off the renderer's thread; a component handler marshals its work with <c>InvokeAsync</c>.
    /// </summary>
    public event Action? Changed;

    /// <summary>Light, dark, or following the system; <see cref="LyraAppearance.System"/> by default.</summary>
    public LyraAppearance Appearance => _look.Appearance;

    /// <summary>The theme, or null for the shipped one.</summary>
    public LyraThemePreset? Preset => _look.Preset;

    /// <summary>The palette, or null for the theme's own.</summary>
    public LyraThemePalette? Palette => _look.Palette;

    /// <summary>The font, or null for the one the theme is drawn with.</summary>
    public LyraThemeFont? Font => _look.Font;

    /// <summary>The backdrop, or null for the theme's own (<see cref="LyraThemePresets.DefaultBackdropFor"/>).</summary>
    public LyraThemeBackdrop? Backdrop => _look.Backdrop;

    /// <summary>The density; <see cref="LyraDensity.Comfortable"/> by default.</summary>
    public LyraDensity Density => _look.Density;

    /// <summary>Whether a theme that moves its colour field may move it; true by default.</summary>
    public bool BackdropMotion => _look.BackdropMotion;

    /// <summary>Text size, 1 to 10 with 5 as drawn, the default.</summary>
    public int TextSizeLevel => _look.TextSizeLevel;

    /// <summary>Size of the controls, 1 to 10 with 5 as drawn, the default.</summary>
    public int ControlSizeLevel => _look.ControlSizeLevel;

    /// <summary>Whether the page content takes the whole width rather than the host's centred column; false by default.</summary>
    public bool FullWidth => _look.FullWidth;

    /// <summary>The root attributes of the text and control sizes, applied while a scope follows the state.</summary>
    internal AppearanceDocumentRoot DocumentRoot { get; }

    /// <summary>Whether the first read of the preference is over (<see cref="LoadAsync"/>): the settings are the user's, or the defaults when none is kept.</summary>
    internal bool IsLoaded
    {
        get
        {
            lock (_gate)
            {
                return _loading is { IsCompletedSuccessfully: true };
            }
        }
    }

    /// <summary>The JSON of the preference for the current look, as it is written: what a boot copy is drawn for.</summary>
    internal string PreferenceValue => PreferenceJson.Serialize(_look.ToPreference());

    /// <summary>
    /// Keeps the boot copy of what the outermost <see cref="LyraThemeScope"/> painted beside the preference in
    /// the browser cache (see <see cref="LyraPreferences"/>), for <c>lyra-boot.js</c>. A browser or a cache
    /// that refuses is logged: the next boot then shows the attributes the preference gives on its own.
    /// </summary>
    internal async Task KeepBootCopyAsync(string bootCopy)
    {
        try
        {
            // A lost circuit means the page is gone, and nobody will boot it again from this circuit.
            _ = await ScriptCall.RunAsync(() => _preferences.AttachBootCopyAsync(PreferenceKey, bootCopy));
        }
        catch (ObjectDisposedException exception) when (_preferences.Ended)
        {
            _logger.LogDebug(exception, "The page closed while the boot copy of the appearance was kept.");
        }
        catch (Exception exception) when (exception is JSException or ObjectDisposedException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "The boot copy of the appearance could not be kept; the next page load starts from the preference alone.");
        }
    }

    /// <summary>
    /// Reads the preference once per scope (the components that follow the state call it); later calls
    /// return the same task. A preference that cannot be read keeps the defaults, and a change made
    /// before the read ends is not overwritten by it.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting; the read itself goes on.</param>
    /// <returns>A task that completes once the preference is read.</returns>
    public Task LoadAsync(CancellationToken cancellationToken = default)
    {
        // The task is published before the read starts: a component rendered by the change the read
        // raises asks again and waits for the same read instead of starting a second one.
        TaskCompletionSource? started = null;
        Task loading;
        lock (_gate)
        {
            if (_loading is null)
            {
                started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _loading = started.Task;
            }

            loading = _loading;
        }

        if (started is not null)
        {
            _ = CompleteLoadAsync(started);
        }

        return loading.WaitAsync(cancellationToken);
    }

    /// <summary>Sets the mode.</summary>
    /// <param name="appearance">A defined <see cref="LyraAppearance"/>.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetAppearanceAsync(LyraAppearance appearance)
    {
        Defined(appearance);
        return UpdateAsync(look => look with { Appearance = appearance });
    }

    /// <summary>Sets the theme; a new theme drops the palette, the font and the backdrop chosen for the previous one.</summary>
    /// <param name="preset">The theme, or null for the shipped one.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetPresetAsync(LyraThemePreset? preset) =>
        UpdateAsync(look => Equals(look.Preset, preset) ? look : look with { Preset = preset, Palette = null, Font = null, Backdrop = null });

    /// <summary>Sets the palette.</summary>
    /// <param name="palette">The palette, or null for the theme's own.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetPaletteAsync(LyraThemePalette? palette) => UpdateAsync(look => look with { Palette = palette });

    /// <summary>Sets the font.</summary>
    /// <param name="font">The font, or null for the theme's own.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetFontAsync(LyraThemeFont? font) => UpdateAsync(look => look with { Font = font });

    /// <summary>Sets the backdrop the theme is drawn over.</summary>
    /// <param name="backdrop">The backdrop, or null for the theme's own.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetBackdropAsync(LyraThemeBackdrop? backdrop) => UpdateAsync(look => look with { Backdrop = backdrop });

    /// <summary>Sets the density.</summary>
    /// <param name="density">A defined <see cref="LyraDensity"/>.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetDensityAsync(LyraDensity density)
    {
        Defined(density);
        return UpdateAsync(look => look with { Density = density });
    }

    /// <summary>Lets a theme move its colour field, or holds it still.</summary>
    /// <param name="moves">Whether the field may move.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetBackdropMotionAsync(bool moves) => UpdateAsync(look => look with { BackdropMotion = moves });

    /// <summary>Sets the text size.</summary>
    /// <param name="level">The level, brought within 1 to 10.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetTextSizeLevelAsync(int level) => UpdateAsync(look => look with { TextSizeLevel = AppearanceLook.Clamp(level) });

    /// <summary>Sets the size of the controls.</summary>
    /// <param name="level">The level, brought within 1 to 10.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetControlSizeLevelAsync(int level) => UpdateAsync(look => look with { ControlSizeLevel = AppearanceLook.Clamp(level) });

    /// <summary>Sets the content width.</summary>
    /// <param name="fullWidth">True for the whole width, false for the host's centred column.</param>
    /// <returns>A task that completes once the preference is written.</returns>
    public Task SetFullWidthAsync(bool fullWidth) => UpdateAsync(look => look with { FullWidth = fullWidth });

    /// <summary>Stops following the preferences.</summary>
    public void Dispose() => _preferences.Changed -= OnPreferenceChangedAsync;

    private async Task CompleteLoadAsync(TaskCompletionSource started)
    {
        try
        {
            await LoadCoreAsync();
            started.SetResult();
        }
        catch (OperationCanceledException)
        {
            // The scope ended during the read: the defaults stay.
            started.SetResult();
        }
        catch (Exception exception)
        {
            // Anything else is a fault the components that wait for the read must see.
            started.SetException(exception);
        }
    }

    private async Task LoadCoreAsync()
    {
        var changesBefore = Volatile.Read(ref _localChanges);
        AppearancePreference? stored;
        try
        {
            ScriptCallOutcome outcome;
            (outcome, stored) = await ScriptCall.RunAsync(() => _preferences.GetAsync<AppearancePreference>(PreferenceKey), null);
            if (outcome == ScriptCallOutcome.PageGone)
            {
                // A lost circuit leaves no page to paint.
                return;
            }
        }
        catch (ObjectDisposedException exception) when (_preferences.Ended)
        {
            _logger.LogDebug(exception, "The page closed while the appearance preference was read.");
            return;
        }
        catch (Exception exception) when (exception is JSException or ObjectDisposedException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "The appearance preference could not be read; the default appearance is kept.");
            return;
        }

        if (stored is not null && Volatile.Read(ref _localChanges) == changesBefore)
        {
            Apply(AppearanceLook.From(stored));
        }
    }

    private async Task UpdateAsync(Func<AppearanceLook, AppearanceLook> change)
    {
        AppearanceLook after;
        lock (_gate)
        {
            var before = _look;
            after = change(before);
            if (after == before)
            {
                return;
            }

            _look = after;
            _localChanges++;
        }

        Changed?.Invoke();
        lock (_gate)
        {
            if (_batches > 0)
            {
                _writePending = true;
                return;
            }
        }

        await WriteAsync(after);
    }

    /// <summary>
    /// Runs a change of several settings (a window's Restore or Reset all, a random look) so that the
    /// preference is written once at its end, with the look it leaves, instead of once per setting: the
    /// store, the other tabs and the other devices never see an intermediate look.
    /// </summary>
    internal async Task BatchAsync(Func<Task> change)
    {
        lock (_gate)
        {
            _batches++;
        }

        try
        {
            await change();
        }
        finally
        {
            AppearanceLook? after = null;
            lock (_gate)
            {
                if (--_batches == 0 && _writePending)
                {
                    _writePending = false;
                    after = _look;
                }
            }

            if (after is { } look)
            {
                await WriteAsync(look);
            }
        }
    }

    private async Task WriteAsync(AppearanceLook look)
    {
        try
        {
            // A lost circuit leaves nobody to see the look, and the store was not reached.
            _ = await ScriptCall.RunAsync(() => _preferences.SetAsync(PreferenceKey, look.ToPreference()));
        }
        catch (ObjectDisposedException exception) when (_preferences.Ended)
        {
            _logger.LogDebug(exception, "The page closed while the appearance preference was saved.");
        }
        catch (Exception exception) when (exception is JSException or ObjectDisposedException or InvalidOperationException)
        {
            // The look stays applied for this session, as LoadAsync keeps the defaults when it cannot read:
            // a click must not fail because the browser or the store refused the write.
            _logger.LogWarning(exception, "The appearance preference could not be saved; the look stays applied for this session.");
        }
    }

    /// <summary>A value written elsewhere: by the store (another device) or by another tab.</summary>
    private Task OnPreferenceChangedAsync(LyraPreferenceChangedEventArgs change)
    {
        // A local write is this state's own, already applied.
        if (change.Key == PreferenceKey && change.Origin != LyraPreferenceChangeOrigin.Local)
        {
            Apply(AppearanceLook.Parse(change.Value));
        }

        return Task.CompletedTask;
    }

    private void Apply(AppearanceLook look)
    {
        lock (_gate)
        {
            if (look == _look)
            {
                return;
            }

            _look = look;
        }

        Changed?.Invoke();
    }

    private static void Defined<T>(T value)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, $"{typeof(T).Name} has no such value.");
        }
    }
}
