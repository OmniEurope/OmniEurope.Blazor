namespace LyraEuropa.Blazor.Components;

/// <summary>The number of fields of the cron expressions an <see cref="LyraCronEditor"/> reads and writes.</summary>
public enum LyraCronFormat
{
    /// <summary>Five fields: minute, hour, day of the month, month and day of the week (<c>30 1 * * 1,5</c>). The default.</summary>
    Standard,

    /// <summary>Six fields, the seconds first: second, minute, hour, day of the month, month and day of the week (<c>0 30 1 * * 1,5</c>).</summary>
    WithSeconds
}
