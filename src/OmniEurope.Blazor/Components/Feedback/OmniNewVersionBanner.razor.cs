using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace OmniEurope.Blazor.Components;

/// <summary>
/// The "a new version is available" banner: tells a running tab that a newer build of its application is deployed,
/// and reloads it on that build at once when the reader presses its button, or on its own at the first safe moment
/// with <see cref="AutoReload"/>. When the application registers its release notes (<c>AddOmniEuropeReleaseNotes</c>),
/// the first load of a new version shows a success alert and a small "what's new" window, once per version. Place it
/// once in the layout.
/// </summary>
/// <remarks>
/// <para>
/// The banner reads <see cref="VersionUrl"/> on its first interactive render, then every <see cref="CheckInterval"/>
/// while the tab is visible, and again at once when the tab comes back to the foreground or online, or when the
/// browser finds a new service worker. Every read asks the network (<c>cache: 'no-store'</c>). The first version
/// that differs from <see cref="CurrentVersion"/> shows the banner, with its button, in the same render; the reads
/// then stop. A failed read (offline, a file being replaced) is not a new version.
/// </para>
/// <para>
/// The button asks the service worker in control to answer the reload, and the requests of the page it creates, from
/// the network, then reloads as soon as the worker answers; the worker imports
/// the package script <c>omni-new-version-worker.js</c> for that (see the feedback components guide).
/// Without a service worker the page simply reloads. Until the script runs (prerendering, a static page, a lost
/// circuit) nothing is drawn and nothing is thrown.
/// </para>
/// <para>
/// The safe moment of <see cref="AutoReload"/>: nothing unsaved. A field (input, text area, list, editable content)
/// the reader typed into is unsaved, whatever was submitted meanwhile (a form submission does not prove the save: a
/// validation error, a failed save), and even once taken out of the page (a wizard step not shown, a section collapsed:
/// its value often waits in the model). It is forgotten only when its value, in the page, comes back to the one it had
/// (a save that empties the form), when a navigation of the application finds it out of the page, or when the host
/// calls <see cref="MarkSavedAsync"/>. Everything is unsaved while the host sets <see cref="HoldReload"/>; a hold set
/// on the server reaches the page one render later, a short window in which an attempt already started may still
/// reload. Input is tracked from the first interactive render, so
/// <see cref="AutoReload"/> turned on later still sees it. The banner asks again on every occasion where the reader
/// may have finished (a form submitted, the focus leaving a field, the tab hidden or shown, a navigation,
/// <see cref="HoldReload"/> going back to false) and every ten seconds; the script checks and reloads in one call, the
/// first time nothing is unsaved. Meanwhile the banner and its button stay, so the reader can reload when they choose.
/// </para>
/// </remarks>
public partial class OmniNewVersionBanner : IAsyncDisposable
{
    private readonly string _watchId = Guid.NewGuid().ToString("N");
    private IJSObjectReference? _module;
    private DotNetObjectReference<NewVersionInteropBridge>? _bridge;
    private IReadOnlyList<OmniReleaseNote> _whatsNew = [];
    private bool _whatsNewOpen;
    private bool _updatedDismissed;
    private bool _reloading;
    private bool _attempting;
    private bool _armed;
    private bool _held;
    private bool _disposed;
    private bool _listening;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    /// <summary>
    /// The version this tab runs, typically the informational version of the application's assembly. A read of
    /// <see cref="VersionUrl"/> that gives another one shows the banner. Required; blank is refused.
    /// </summary>
    [Parameter, EditorRequired]
    public string CurrentVersion { get; set; } = string.Empty;

    /// <summary>
    /// The address that gives the deployed version, relative to the page's base address or absolute, for example
    /// <c>version.json</c> or <c>appsettings.json</c>. Required; blank is refused.
    /// </summary>
    [Parameter, EditorRequired]
    public string VersionUrl { get; set; } = string.Empty;

    /// <summary>
    /// The dotted path of the version in the JSON object <see cref="VersionUrl"/> returns, <c>version</c> by
    /// default (<c>App.Version</c> for an <c>appsettings.json</c> section). Null or blank takes the whole body: a
    /// JSON string, or plain text.
    /// </summary>
    [Parameter]
    public string? VersionProperty { get; set; } = "version";

    /// <summary>
    /// How often the version is read while the tab is visible, one minute by default; at least one second. The
    /// first read happens on the first render, whatever the interval.
    /// </summary>
    [Parameter]
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Whether a newer version reloads the tab on its own at the first safe moment (nothing unsaved, see the remarks)
    /// rather than waiting for the reader to press the button. False by default.
    /// </summary>
    [Parameter]
    public bool AutoReload { get; set; }

    /// <summary>
    /// Set by the host while it holds work that is not saved and that no field shows (a drawing, a list being
    /// reordered): <see cref="AutoReload"/> waits until it is false again. False by default.
    /// </summary>
    [Parameter]
    public bool HoldReload { get; set; }

    /// <summary>The title of the banner; null or blank takes the localized "A new version is available".</summary>
    [Parameter]
    public string? Title { get; set; }

    /// <summary>The sentence under the title; null or blank takes the localized invitation to reload.</summary>
    [Parameter]
    public string? Message { get; set; }

    /// <summary>The text of the button; null or blank takes the localized "Reload".</summary>
    [Parameter]
    public string? ReloadLabel { get; set; }

    /// <summary>Raised once, with the deployed version, when the banner appears.</summary>
    [Parameter]
    public EventCallback<string> OnNewVersion { get; set; }

    /// <summary>The deployed version once a newer one has been found; null until then.</summary>
    public string? DeployedVersion { get; private set; }

    /// <summary>
    /// The version this tab runs when it is the first load of it in this browser after another one, with release notes
    /// registered: the success alert and the "what's new" window then show. Null otherwise.
    /// </summary>
    public string? UpdatedTo { get; private set; }

    private string EffectiveTitle => LocalizeOr(Title, "NewVersionTitle");

    private string EffectiveMessage => LocalizeOr(Message, "NewVersionMessage");

    private string EffectiveReloadLabel => LocalizeOr(ReloadLabel, "NewVersionReload");

    private string UpdatedTitle => string.Format(CultureInfo.CurrentCulture, Localize("WhatsNewUpdated"), UpdatedTo);

    /// <summary>Refuses a blank <see cref="CurrentVersion"/> or <see cref="VersionUrl"/>, and an interval under one second.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentException.ThrowIfNullOrWhiteSpace(CurrentVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(VersionUrl);
        ArgumentOutOfRangeException.ThrowIfLessThan(CheckInterval, TimeSpan.FromSeconds(1));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(CheckInterval, TimeSpan.FromMilliseconds(int.MaxValue));
    }

    /// <summary>
    /// Tells the script when the host's hold changes, arms the automatic reload when <see cref="AutoReload"/> turns on
    /// after a newer version was found, and takes a released hold as a safe moment to try: the reload may follow at once.
    /// </summary>
    /// <returns>A task that completes once the attempt, if any, is done.</returns>
    protected override async Task OnParametersSetAsync()
    {
        var released = _held && !HoldReload;
        var changed = _held != HoldReload;
        _held = HoldReload;
        if (changed && _module is { } module)
        {
            _ = await ScriptCall.RunAsync(async () => await module.InvokeVoidAsync("holdReload", _watchId, HoldReload), () => _disposed);
        }

        if (AutoReload && !_armed && DeployedVersion is not null)
        {
            await ArmAsync();
        }
        else if (released)
        {
            await TryAutoReloadAsync();
        }
    }

    /// <summary>
    /// Loads the script on the first interactive render, starts the watch, whose first read is immediate, and shows
    /// what is new when this is the first load of a new version.
    /// </summary>
    /// <param name="firstRender">True on the first render of the component.</param>
    /// <returns>A task that completes once the watch has started; a lost circuit is ignored.</returns>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        // A lost circuit ends the call here: the circuit is gone, and the page with it.
        _ = await ScriptCall.RunAsync(async () =>
        {
            _module = await OmniScriptModule.ImportAsync(JavaScript, OmniModules.NewVersion, () => _disposed);
            if (_module is null)
            {
                return;
            }

            // Tracked whatever AutoReload says now: the host may turn it on later, and the input typed before counts.
            await _module.InvokeVoidAsync("trackInput");
            if (HoldReload)
            {
                await _module.InvokeVoidAsync("holdReload", _watchId, true);
            }

            Navigation.LocationChanged += OnLocationChanged;
            _listening = true;

            _bridge = DotNetObjectReference.Create(new NewVersionInteropBridge(ShowAsync, TryAutoReloadAsync));
            await _module.InvokeVoidAsync(
                "watch", _watchId, _bridge, VersionUrl, VersionProperty, CurrentVersion, (int)CheckInterval.TotalMilliseconds);
            await ShowWhatsNewAsync(_module);
        });
    }

    // The first load of a version other than the one this browser ran last: the success alert, and the window of the
    // entries the reader has not seen. Only with release notes registered; a first visit records the version silently.
    private async Task ShowWhatsNewAsync(IJSObjectReference module)
    {
        if (Services.GetService<OmniReleaseNotes>() is not { } releaseNotes)
        {
            return;
        }

        var previous = await module.InvokeAsync<string?>("rememberVersion", CurrentVersion);
        if (previous is null || OmniReleaseInfo.SameVersion(previous, CurrentVersion) || _disposed)
        {
            return;
        }

        var notes = await releaseNotes.GetAsync();
        _whatsNew = notes.EntriesSince(previous);
        _whatsNewOpen = _whatsNew.Count > 0;
        UpdatedTo = CurrentVersion;
        await InvokeAsync(StateHasChanged);
    }

    // Called by the script with the first deployed version that differs from the running one.
    private async Task ShowAsync(string version)
    {
        if (DeployedVersion is not null || _disposed)
        {
            return;
        }

        DeployedVersion = version;
        await InvokeAsync(StateHasChanged);
        await OnNewVersion.InvokeAsync(version);
        if (AutoReload && !_armed)
        {
            await ArmAsync();
        }
    }

    // From now on the script reports every safe moment; the first one is now.
    private async Task ArmAsync()
    {
        if (_module is not { } module || _disposed)
        {
            return;
        }

        _armed = true;
        _ = await ScriptCall.RunAsync(async () => await module.InvokeVoidAsync("armAutoReload", _watchId, _bridge), () => _disposed);
        await TryAutoReloadAsync();
    }

    // The safe moment: a newer version found, automatic reload asked, nothing held by the host, and the script, in one
    // call, finds no unsaved field (and no hold) before it reloads. One attempt at a time: the flag is set before the
    // first await, so a second signal arriving meanwhile returns at once.
    private async Task TryAutoReloadAsync()
    {
        if (!AutoReload || HoldReload || DeployedVersion is null || _reloading || _attempting || _disposed || _module is not { } module)
        {
            return;
        }

        _attempting = true;
        try
        {
            var (outcome, leaving) = await ScriptCall.RunAsync(async () => await module.InvokeAsync<bool>("reloadIfClean"), false);
            if (outcome == ScriptCallOutcome.Completed && leaving)
            {
                _reloading = true;
                // The button shows it is busy until the page goes, as after a click.
                await InvokeAsync(StateHasChanged);
            }
        }
        finally
        {
            _attempting = false;
        }
    }

    // Busy from the click until the page goes away; a lost circuit means the page is going anyway. The banner shows
    // only once the script has reported a version, so the module is there.
    private async Task ReloadAsync()
    {
        _reloading = true;
        var module = _module!;
        _ = await ScriptCall.RunAsync(async () => await module.InvokeVoidAsync("reload"));
    }

    // A navigation of the application leaves the page: the typed fields no longer in it go with it (forgetDetached),
    // a field still in it (the layout's search box, a form kept through a change of address) stays. Then a safe moment
    // to try. The router's render, which takes the old page's fields out, is applied before this call reaches the page.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        if (_module is { } module && !_disposed)
        {
            _ = InvokeAsync(async () =>
            {
                _ = await ScriptCall.RunAsync(async () => await module.InvokeVoidAsync("forgetDetached"), () => _disposed);
                await TryAutoReloadAsync();
            });
        }
    }

    /// <summary>
    /// Tells the banner that everything the reader typed so far is saved, fields out of the page included (a wizard
    /// finished, a dialog's list stored, a save made by a button outside any form): they no longer hold the automatic
    /// reload, which is tried at once. Call it after the save succeeded, never before. Typing again counts again.
    /// </summary>
    /// <returns>A task that completes once the script has forgotten the fields and the attempt, if any, is done.</returns>
    public async Task MarkSavedAsync()
    {
        if (_module is not { } module || _disposed)
        {
            return;
        }

        _ = await ScriptCall.RunAsync(async () => await module.InvokeVoidAsync("clearUnsaved"), () => _disposed);
        await TryAutoReloadAsync();
    }

    private void OpenWhatsNew() => _whatsNewOpen = true;

    private void CloseWhatsNew() => _whatsNewOpen = false;

    private void SetWhatsNewOpen(bool open) => _whatsNewOpen = open;

    private void DismissUpdated() => _updatedDismissed = true;

    /// <summary>Stops the watch and releases the script.</summary>
    /// <returns>A task that completes once the script is released; a lost circuit is ignored.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_listening)
        {
            Navigation.LocationChanged -= OnLocationChanged;
        }

        if (_module is not null)
        {
            var module = _module;
            _ = await ScriptCall.ReleaseAsync(() => module.InvokeVoidAsync("stop", _watchId).AsTask());
            _ = await ScriptCall.ReleaseAsync(() => module.DisposeAsync().AsTask());
        }

        _bridge?.Dispose();
        GC.SuppressFinalize(this);
    }
}
