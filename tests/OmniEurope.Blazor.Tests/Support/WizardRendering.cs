using Bunit;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>Renders the wizard the script tests size: a fixed body height, so the script is asked to apply it.</summary>
internal static class WizardRendering
{
    /// <summary>A wizard with a 20rem body and a single step named "Nom".</summary>
    public static IRenderedComponent<OmniWizard> RenderSizedWizard(this BunitContext context) =>
        context.Render<OmniWizard>(parameters => parameters
            .Add(component => component.BodyHeight, "20rem")
            .AddChildContent<OmniWizardStep>(step => step.Add(component => component.Title, "Nom")));
}
