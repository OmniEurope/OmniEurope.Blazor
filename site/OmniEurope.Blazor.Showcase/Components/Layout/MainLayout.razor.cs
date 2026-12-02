using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using OmniEurope.Blazor.Showcase.Gallery;
using OmniEurope.Blazor.Showcase.Localization;
using OmniEurope.Blazor.Showcase.Resources;
using OmniEurope.Blazor.Showcase.Theming;

namespace OmniEurope.Blazor.Showcase.Components.Layout;

public partial class MainLayout : IAsyncDisposable
{
    /// <summary>The id of the sidebar, the one its toggle controls.</summary>
    private const string SidebarId = "showcase-sidebar";

    private ErrorBoundary? _errorBoundary;
    private DotNetObjectReference<MainLayout>? _viewportHandler;
    private bool _sidebarOpen = true;
    private bool _narrowViewport;
    private bool _appearanceWindowOpen;
    private bool _disposed;
    private bool _loaded;
    private bool _started;
    private IReadOnlyList<OmniSiteSearchDestination>? _searchDestinations;
    private string? _searchCulture;

    [Inject]
    private IStringLocalizer<ShowcaseStrings> Text { get; set; } = default!;

    [Inject]
    private ThemeState Theme { get; set; } = default!;

    [Inject]
    private ShowcaseLanguageSwitcher Languages { get; set; } = default!;

    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    /// <summary>The overlay service the pages inject; the host draws its dialogs and notifications.</summary>
    [Inject]
    private OmniOverlayService Overlay { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IStringLocalizerFactory Localizers { get; set; } = default!;

    [Inject]
    private ILogger<MainLayout> Logger { get; set; } = default!;

    /// <summary>The runtime setting of the deployment moment, written by the front container.</summary>
    public const string DeployedAtKey = "DeployedAt";

    [Inject]
    private Microsoft.Extensions.Configuration.IConfiguration Configuration { get; set; } = default!;

    /// <summary>The pages the search of the header leads to, built again when the language changes.</summary>
    private IReadOnlyList<OmniSiteSearchDestination> SearchDestinations
    {
        get
        {
            var culture = System.Globalization.CultureInfo.CurrentUICulture.Name;
            if (_searchDestinations is null || _searchCulture != culture)
            {
                _searchDestinations = ShowcaseSearchDestinations.Build(Text, Localizers);
                _searchCulture = culture;
            }

            return _searchDestinations;
        }
    }

    /// <summary>The mode the scope draws: the one chosen, except under a theme drawn in dark mode only, always dark.</summary>
    private OmniAppearance CurrentAppearance => Theme.EffectiveMode;

    /// <summary>The mode the menu and the window show as chosen (a dark-only theme fixes it on its own).</summary>
    private OmniAppearance MenuAppearance => Theme.Mode;

    /// <summary>The theme the menu and the window show: null while it is the first of the catalogue, the shipped one.</summary>
    private OmniThemePreset? LookPreset => ReferenceEquals(Theme.Theme, OmniThemePresets.All[0]) ? null : Theme.Theme;

    /// <summary>The width of the content: the whole width when the visitor asked for it, the wide column otherwise.</summary>
    private OmniLayoutWidth ContentWidth => Theme.FullWidth ? OmniLayoutWidth.FullWidth : OmniLayoutWidth.Wide;

    /// <summary>The palette the window shows: null while it is the one the theme comes with.</summary>
    private OmniThemePalette? WindowPalette => Theme.HasThemePalette ? null : Theme.Palette;

    /// <summary>The version line of the application menu: the version of the library the showcase presents.</summary>
    private string VersionLine => string.Format(
        System.Globalization.CultureInfo.CurrentCulture,
        Text["LayoutVersion"].Value,
        typeof(OmniButton).Assembly.GetName().Version?.ToString(3));

    /// <summary>
    /// When this copy of the showcase was deployed: the <c>DeployedAt</c> runtime setting the front container writes
    /// from <c>DEPLOYED_AT</c> (an ISO 8601 moment). Null on a local or static copy, or a value that is not a moment:
    /// the version then has no tooltip.
    /// </summary>
    private DateTimeOffset? DeployedAt =>
        DateTimeOffset.TryParse(Configuration[DeployedAtKey], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var at) ? at : null;

    /// <summary>
    /// How the menu opens right now: pushed beside the page on a wide screen, overlaid on a phone, where
    /// there is no width to share with the page.
    /// </summary>
    private OmniSidebarReveal EffectiveReveal => _narrowViewport ? OmniSidebarReveal.Overlay : OmniSidebarReveal.Push;

    /// <summary>What a closed menu leaves: a rail of icons on a wide screen, nothing on a phone.</summary>
    private OmniSidebarCollapse EffectiveCollapse => _narrowViewport ? OmniSidebarCollapse.Hidden : OmniSidebarCollapse.Icons;

    /// <summary>Whether the page shown belongs to the gallery, whose menu then takes the place of the site's.</summary>
    private bool InGallery
    {
        get
        {
            var path = Navigation.ToBaseRelativePath(Navigation.Uri);
            var end = path.IndexOfAny(['/', '?', '#']);
            return string.Equals(end < 0 ? path : path[..end], GalleryPage.RoutePrefix, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Called by showcase-layout.js at every crossing of the phone breakpoint.</summary>
    /// <param name="narrow">Whether the window is now a phone's.</param>
    /// <returns>A task that completes once the layout is redrawn.</returns>
    [JSInvokable]
    public Task OnViewportChanged(bool narrow)
    {
        _narrowViewport = narrow;

        // Going to a phone closes the menu: it covers the page there. Going back to a wide screen does not
        // open it again, or a simple resize would undo a closing the visitor chose.
        if (narrow)
        {
            _sidebarOpen = false;
        }

        return InvokeAsync(StateHasChanged);
    }

    protected override void OnInitialized()
    {
        Theme.Changed += OnThemeChanged;
        Navigation.LocationChanged += OnLocationChanged;

        // In the browser the width is read before the first render, so a phone never shows the desktop
        // menu pushed open for the second the asynchronous read would take.
        if (Js is IJSInProcessRuntime inProcess)
        {
            _narrowViewport = inProcess.Invoke<bool>("omniShowcaseLayout.narrow");
            _sidebarOpen = !_narrowViewport;
        }
    }

    /// <summary>
    /// Reads the visitor's look before the first render: the layout draws nothing until then (the boot splash of
    /// index.html covers the page, painted in that look by omni-boot.js), so its first frame is already the visitor's.
    /// </summary>
    /// <remarks>
    /// A look that cannot be read (the stylesheet unreachable, the browser script failing) must not keep the splash
    /// forever: the page is then shown in the shipped look, and the state reads again at its next load.
    /// </remarks>
    protected override async Task OnInitializedAsync()
    {
        try
        {
            await Theme.LoadAsync();
        }
        catch (Exception exception) when (exception is HttpRequestException or JSException)
        {
            Logger.LogWarning(exception, "The visitor's look could not be read; the showcase opens in the shipped look.");
        }

        _loaded = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Once, after the first render that drew the shell.
        if (!_loaded || _started)
        {
            return;
        }

        _started = true;
        try
        {
            await Theme.InitializeAsync().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or JSException)
        {
            Logger.LogWarning(exception, "The visitor's look could not be painted; the showcase keeps the shipped look.");
        }

        // Read once, then followed: the subscription reports only the crossings, not the state a page opens in.
        _narrowViewport = await Js.InvokeAsync<bool>("omniShowcaseLayout.narrow");
        _sidebarOpen = !_narrowViewport;
        _viewportHandler = DotNetObjectReference.Create(this);
        await Js.InvokeVoidAsync("omniShowcaseLayout.watch", _viewportHandler);
        await InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Theme.Changed -= OnThemeChanged;
        Navigation.LocationChanged -= OnLocationChanged;
        if (_viewportHandler is not null)
        {
            try
            {
                await Js.InvokeVoidAsync("omniShowcaseLayout.unwatch");
            }
            catch (Exception exception) when (exception is JSException or JSDisconnectedException)
            {
                // The browser is gone: nothing is left to unsubscribe from.
                Logger.LogDebug(exception, "The viewport watch of the showcase layout could not be removed: the page is gone.");
            }

            _viewportHandler.Dispose();
        }

        GC.SuppressFinalize(this);
    }

    private void SetSidebarOpen(bool open) => _sidebarOpen = open;

    private void OpenAppearanceWindow() => _appearanceWindowOpen = true;

    private void SetAppearanceWindowOpen(bool open) => _appearanceWindowOpen = open;

    private Task ChangeLanguageAsync(string code) => Languages.SwitchAsync(code);

    private Task SetAppearanceAsync(OmniAppearance appearance) => Theme.SetModeAsync(appearance);

    /// <summary>A theme comes whole with its own palette; null is the first theme of the catalogue.</summary>
    private Task SetPresetAsync(OmniThemePreset? preset) => Theme.SelectThemeAsync(preset ?? OmniThemePresets.All[0]);

    /// <summary>A palette repaints the theme; null returns to the palette the theme comes with.</summary>
    private Task SetPaletteAsync(OmniThemePalette? palette) =>
        palette is null ? Theme.ResetPaletteAsync() : Theme.SelectPaletteAsync(palette);

    private Task SetDensityAsync(OmniDensity density) => Theme.SetDensityAsync(density);

    private Task SetFontAsync(OmniThemeFont? font) => Theme.SetFontAsync(font);

    private Task SetTextSizeLevelAsync(int level) => Theme.SetTextSizeLevelAsync(level);

    private Task SetControlSizeLevelAsync(int level) => Theme.SetControlSizeLevelAsync(level);

    private Task SetFullWidthAsync(bool fullWidth) => Theme.SetFullWidthAsync(fullWidth);

    private Task SetBackdropMotionAsync(bool moves) => Theme.SetBackdropMotionAsync(moves);

    /// <summary>A backdrop draws the theme over it; null returns to the backdrop the theme comes with.</summary>
    private Task SetBackdropAsync(OmniThemeBackdrop? backdrop) => Theme.SelectBackdropAsync(backdrop);

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => InvokeAsync(StateHasChanged);

    private void OnThemeChanged() => InvokeAsync(StateHasChanged);

    private Task RecoverAsync()
    {
        _errorBoundary?.Recover();
        return Task.CompletedTask;
    }
}
