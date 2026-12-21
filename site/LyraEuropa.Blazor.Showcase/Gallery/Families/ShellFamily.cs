using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Shell family of the gallery: its pages, in menu order.</summary>
internal static class ShellFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyShell", LyraIconName.Sidebar, typeof(ShellStrings),
    [
        new("sidebar", "SidebarTitle", "SidebarDescription", LyraIconName.Sidebar,
            ["LyraSidebar", "LyraSidebarToggle", "LyraPanelMenu", "LyraPanelMenuItem"],
            [
                "Shell/SidebarExample.razor", "Shell/SidebarExample.razor.cs"
            ]),
        new("window-controls", "WindowControlsTitle", "WindowControlsDescription", LyraIconName.Monitor,
            ["LyraWindowControls"],
            [
                "Shell/WindowControlsExample.razor", "Shell/WindowControlsExample.razor.cs"
            ]),
        new("loading-bar", "LoadingBarTitle", "LoadingBarDescription", LyraIconName.Hourglass,
            ["LyraLoadingBar"],
            [
                "Shell/LoadingBarExample.razor", "Shell/LoadingBarExample.razor.cs"
            ]),
        new("notifications", "NotificationsTitle", "NotificationsDescription", LyraIconName.Bell,
            ["LyraNotification", "LyraComponentsHost"],
            [
                "Shell/NotificationsExample.razor", "Shell/NotificationsExample.razor.cs",
                "Shell/NotificationCardsExample.razor", "Shell/NotificationCardsExample.razor.cs"
            ]),
        new("tooltips", "TooltipsTitle", "TooltipsDescription", LyraIconName.Chat,
            ["LyraTooltip", "LyraTitleTooltips"],
            [
                "Shell/TooltipsExample.razor", "Shell/TooltipsExample.razor.cs",
                "Shell/TooltipVariantsExample.razor", "Shell/TooltipVariantsExample.razor.cs",
                "Shell/TitleTooltipExample.razor", "Shell/TitleTooltipExample.razor.cs"
            ]),
        new("workflows", "WorkflowsTitle", "WorkflowsDescription", LyraIconName.Path,
            ["LyraWizard", "LyraWizardStep", "LyraLoginShell", "LyraConnectionOverlay"],
            [
                "Shell/WizardExample.razor", "Shell/WizardExample.razor.cs",
                "Shell/WizardDialogExample.razor", "Shell/WizardDialogExample.razor.cs",
                "Shell/LoginShellExample.razor", "Shell/LoginShellExample.razor.cs",
                "Shell/ConnectionOverlayExample.razor", "Shell/ConnectionOverlayExample.razor.cs"
            ]),
        new("preferences", "PreferencesTitle", "PreferencesDescription", LyraIconName.Settings,
            ["LyraPreferences"],
            [
                "Shell/PreferencesExample.razor", "Shell/PreferencesExample.razor.cs"
            ])
    ]);
}
