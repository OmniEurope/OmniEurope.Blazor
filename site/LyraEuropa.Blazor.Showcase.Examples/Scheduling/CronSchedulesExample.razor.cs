namespace LyraEuropa.Blazor.Showcase.Examples.Scheduling;

/// <summary>Four cron editors: no value, a weekly reboot, an expression read field by field, and a value that is not an expression.</summary>
public partial class CronSchedulesExample
{
    private string? Empty { get; set; }

    private string? Reboot { get; set; } = "0 3 * * 0";

    private string? Custom { get; set; } = "*/20 8-18 * * 1-5";

    private string? Invalid { get; set; } = "every day at noon";
}
