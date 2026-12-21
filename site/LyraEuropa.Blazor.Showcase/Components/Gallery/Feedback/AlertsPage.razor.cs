using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Feedback;

/// <summary>The Alerts page: the settings of one alert, then every severity in every fill.</summary>
public partial class AlertsPage
{
    [Inject]
    private IStringLocalizer<FeedbackStrings> Text { get; set; } = default!;

    private LyraSeverity Severity { get; set; } = LyraSeverity.Info;

    private LyraFill Fill { get; set; } = LyraFill.Outline;

    private bool ShowTitle { get; set; } = true;

    private bool ShowIcon { get; set; } = true;

    private bool Dismissible { get; set; } = true;

    private bool Live { get; set; }

    private bool LongText { get; set; }

    private IReadOnlyList<LyraOption<LyraSeverity>> SeverityOptions =>
    [
        new(LyraSeverity.Info, Text["AlertsSeverityInfo"]),
        new(LyraSeverity.Success, Text["AlertsSeveritySuccess"]),
        new(LyraSeverity.Warning, Text["AlertsSeverityWarning"]),
        new(LyraSeverity.Danger, Text["AlertsSeverityDanger"])
    ];

    private IReadOnlyList<LyraOption<LyraFill>> FillOptions =>
    [
        new(LyraFill.Outline, Text["AlertsVariantOutline"]),
        new(LyraFill.Tonal, Text["AlertsVariantTonal"]),
        new(LyraFill.Solid, Text["AlertsVariantFilled"])
    ];
}
