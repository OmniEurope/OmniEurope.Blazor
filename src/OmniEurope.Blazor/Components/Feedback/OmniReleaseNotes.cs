namespace OmniEurope.Blazor.Components;

/// <summary>
/// The application's release notes, read once per circuit from <see cref="OmniReleaseNotesOptions.Url"/> and kept.
/// Registered by <c>AddOmniEuropeReleaseNotes</c>; once it is, the version of <see cref="OmniAppMenu"/> opens the
/// release notes, and <see cref="OmniNewVersionBanner"/> shows what is new after the application changed version.
/// </summary>
public sealed class OmniReleaseNotes
{
    private static readonly OmniReleaseInfo Empty = new(null, null, []);
    private readonly IJSRuntime _javaScript;
    private readonly OmniReleaseNotesOptions _options;
    private readonly ILogger<OmniReleaseNotes> _logger;
    private Task<OmniReleaseInfo>? _load;

    /// <summary>Creates the release notes reader of one circuit.</summary>
    /// <param name="javaScript">The circuit's script runtime, which reads the document from the network.</param>
    /// <param name="options">Where the document is; must not be null.</param>
    /// <param name="logger">Where a document that cannot be read is reported.</param>
    public OmniReleaseNotes(IJSRuntime javaScript, OmniReleaseNotesOptions options, ILogger<OmniReleaseNotes> logger)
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
    /// circuit. A document that is missing or not in the format of <see cref="OmniReleaseInfo.Parse"/> gives empty notes
    /// and a warning in the log; a lost circuit gives empty notes and is read again on the next call.
    /// </summary>
    /// <returns>The release notes document.</returns>
    public Task<OmniReleaseInfo> GetAsync()
    {
        _load ??= LoadAsync();
        return _load;
    }

    private async Task<OmniReleaseInfo> LoadAsync()
    {
        var (outcome, text) = await ScriptCall.RunAsync(async () =>
        {
            var module = await OmniScriptModule.ImportAsync(_javaScript, OmniModules.NewVersion);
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
            return OmniReleaseInfo.Parse(text);
        }
        catch (FormatException exception)
        {
            LoggerExtensions.LogWarning(_logger, exception, "The release notes at {Url} are not in the expected format.", _options.Url);
            return Empty;
        }
    }
}
