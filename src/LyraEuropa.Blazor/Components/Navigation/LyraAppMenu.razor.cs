using System.Globalization;
using System.Text;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The menu at the end of an app bar, one standard for every application: the signed-in user and their
/// role, the application's own rows, the language, the mode (light, dark, system), the theme, the settings,
/// the version and signing out. The mode and the theme are always offered; every other row shows only when
/// the host gives what it needs. The menu keeps no setting of its own: the host stores and applies the
/// mode and the language it raises, and opens the appearance window (<see cref="LyraAppearanceWindow"/>)
/// on <see cref="OnThemeOpen"/>.
/// </summary>
/// <remarks>
/// A menu whose markup writes none of <see cref="Appearance"/>, <see cref="AppearanceChanged"/>,
/// <see cref="Preset"/>, <see cref="PresetChanged"/>, <see cref="Palette"/>, <see cref="PaletteChanged"/>,
/// <see cref="Font"/>, <see cref="FontChanged"/>, <see cref="Backdrop"/> and <see cref="BackdropChanged"/> follows the user's <see cref="LyraAppearanceState"/>: the
/// look in force comes from it, and the mode picked and the look drawn are written to it. Writing any of them keeps the menu
/// controlled by the host, as before. The choice is made at the first render; <see cref="OnThemeOpen"/>
/// still opens the host's appearance window, which can follow the state too.
/// </remarks>
public partial class LyraAppMenu : IDisposable
{
    private bool _open;
    private AppearanceFollower? _shared;
    private bool _decided;
    private bool _releaseNotesOpen;
    private IReadOnlyList<LyraReleaseNote> _releaseNotes = [];

    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    /// <summary>Accessible name of the trigger and of the panel; the localized "Application menu" when null or blank.</summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>
    /// The signed-in user. Set, the trigger shows the name and the menu opens on it; null, the default,
    /// for an application without accounts: the trigger is an icon and the identity row is left out.
    /// </summary>
    [Parameter]
    public string? UserName { get; set; }

    /// <summary>
    /// What the trigger shows of <see cref="UserName"/>: the full name (<see cref="LyraAppMenuUserDisplay.Name"/>, the
    /// default, cut when it is long, such as an e-mail address), the initials, or the user icon alone. The
    /// shortened forms keep the full name in the trigger's accessible name and tooltip, and in the menu.
    /// Ignored without a <see cref="UserName"/>.
    /// </summary>
    [Parameter]
    public LyraAppMenuUserDisplay UserDisplay { get; set; } = LyraAppMenuUserDisplay.Name;

    /// <summary>
    /// The initials shown by <see cref="LyraAppMenuUserDisplay.Initials"/>, as the host words them; null or blank takes
    /// them from <see cref="UserName"/> (the first letters of its first and last words, an e-mail address read up to its @).
    /// </summary>
    [Parameter]
    public string? Initials { get; set; }

    /// <summary>The user's role, shown as a badge beside the name; left out when null or blank.</summary>
    [Parameter]
    public string? Role { get; set; }

    /// <summary>The application's own rows (an organisation picker...), under the identity.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The languages offered; the language row shows only when there are two or more.</summary>
    [Parameter]
    public IReadOnlyList<LyraAppMenuLanguage>? Languages { get; set; }

    /// <summary>The code of the language in force, one of <see cref="Languages"/>.</summary>
    [Parameter]
    public string? Language { get; set; }

    /// <summary>Raised with the code of the language picked; the host applies it (often by reloading).</summary>
    [Parameter]
    public EventCallback<string> LanguageChanged { get; set; }

    /// <summary>Whether the language row shows the flag of the language in force, when it has one. False by default.</summary>
    [Parameter]
    public bool ShowFlags { get; set; }

    /// <summary>The mode in force: light, dark, or following the system.</summary>
    [Parameter]
    public LyraAppearance Appearance { get; set; }

    /// <summary>
    /// Raised with the mode picked; the host stores and applies it. Left out with the mode and the theme, the menu follows the
    /// user's <see cref="LyraAppearanceState"/> (see the remarks).
    /// </summary>
    [Parameter]
    public EventCallback<LyraAppearance> AppearanceChanged { get; set; }

    /// <summary>The theme in force: a theme drawn in dark mode only (<see cref="LyraThemePreset.DarkOnly"/>) fixes the mode.</summary>
    [Parameter]
    public LyraThemePreset? Preset { get; set; }

    /// <summary>
    /// Raised with the theme drawn by the random button of the Theme row; bound, it shows that button, the same
    /// draw as the Random button of <see cref="LyraAppearanceWindow"/>. A menu that follows the
    /// <see cref="LyraAppearanceState"/> always shows it (see the remarks).
    /// </summary>
    [Parameter]
    public EventCallback<LyraThemePreset?> PresetChanged { get; set; }

    /// <summary>The palette in force, which the random button never draws again; null for the theme's own.</summary>
    [Parameter]
    public LyraThemePalette? Palette { get; set; }

    /// <summary>Raised with the palette drawn by the random button; unbound, the button draws no palette.</summary>
    [Parameter]
    public EventCallback<LyraThemePalette?> PaletteChanged { get; set; }

    /// <summary>The font in force, which the random button never draws again; null for the theme's own.</summary>
    [Parameter]
    public LyraThemeFont? Font { get; set; }

    /// <summary>Raised with the font drawn by the random button; unbound, the button draws no font.</summary>
    [Parameter]
    public EventCallback<LyraThemeFont?> FontChanged { get; set; }

    /// <summary>The backdrop in force, which the random button never draws again; null for the theme's own.</summary>
    [Parameter]
    public LyraThemeBackdrop? Backdrop { get; set; }

    /// <summary>
    /// Raised with the backdrop drawn by the random button, among those of <see cref="LyraThemePresets.BackdropsFor"/>
    /// for the theme drawn; unbound, the button draws no backdrop.
    /// </summary>
    [Parameter]
    public EventCallback<LyraThemeBackdrop?> BackdropChanged { get; set; }

    /// <summary>Raised by the Theme row, after the menu closes: the host opens its appearance window.</summary>
    [Parameter, EditorRequired]
    public EventCallback OnThemeOpen { get; set; }

    /// <summary>Raised by the Settings row, after the menu closes; bound, it shows that row.</summary>
    [Parameter]
    public EventCallback OnSettingsOpen { get; set; }

    /// <summary>The version line at the bottom of the menu, as the host words it; left out when null or blank.</summary>
    [Parameter]
    public string? Version { get; set; }

    /// <summary>
    /// When the running build was deployed, shown as the tooltip of <see cref="Version"/> ("Deployed on 27/11/2026 at
    /// 19:20", in the culture in force and the <see cref="TimeZone"/>). Null, the default, when the host does not know it:
    /// the version then has no tooltip. Ignored without a <see cref="Version"/>.
    /// </summary>
    [Parameter]
    public DateTimeOffset? DeployedAt { get; set; }

    /// <summary>
    /// The time zone <see cref="DeployedAt"/> is shown in. The local zone of the process by default, which on a
    /// server is the server's, not the reader's: a server-rendered menu sets it, as <see cref="LyraScheduler"/> does.
    /// </summary>
    [Parameter]
    public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Local;

    /// <summary>Raised by the sign-out button, after the menu closes; bound, it shows that button.</summary>
    [Parameter]
    public EventCallback OnSignOut { get; set; }

    /// <summary>Whether the menu cannot open. False by default.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Whether the menu is open, when the host controls it; null, the default, lets the menu hold it.</summary>
    [Parameter]
    public bool? Open { get; set; }

    /// <summary>Raised when the menu opens or closes.</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    private bool IsOpen => Open ?? _open;

    // The trigger's text: the user's name and the open state, or nothing, and the trigger is then its
    // icon alone, square like every icon-only button.
    private RenderFragment? TriggerText => UserName is not { } name || ShownDisplayFor(name) == LyraAppMenuUserDisplay.Icon ? null : builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", ShownDisplayFor(name) == LyraAppMenuUserDisplay.Initials ? "lyra-app-menu__trigger-initials" : "lyra-app-menu__trigger-name");
        builder.AddContent(2, ShownDisplayFor(name) == LyraAppMenuUserDisplay.Initials ? ShownInitialsOf(name) : name);
        builder.CloseElement();
        builder.OpenComponent<LyraIcon>(3);
        builder.AddComponentParameter(4, nameof(LyraIcon.Name), IsOpen ? LyraIconName.ChevronUp : LyraIconName.ChevronDown);
        builder.CloseComponent();
    };

    private string EffectiveLabel => LocalizeOr(Label, "AppMenuLabel");

    // Initials that cannot be made (a name without a letter or digit) leave the icon alone.
    private LyraAppMenuUserDisplay ShownDisplayFor(string name) =>
        UserDisplay == LyraAppMenuUserDisplay.Initials && string.IsNullOrEmpty(ShownInitialsOf(name)) ? LyraAppMenuUserDisplay.Icon : UserDisplay;

    private string ShownInitialsOf(string name) => string.IsNullOrWhiteSpace(Initials) ? InitialsOf(name) : Initials.Trim();

    // The full name is not on the trigger in the shortened forms, so it names the trigger and its tooltip.
    private string TriggerLabel => UserName is null || UserDisplay == LyraAppMenuUserDisplay.Name ? EffectiveLabel : $"{EffectiveLabel}: {UserName}";

    // The trigger's accessible name starts with the text it shows (WCAG 2.5.3, label in name): a voice
    // user says what is written on it. The name, or the initials, comes first, then the tooltip's label;
    // the icon alone shows no text and keeps the tooltip's label.
    private string TriggerName => UserName is not { } name ? EffectiveLabel : ShownDisplayFor(name) switch
    {
        LyraAppMenuUserDisplay.Name => $"{name}, {EffectiveLabel}",
        LyraAppMenuUserDisplay.Initials => $"{ShownInitialsOf(name)}, {TriggerLabel}",
        _ => TriggerLabel,
    };

    // The first letter or digit of the first and of the last word (one word gives one letter); an
    // e-mail address is read up to its @. Words are cut at anything that is not a letter or a digit.
    private static string InitialsOf(string name)
    {
        var local = name.Normalize(System.Text.NormalizationForm.FormC);
        var at = local.IndexOf('@', StringComparison.Ordinal);
        if (at >= 0)
        {
            local = local[..at];
        }

        var words = new List<string>();
        var start = -1;
        for (var index = 0; index <= local.Length; index++)
        {
            var inWord = index < local.Length && char.IsLetterOrDigit(local[index]);
            if (inWord && start < 0)
            {
                start = index;
            }
            else if (!inWord && start >= 0)
            {
                words.Add(local[start..index]);
                start = -1;
            }
        }

        return words.Count == 0 ? string.Empty : words.Count == 1 ? FirstLetter(words[0]) : FirstLetter(words[0]) + FirstLetter(words[^1]);
    }

    private static string FirstLetter(string word) =>
        Rune.ToUpperInvariant(Rune.GetRuneAt(word, 0)).ToString();

    /// <summary>The mode a theme drawn in one mode only fixes, or null.</summary>
    private LyraAppearance? FixedMode => Preset?.FixedAppearance;

    private bool ModeFixed => FixedMode is not null;

    private LyraAppearance ShownAppearance => FixedMode ?? Appearance;

    // The deployment moment in the chosen time zone, its date and its time in the culture's short forms.
    private string? DeployedText => DeployedAt is not { } at ? null : DeployedTextOf(TimeZoneInfo.ConvertTime(at, TimeZone));

    private string DeployedTextOf(DateTimeOffset local) => string.Format(
        CultureInfo.CurrentCulture,
        Localize("AppMenuDeployedAt"),
        local.ToString("d", CultureInfo.CurrentCulture),
        local.ToString("t", CultureInfo.CurrentCulture));

    private bool ShowsLanguages => Languages is { Count: > 1 };

    // Both are read only in the language row, drawn when ShowsLanguages: Languages is then a list.
    private LyraAppMenuLanguage? CurrentLanguage => Languages!.FirstOrDefault(language => language.Code == Language);

    private IReadOnlyList<LyraOption<string>> LanguageOptions =>
        [.. Languages!.Select(language => new LyraOption<string>(language.Code, language.Name))];

    private RenderFragment ModeGroup => AppearanceModeGroup.Render(this, ShownAppearance, ModeFixed, key => Localize(key), mode => AppearanceChanged.InvokeAsync(mode));

    /// <summary>
    /// Decides, from the parameters of the first render, whether the menu follows the user's
    /// <see cref="LyraAppearanceState"/> (none of the appearance parameters written).
    /// </summary>
    /// <param name="parameters">The parameters given by the renderer.</param>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_decided)
        {
            _decided = true;
            _shared = AppearanceFollower.Start(SharedAppearance, parameters, [nameof(Appearance), nameof(AppearanceChanged), nameof(Preset), nameof(PresetChanged), nameof(Palette), nameof(PaletteChanged), nameof(Font), nameof(FontChanged), nameof(Backdrop), nameof(BackdropChanged)], InvokeAsync, FollowState, StateHasChanged);
        }

        return base.SetParametersAsync(parameters);
    }

    /// <summary>Following the state, reads the preference before showing it.</summary>
    protected override Task OnInitializedAsync() => _shared?.State.LoadAsync() ?? Task.CompletedTask;

    /// <summary>Following the state, takes the look from it.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        FollowState();
    }

    /// <summary>Stops following the state.</summary>
    public void Dispose() => _shared?.Dispose();

    private void FollowState()
    {
        if (_shared?.State is not { } state)
        {
            return;
        }

        Appearance = state.Appearance;
        Preset = state.Preset;
        Palette = state.Palette;
        Font = state.Font;
        Backdrop = state.Backdrop;
        AppearanceChanged = EventCallback.Factory.Create<LyraAppearance>(this, state.SetAppearanceAsync);
        PresetChanged = EventCallback.Factory.Create<LyraThemePreset?>(this, state.SetPresetAsync);
        PaletteChanged = EventCallback.Factory.Create<LyraThemePalette?>(this, state.SetPaletteAsync);
        FontChanged = EventCallback.Factory.Create<LyraThemeFont?>(this, state.SetFontAsync);
        BackdropChanged = EventCallback.Factory.Create<LyraThemeBackdrop?>(this, state.SetBackdropAsync);
    }

    private async Task SetOpenAsync(bool open)
    {
        _open = open;
        await OpenChanged.InvokeAsync(open);
    }

    // A click on the Mode row outside the three buttons (they stop theirs) steps through light, dark, system,
    // then light again. A dark-only theme fixes the mode: the row then does nothing.
    private Task CycleAppearanceAsync() => ModeFixed ? Task.CompletedTask : AppearanceChanged.InvokeAsync(NextMode(ShownAppearance));

    private static LyraAppearance NextMode(LyraAppearance mode) => mode switch
    {
        LyraAppearance.Light => LyraAppearance.Dark,
        LyraAppearance.Dark => LyraAppearance.System,
        _ => LyraAppearance.Light
    };

    // The list offers only the codes of Languages, and no empty choice.
    private Task SetLanguageAsync(string? code) => LanguageChanged.InvokeAsync(code!);

    // Following the state, the look drawn is written once, never theme by palette by font by backdrop.
    private Task RandomLookAsync()
    {
        Task Draw() => AppearanceChoices.RandomLookAsync(Preset, Palette, Font, PresetChanged, PaletteChanged, FontChanged, Backdrop, BackdropChanged);
        return _shared?.State is { } state ? state.BatchAsync(Draw) : Draw();
    }

    private async Task OpenThemeAsync()
    {
        await SetOpenAsync(false);
        await OnThemeOpen.InvokeAsync();
    }

    private async Task OpenSettingsAsync()
    {
        await SetOpenAsync(false);
        await OnSettingsOpen.InvokeAsync();
    }

    private async Task SignOutAsync()
    {
        await SetOpenAsync(false);
        await OnSignOut.InvokeAsync();
    }

    // The application's release notes, when it registers them (AddLyraEuropaReleaseNotes): the version then opens them.
    private LyraReleaseNotes? ReleaseNotes => Services.GetService<LyraReleaseNotes>();

    // The version as plain text, or, with release notes registered, the button that opens them.
    private RenderFragment VersionLabel => builder =>
    {
        if (ReleaseNotes is null)
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "lyra-app-menu__version");
            builder.AddContent(2, Version);
            builder.CloseElement();
            return;
        }

        builder.OpenComponent<LyraButton>(3);
        builder.AddComponentParameter(4, nameof(LyraButton.Variant), LyraButtonVariant.Ghost);
        builder.AddComponentParameter(5, nameof(LyraButton.Class), "lyra-app-menu__version lyra-app-menu__release-notes");
        builder.AddComponentParameter(6, nameof(LyraButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, OpenReleaseNotesAsync));
        builder.AddComponentParameter(7, "aria-haspopup", "dialog");
        builder.AddComponentParameter(8, nameof(LyraButton.Icon), (RenderFragment)(icon =>
        {
            icon.OpenComponent<LyraIcon>(9);
            icon.AddComponentParameter(10, nameof(LyraIcon.Name), LyraIconName.ListBullets);
            icon.CloseComponent();
        }));
        builder.AddComponentParameter(11, nameof(LyraButton.ChildContent), (RenderFragment)(text => text.AddContent(12, Version)));
        builder.CloseComponent();
    };

    // The menu closes first, then the dialog opens on the notes, read once per circuit.
    private async Task OpenReleaseNotesAsync()
    {
        await SetOpenAsync(false);
        _releaseNotes = (await ReleaseNotes!.GetAsync()).Entries;
        _releaseNotesOpen = true;
    }

    private void CloseReleaseNotes() => _releaseNotesOpen = false;

    private void SetReleaseNotesOpen(bool open) => _releaseNotesOpen = open;
}
