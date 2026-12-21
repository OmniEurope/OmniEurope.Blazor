using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Feedback family of the gallery: its pages, in menu order.</summary>
internal static class FeedbackFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyFeedback", LyraIconName.Bell, typeof(FeedbackStrings),
    [
        new("alerts", "AlertsTitle", "AlertsDescription", LyraIconName.Warning,
            ["LyraAlert"],
            [
                "Feedback/AlertExample.razor", "Feedback/AlertExample.razor.cs",
                "Feedback/AlertGalleryExample.razor", "Feedback/AlertGalleryExample.razor.cs",
                "Feedback/AlertSample.cs"
            ]),
        new("progress", "ProgressTitle", "ProgressDescription", LyraIconName.Timer,
            ["LyraProgressBar", "LyraPassTracker", "LyraLogoLoader", "LyraPageVeil", "LyraStatusBadge", "LyraStatusStrip", "LyraLoadingBar"],
            [
                "Feedback/ProgressExample.razor", "Feedback/ProgressExample.razor.cs",
                "Feedback/ProgressSamplesExample.razor", "Feedback/ProgressSamplesExample.razor.cs",
                "Feedback/ProgressStepsExample.razor", "Feedback/ProgressStepsExample.razor.cs",
                "Feedback/ProgressSegmentsExample.razor", "Feedback/ProgressSegmentsExample.razor.cs",
                "Feedback/PassTrackerExample.razor", "Feedback/PassTrackerExample.razor.cs",
                "Feedback/LogoLoaderExample.razor", "Feedback/LogoLoaderExample.razor.cs",
                "Feedback/PageVeilExample.razor", "Feedback/PageVeilExample.razor.cs",
                "Feedback/StatusExample.razor", "Feedback/StatusExample.razor.cs",
                "Feedback/LoadingOverviewExample.razor", "Feedback/LoadingOverviewExample.razor.cs",
                "Feedback/ProgressSample.cs"
            ]),
        new("skeletons", "SkeletonsTitle", "SkeletonsDescription", LyraIconName.Rows,
            ["LyraSkeleton"],
            [
                "Feedback/SkeletonExample.razor", "Feedback/SkeletonExample.razor.cs",
                "Feedback/SkeletonShapesExample.razor", "Feedback/SkeletonShapesExample.razor.cs",
                "Feedback/SkeletonLinesExample.razor", "Feedback/SkeletonLinesExample.razor.cs",
                "Feedback/SkeletonComposedExample.razor", "Feedback/SkeletonComposedExample.razor.cs"
            ]),
        new("country-flags", "CountryFlagsTitle", "CountryFlagsDescription", LyraIconName.Flag,
            ["LyraCountryFlag"],
            [
                "Feedback/CountryFlagExample.razor", "Feedback/CountryFlagExample.razor.cs"
            ]),
        new("new-version", "NewVersionTitle", "NewVersionDescription", LyraIconName.Refresh,
            ["LyraNewVersionBanner"],
            [
                "Feedback/NewVersionExample.razor", "Feedback/NewVersionExample.razor.cs",
                "Feedback/AutoReloadExample.razor", "Feedback/AutoReloadExample.razor.cs", "Feedback/AutoReloadModel.cs"
            ])
    ]);
}
