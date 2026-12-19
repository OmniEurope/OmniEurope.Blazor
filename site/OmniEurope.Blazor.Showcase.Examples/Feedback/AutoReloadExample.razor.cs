using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Showcase.Examples.Feedback;

/// <summary>
/// A form and a wizard next to a banner that reloads on its own: a name refused by the validation stays in its field and
/// holds the reload; a booking added empties the form, and nothing then holds it. A room typed in the wizard's first step
/// holds it while the step is out of the page; Finish stores the request and tells the banner that the wizard's region is
/// saved, which leaves a name typed in the form unsaved.
/// </summary>
public partial class AutoReloadExample
{
    private AutoReloadModel Model { get; } = new();

    private EditContext Context { get; set; } = default!;

    private OmniNewVersionBanner? Banner { get; set; }

    private ElementReference WizardRegion { get; set; }

    private string? Error { get; set; }

    private string? Status { get; set; }

    private int WizardStep { get; set; }

    private string Room { get; set; } = string.Empty;

    private string? WizardStatus { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized() => Context = new EditContext(Model);

    // The one rule of the form: a name of at least three characters. A refused name stays in the field; an accepted
    // one is added (here, to the line under the form) and its field is emptied, back to the value it had.
    private void Submit()
    {
        var name = Model.Name.Trim();
        if (name.Length < 3)
        {
            Error = "The guest name needs at least three characters.";
            Status = null;
            return;
        }

        Error = null;
        Status = $"Booking added for {name}.";
        Model.Name = string.Empty;
    }

    // The save of the wizard: the mark of the input so far is taken as it begins, the request is stored (here, on the
    // line under the wizard), the wizard starts again, and only then the banner is told that the wizard's region is
    // saved up to that mark. The room of the first step, out of the page since Next, no longer holds the reload; a name
    // typed in the form above is not part of this save and still holds it.
    private async Task FinishAsync()
    {
        var mark = Banner is null ? 0 : await Banner.BeginSaveAsync();
        WizardStatus = $"Request sent for room {Room}.";
        Room = string.Empty;
        WizardStep = 0;
        if (Banner is not null)
        {
            await Banner.MarkSavedAsync(WizardRegion, mark);
        }
    }
}
