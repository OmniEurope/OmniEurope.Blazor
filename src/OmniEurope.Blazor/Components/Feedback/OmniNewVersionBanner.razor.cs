using Microsoft.JSInterop;

namespace OmniEurope.Blazor.Components;

/// <summary>
/// The "a new version is available" banner: tells a running tab that a newer build of its application is deployed,
/// and reloads it on that build at once when the reader presses its button. Place it once in the layout.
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
/// </remarks>
public partial class OmniNewVersionBanner : IAsyncDisposable
{
    private readonly string _watchId = Guid.NewGuid().ToString("N");
    private IJSObjectReference? _module;
    private DotNetObjectReference<NewVersionInteropBridge>? _bridge;
    private bool _reloading;
    private bool _disposed;

    [Inject]
    private IJSRuntime JavaScript { get; set; } = default!;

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

    private string EffectiveTitle => LocalizeOr(Title, "NewVersionTitle");

    private string EffectiveMessage => LocalizeOr(Message, "NewVersionMessage");

    private string EffectiveReloadLabel => LocalizeOr(ReloadLabel, "NewVersionReload");

    /// <summary>Refuses a blank <see cref="CurrentVersion"/> or <see cref="VersionUrl"/>, and an interval under one second.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentException.ThrowIfNullOrWhiteSpace(CurrentVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(VersionUrl);
        ArgumentOutOfRangeException.ThrowIfLessThan(CheckInterval, TimeSpan.FromSeconds(1));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(CheckInterval, TimeSpan.FromMilliseconds(int.MaxValue));
    }

    /// <summary>Loads the script on the first interactive render and starts the watch, whose first read is immediate.</summary>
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

            _bridge = DotNetObjectReference.Create(new NewVersionInteropBridge(ShowAsync));
            await _module.InvokeVoidAsync(
                "watch", _watchId, _bridge, VersionUrl, VersionProperty, CurrentVersion, (int)CheckInterval.TotalMilliseconds);
        });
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
    }

    // Busy from the click until the page goes away; a lost circuit means the page is going anyway. The banner shows
    // only once the script has reported a version, so the module is there.
    private async Task ReloadAsync()
    {
        _reloading = true;
        var module = _module!;
        _ = await ScriptCall.RunAsync(async () => await module.InvokeVoidAsync("reload"));
    }

    /// <summary>Stops the watch and releases the script.</summary>
    /// <returns>A task that completes once the script is released; a lost circuit is ignored.</returns>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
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
