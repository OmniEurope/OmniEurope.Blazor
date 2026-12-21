namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The release notes as the reader sees them, in the release notes dialog of <see cref="LyraAppMenu"/> and in the
/// "what's new" window of <see cref="LyraNewVersionBanner"/>: a timeline, newest version first, one entry per version
/// with its date and its changes as a list.
/// </summary>
internal static class ReleaseNotesMarkup
{
    /// <summary>The timeline of <paramref name="entries"/>, or <paramref name="emptyText"/> when there is none.</summary>
    /// <param name="entries">The entries to show, in the order given.</param>
    /// <param name="label">The accessible name of the timeline.</param>
    /// <param name="emptyText">The sentence shown instead of an empty timeline.</param>
    /// <returns>The fragment to render.</returns>
    internal static RenderFragment Render(IReadOnlyList<LyraReleaseNote> entries, string label, string emptyText) => builder =>
    {
        if (entries.Count == 0)
        {
            builder.OpenElement(0, "p");
            builder.AddAttribute(1, "class", "lyra-release-notes__empty");
            builder.AddContent(2, emptyText);
            builder.CloseElement();
            return;
        }

        builder.OpenComponent<LyraTimeline>(3);
        builder.AddComponentParameter(4, nameof(LyraTimeline.Class), "lyra-release-notes");
        builder.AddComponentParameter(5, nameof(LyraTimeline.Label), label);
        builder.AddComponentParameter(6, nameof(LyraTimeline.ChildContent), (RenderFragment)(items =>
        {
            foreach (var entry in entries)
            {
                items.OpenComponent<LyraTimelineItem>(7);
                items.SetKey(entry.Version);
                items.AddComponentParameter(8, nameof(LyraTimelineItem.Class), "lyra-release-notes__entry");
                items.AddComponentParameter(9, nameof(LyraTimelineItem.Title), TitleOf(entry));
                items.AddComponentParameter(10, nameof(LyraTimelineItem.DateText), entry.Date?.ToString("d", CultureInfo.CurrentCulture));
                items.AddComponentParameter(11, nameof(LyraTimelineItem.ChildContent), Changes(entry));
                items.CloseComponent();
            }
        }));
        builder.CloseComponent();
    };

    // "2.4.0", or "2.4.0 : Exports plus rapides" when the entry has a heading of its own.
    private static string TitleOf(LyraReleaseNote entry) =>
        string.IsNullOrWhiteSpace(entry.Title) ? entry.Version : entry.Version + " : " + entry.Title;

    private static RenderFragment Changes(LyraReleaseNote entry) => builder =>
    {
        builder.OpenElement(0, "ul");
        builder.AddAttribute(1, "class", "lyra-release-notes__changes");
        foreach (var change in entry.Changes)
        {
            builder.OpenElement(2, "li");
            builder.AddContent(3, change);
            builder.CloseElement();
        }

        builder.CloseElement();
    };
}
