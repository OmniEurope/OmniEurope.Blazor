using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Scheduling;

/// <summary>The Cron editor page: the format, the zone, the disabled and read-only states, then more schedules.</summary>
public partial class CronEditorPage
{
    [Inject]
    private IStringLocalizer<SchedulingStrings> Text { get; set; } = default!;

    private LyraCronFormat Format { get; set; } = LyraCronFormat.WithSeconds;

    private bool UseParis { get; set; }

    private bool Disabled { get; set; }

    private bool ReadOnly { get; set; }

    private IReadOnlyList<LyraOption<LyraCronFormat>> FormatOptions =>
    [
        new(LyraCronFormat.Standard, Text["CronEditorFormatStandard"]),
        new(LyraCronFormat.WithSeconds, Text["CronEditorFormatWithSeconds"])
    ];
}
