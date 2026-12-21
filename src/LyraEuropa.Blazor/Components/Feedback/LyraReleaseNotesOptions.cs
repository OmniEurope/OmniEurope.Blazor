namespace LyraEuropa.Blazor.Components;

/// <summary>Where <see cref="LyraReleaseNotes"/> reads the application's release notes.</summary>
public sealed class LyraReleaseNotesOptions
{
    /// <summary>
    /// The address of the release notes document (<see cref="LyraReleaseInfo"/>), relative to the page's base address
    /// or absolute; <c>release-notes.json</c> by default, the static file beside the application's pages.
    /// </summary>
    public string Url { get; set; } = "release-notes.json";
}
