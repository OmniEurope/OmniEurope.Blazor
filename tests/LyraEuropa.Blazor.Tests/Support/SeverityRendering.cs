using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>Renders the components that show a severity side by side, for the tests that compare their glyphs.</summary>
internal static class SeverityRendering
{
    /// <summary>Renders a notification and an alert of <paramref name="severity"/>, both saying "Message".</summary>
    public static (IRenderedComponent<LyraNotification> Notification, IRenderedComponent<LyraAlert> Alert) RenderNotificationAndAlert(
        this BunitContext context, LyraSeverity severity) =>
        (context.Render<LyraNotification>(parameters => parameters
            .Add(component => component.Message, "Message")
            .Add(component => component.Severity, severity)),
        context.Render<LyraAlert>(parameters => parameters
            .Add(component => component.Severity, severity)
            .AddChildContent("Message")));
}
