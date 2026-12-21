namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The application's release notes, read once per circuit from <see cref="LyraReleaseNotesOptions.Url"/> and kept.
/// Registered by <c>AddLyraEuropaReleaseNotes</c>; once it is, the version of <see cref="LyraAppMenu"/> opens the
/// release notes, and <see cref="LyraNewVersionBanner"/> shows what is new after the application changed version.
/// </summary>
public sealed class LyraReleaseNotes
{
    private static readonly LyraReleaseInfo Empty = new(null, null, []);
    private readonly IJSRuntime _javaScript;
    private readonly LyraReleaseNotesOptions _options;
    private readonly ILogger<LyraReleaseNotes> _logger;
    private Task<LyraReleaseInfo>? _load;

    /// <summary>Creates the release notes reader of one circuit.</summary>
    /// <param name="javaScript">The circuit's script runtime, which reads the document from the network.</param>
    /// <param name="options">Where the document is; must not be null.</param>
    /// <param name="logger">Where a document that cannot be read is reported.</param>
    public LyraReleaseNotes(IJSRuntime javaScript, LyraReleaseNotesOptions options, ILogger<LyraReleaseNotes> logger)
    {
        ArgumentNullException.ThrowIfNull(javaScript);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Url);
        _javaScript = javaScript;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// The release notes, read from the network on the first call (never from a cache: <c>no-store</c>) and kept for the
    /// circuit. A document that is missing or not in the format of <see cref="LyraReleaseInfo.Parse"/> gives empty notes
    /// and a warning in the log; a lost circuit gives empty notes and is read again on the next call.
    /// </summary>
    /// <returns>The release notes document.</returns>
    public Task<LyraReleaseInfo> GetAsync()
    {
        _load ??= LoadAsync();
        return _load;
    }

    private async Task<LyraReleaseInfo> LoadAsync()
    {
        var (outcome, text) = await ScriptCall.RunAsync(async () =>
        {
            var module = await LyraScriptModule.ImportAsync(_javaScript, LyraModules.NewVersion);
            await using (module)
            {
                return await module.InvokeAsync<string?>("readText", _options.Url);
            }
        }, (string?)null);
        if (outcome != ScriptCallOutcome.Completed)
        {
            // Read again next time: the circuit, not the document, failed.
            _load = null;
            return Empty;
        }

        if (text is null)
        {
            LoggerExtensions.LogWarning(_logger, "The release notes at {Url} could not be read.", _options.Url);
            return Empty;
        }

        try
        {
            return LyraReleaseInfo.Parse(text);
        }
        catch (FormatException exception)
        {
            LoggerExtensions.LogWarning(_logger, exception, "The release notes at {Url} are not in the expected format.", _options.Url);
            return Empty;
        }
    }
}
