using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Scheduling;

/// <summary>A cron editor over a nightly schedule, in the format, the zone and the state the page chooses.</summary>
public partial class CronEditorExample
{
    private const string Title = "Nightly pipeline";

    private const string Description = "Weekdays at 01:30, the way a nightly candidate is scheduled.";

    private string? _schedule;

    /// <summary>The fields of the expression: five, or six with the seconds first.</summary>
    [Parameter]
    public LyraCronFormat Format { get; set; } = LyraCronFormat.WithSeconds;

    /// <summary>Whether the fields are read in Europe/Paris (the clock changes show in the next runs) rather than UTC.</summary>
    [Parameter]
    public bool UseParis { get; set; }

    /// <summary>Whether every field is disabled.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Whether the schedule can be read but not changed.</summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    private string? Schedule
    {
        get => _schedule ?? (Format == LyraCronFormat.WithSeconds ? "0 30 1 * * 1,2,3,4,5" : "30 1 * * 1,2,3,4,5");
        set => _schedule = value;
    }

    private TimeZoneInfo Zone => UseParis && TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Paris", out var paris) ? paris : TimeZoneInfo.Utc;

    private string? ZoneLabel => Zone == TimeZoneInfo.Utc ? "UTC (as the pipelines run)" : null;
}
