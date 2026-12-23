using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The dialogs the dialog suites open: the components host over an overlay service, and an open dialog of their own.</summary>
internal static class DialogTestSetup
{
    /// <summary>The components host that shows what <paramref name="service"/> opens.</summary>
    internal static IRenderedComponent<LyraComponentsHost> RenderOverlayHost(this BunitContext context, LyraOverlayService service) =>
        context.Render<LyraComponentsHost>(parameters => parameters.Add(component => component.OverlayService, service));

    /// <summary>An open "Dossier" dialog, given <paramref name="width"/> and <paramref name="size"/> when there are.</summary>
    internal static IRenderedComponent<LyraDialog> RenderFolderDialog(this BunitContext context, string? width, LyraDialogSize? size) =>
        context.Render<LyraDialog>(parameters =>
        {
            parameters
                .Add(component => component.Open, true)
                .Add(component => component.Title, "Dossier")
                .AddChildContent("Contenu");
            if (width is not null)
            {
                parameters.Add(component => component.Width, width);
            }

            if (size is { } value)
            {
                parameters.Add(component => component.Size, value);
            }
        });

    /// <summary>A content made of <paramref name="value"/>.</summary>
    internal static RenderFragment Content(string value) => builder => builder.AddContent(0, value);
}
