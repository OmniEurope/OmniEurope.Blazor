using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Navigation family of the gallery: its pages, in menu order.</summary>
internal static class NavigationFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyNavigation", LyraIconName.Path, typeof(NavigationStrings),
    [
        new("tabs", "TabsTitle", "TabsDescription", LyraIconName.Layers,
            ["LyraTabs", "LyraTabsItem", "LyraSettingsSection", "LyraSettingsTile", "LyraSettingsDangerZone", "LyraSettingsDangerAction"],
            [
                "Navigation/TabsExample.razor", "Navigation/TabsExample.razor.cs",
                "Navigation/TabsPlainExample.razor", "Navigation/TabsPlainExample.razor.cs",
                "Navigation/TabsOverflowExample.razor", "Navigation/TabsOverflowExample.razor.cs",
                "Navigation/SettingsTabsExample.razor", "Navigation/SettingsTabsExample.razor.cs",
                "Navigation/SettingsTabsModel.cs"
            ]),
        new("breadcrumbs-links", "BreadcrumbsTitle", "BreadcrumbsDescription", LyraIconName.OpenExternal,
            ["LyraBreadcrumb", "LyraBreadcrumbItem", "LyraLink"],
            [
                "Navigation/BreadcrumbExample.razor", "Navigation/BreadcrumbExample.razor.cs",
                "Navigation/LinksExample.razor", "Navigation/LinksExample.razor.cs",
                "Navigation/BreadcrumbGalleryExample.razor", "Navigation/BreadcrumbGalleryExample.razor.cs"
            ]),
        new("steps", "StepsTitle", "StepsDescription", LyraIconName.NumberedList,
            ["LyraSteps", "LyraStepsItem"],
            [
                "Navigation/StepsExample.razor", "Navigation/StepsExample.razor.cs",
                "Navigation/StepsGalleryExample.razor", "Navigation/StepsGalleryExample.razor.cs"
            ]),
        new("profile-menu", "ProfileMenuTitle", "ProfileMenuDescription", LyraIconName.User,
            ["LyraProfileMenu", "LyraMenuItem"],
            [
                "Navigation/ProfileMenuExample.razor", "Navigation/ProfileMenuExample.razor.cs",
                "Navigation/ProfileMenuGalleryExample.razor", "Navigation/ProfileMenuGalleryExample.razor.cs"
            ]),
        new("app-menu", "AppMenuTitle", "AppMenuDescription", LyraIconName.Sliders,
            ["LyraAppMenu"],
            [
                "Navigation/AppMenuExample.razor", "Navigation/AppMenuExample.razor.cs",
                "Navigation/AppMenuLanguages.cs"
            ]),
        new("site-search", "SiteSearchTitle", "SiteSearchDescription", LyraIconName.Search,
            ["LyraSiteSearch"],
            [
                "Navigation/SiteSearchExample.razor", "Navigation/SiteSearchExample.razor.cs"
            ]),
        new("back-to-top", "BackToTopTitle", "BackToTopDescription", LyraIconName.ArrowLineUp,
            ["LyraBackToTop"],
            [
                "Navigation/BackToTopExample.razor", "Navigation/BackToTopExample.razor.cs"
            ])
    ]);
}
