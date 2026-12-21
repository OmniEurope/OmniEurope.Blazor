using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Showcase.Examples.Actions;
using LyraEuropa.Blazor.Showcase.Examples.Data;
using LyraEuropa.Blazor.Showcase.Examples.Feedback;
using LyraEuropa.Blazor.Showcase.Examples.Foundations;
using LyraEuropa.Blazor.Showcase.Examples.Forms;
using LyraEuropa.Blazor.Showcase.Examples.Navigation;
using LyraEuropa.Blazor.Showcase.Examples.Layout;
using LyraEuropa.Blazor.Showcase.Examples.Shell;
using LyraEuropa.Blazor.Showcase.Resources;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;
using LyraEuropa.Blazor.Showcase.Theming;

namespace LyraEuropa.Blazor.Showcase.Components.Pages;

public partial class Customizer : IDisposable
{
    /// <summary>
    /// The sections the preview stacks, in the order of the reference mockup's preview, each with the
    /// density it may take of its own. They are the gallery's own demonstrations and examples, so the
    /// preview and the gallery cannot drift apart.
    /// </summary>
    private IReadOnlyList<StageSection> Sections { get; } =
    [
        new("loading", typeof(FeedbackStrings), "ProgressLoadingTitle", typeof(LoadingOverviewExample)),
        new("buttons", typeof(ActionsStrings), "ButtonsTitle", typeof(ButtonsExample)),
        new("button-states", typeof(ActionsStrings), "ButtonsStatesTitle", typeof(ButtonStatesExample), scrolls: true),
        new("badges", typeof(FoundationsStrings), "BadgesMatrixTitle", typeof(BadgeMatrixExample)),
        new("alerts", typeof(FeedbackStrings), "AlertsTitle", typeof(AlertGalleryExample)),
        new("surfaces", typeof(LayoutStrings), "CardsSurfacesTitle", typeof(SurfacesExample)),
        new("settings-tabs", typeof(NavigationStrings), "TabsSettingsExampleTitle", typeof(SettingsTabsExample)),
        new("form-layouts", typeof(FormsStrings), "FormLayoutsTitle", typeof(VerticalFormExample)),
        new("form-choices", typeof(FormsStrings), "FormLayoutsChoicesTitle", typeof(VerticalFormChoicesExample)),
        new("notifications", typeof(ShellStrings), "NotificationsTitle", typeof(NotificationCardsExample)),
        new("run-grids", typeof(DataStrings), "DataGridRunsPreviewTitle", typeof(DataGridRunsExample)),
        new("application-shell", typeof(LayoutStrings), "PageShellApplicationTitle", typeof(ApplicationShellExample))
    ];

    [Inject]
    private IStringLocalizerFactory Localizers { get; set; } = default!;

    [Inject]
    private IStringLocalizer<ShowcaseStrings> Text { get; set; } = default!;

    [Inject]
    private ThemeState Theme { get; set; } = default!;

    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    private string? Notice { get; set; }

    private LyraSeverity NoticeSeverity { get; set; } = LyraSeverity.Success;

    private bool ForceHover { get; set; }

    private IReadOnlyList<LyraOption<string>> ThemeOptions { get; } =
        [.. LyraThemePresets.All.Select(theme => new LyraOption<string>(theme.Name, theme.Name))];

    private IReadOnlyList<LyraOption<string>> PaletteOptions { get; } =
        [.. LyraThemePalettes.All.Select(palette => new LyraOption<string>(palette.Name, palette.Name))];

    private IReadOnlyList<LyraOption<LyraAppearance>> ModeOptions { get; set; } = [];

    private IReadOnlyList<LyraOption<LyraDensity>> DensityOptions { get; set; } = [];

    private IReadOnlyList<LyraOption<string>> SectionDensityOptions { get; set; } = [];

    /// <summary>The pairs measured on the half previewed; the system mode shows the light one.</summary>
    private IReadOnlyList<ContrastResult> Contrasts =>
        ContrastAudit.Measure(Theme.EffectiveMode is LyraAppearance.Dark ? Theme.Dark : Theme.Light, Theme.Tokens);

    private int Failures => Contrasts.Count(result => !result.Passes);

    protected override void OnInitialized()
    {
        ModeOptions =
        [
            new(LyraAppearance.Light, Text["WorkshopModeLight"]),
            new(LyraAppearance.Dark, Text["WorkshopModeDark"]),
            new(LyraAppearance.System, Text["WorkshopModeSystem"])
        ];
        DensityOptions =
        [
            new(LyraDensity.Compact, Text["WorkshopDensityCompact"]),
            new(LyraDensity.Comfortable, Text["WorkshopDensityComfortable"]),
            new(LyraDensity.Spacious, Text["WorkshopDensitySpacious"])
        ];
        // A section's density is written straight into data-lyra-density, whose values are the
        // LyraDensity names in lower case: derived from the enum, so the two cannot drift apart.
        SectionDensityOptions =
        [
            new(string.Empty, Text["WorkshopDensityInherited"]),
            .. DensityOptions.Select(option => new LyraOption<string>(option.Value.ToString().ToLowerInvariant(), option.Text))
        ];
        Theme.Changed += OnThemeChanged;
    }

    public void Dispose() => Theme.Changed -= OnThemeChanged;

    private static string FieldId(ThemeToken token) => "token" + token.Name.Replace("--", "-", StringComparison.Ordinal);

    /// <summary>Whether a colour input can show the value: it only takes six hexadecimal digits.</summary>
    private static bool IsHex(string value) => value.Length == 7 && value[0] == '#' && value[1..].All(Uri.IsHexDigit);

    private static string FormatRatio(ContrastResult result) =>
        result.Ratio is { } ratio
            ? string.Format(CultureInfo.CurrentCulture, "{0:0.00} / {1:0.0}", ratio, result.Pair.Minimum)
            : "?";

    private string SwatchValue(string name)
    {
        var half = Theme.EffectiveMode is LyraAppearance.Dark ? Theme.Dark : Theme.Light;
        return half.TryGetValue(name, out var value)
            ? value
            : Theme.Tokens.FirstOrDefault(token => token.Name == name)?.DefaultValue ?? string.Empty;
    }


    private Task SetModeAsync(LyraAppearance mode) => Theme.SetModeAsync(mode);

    private Task SetDensityAsync(LyraDensity density) => Theme.SetDensityAsync(density);

    private Task SetBackdropMotionAsync(bool moves) => Theme.SetBackdropMotionAsync(moves);

    /// <summary>The backdrops the theme offers, by name; the plain page reads in the visitor's language.</summary>
    private IReadOnlyList<LyraOption<string>> BackdropOptions =>
        [.. LyraThemePresets.BackdropsFor(Theme.Theme).Select(backdrop => new LyraOption<string>(
            backdrop.Name, ReferenceEquals(backdrop, LyraThemeBackdrops.None) ? Text["WorkshopBackdropNone"].Value : backdrop.Name))];

    private Task SelectBackdropAsync(string? name) =>
        Theme.SelectBackdropAsync(LyraThemePresets.BackdropsFor(Theme.Theme).FirstOrDefault(backdrop => backdrop.Name == name));

    private void OnThemeChanged() => InvokeAsync(StateHasChanged);

    private async Task ApplyAsync(ThemeToken token, ChangeEventArgs args)
    {
        var value = args.Value?.ToString();
        if (!string.IsNullOrWhiteSpace(value))
        {
            await Theme.SetAsync(token, value.Trim()).ConfigureAwait(false);
        }
    }

    private async Task CopyAsync()
    {
        var copied = await Js.InvokeAsync<bool>("lyraShowcaseTheme.copy", Theme.ExportCss()).ConfigureAwait(false);
        Report(copied, "CustomizeCopied", "CustomizeCopyFailed");
    }

    private async Task DownloadAsync()
    {
        var saved = await Js.InvokeAsync<bool>("lyraShowcaseTheme.download", "lyraeuropa-theme.css", Theme.ExportCss())
            .ConfigureAwait(false);
        Report(saved, "CustomizeDownloaded", "CustomizeDownloadFailed");
    }

    private void Report(bool succeeded, string successKey, string failureKey)
    {
        NoticeSeverity = succeeded ? LyraSeverity.Success : LyraSeverity.Warning;
        Notice = Text[succeeded ? successKey : failureKey];
    }
}
