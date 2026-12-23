namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>What the parts of the journal say alike: failures, levels and times, never a raw enum.</summary>
internal static class JournalWords
{
    /// <summary>The text key of what a failure of the source means to the reader. An unexpected exception reads as a service that does not answer.</summary>
    internal static string FailureKey(Exception exception) =>
        $"JournalError{(exception as LyraJournalException)?.Error ?? LyraJournalError.Unavailable}";

    /// <summary>The text key of a level.</summary>
    internal static string LevelKey(LyraLogLevel level) => $"LogLevel{level}";

    /// <summary>The instant on the reader's clock, to the millisecond.</summary>
    internal static string Time(DateTimeOffset instant, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(instant, zone);
        return $"{local.ToString("d", CultureInfo.CurrentCulture)} {local.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)}";
    }

    /// <summary>The tone of a level.</summary>
    internal static LyraTone Tone(LyraLogLevel level) => level switch
    {
        LyraLogLevel.Error or LyraLogLevel.Critical => LyraTone.Danger,
        LyraLogLevel.Warning => LyraTone.Warning,
        LyraLogLevel.Information => LyraTone.Accent,
        _ => LyraTone.Neutral
    };

    /// <summary>The icon of a level: colour is never alone.</summary>
    internal static LyraIconName Icon(LyraLogLevel level) => level switch
    {
        LyraLogLevel.Error or LyraLogLevel.Critical => LyraIconName.Error,
        LyraLogLevel.Warning => LyraIconName.Warning,
        LyraLogLevel.Information => LyraIconName.Info,
        _ => LyraIconName.Circle
    };
}
