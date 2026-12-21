using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Feedback;

/// <summary>
/// A form and a wizard next to a banner that reloads on its own: a name refused by the validation stays in its field and
/// holds the reload; a booking added empties the form, and nothing then holds it. A room typed in the wizard's first step
/// holds it while the step is out of the page; Finish stores the request and tells the banner that the wizard's region is
/// saved, which leaves a name typed in the form, or a note typed while the request is sent, unsaved. A drawing in
/// progress holds the reload too (HoldReload), and the page opened at another address forgets the fields it left.
/// </summary>
public partial class AutoReloadExample
{
    // How long the example takes to "send" the wizard's request, as a server would.
    private static readonly TimeSpan SaveDuration = TimeSpan.FromSeconds(1.5);

    private const string HomePath = "components/new-version";

    private const string ElsewherePath = "components/new-version/elsewhere";

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private AutoReloadModel Model { get; } = new();

    private EditContext Context { get; set; } = default!;

    private LyraNewVersionBanner? Banner { get; set; }

    private ElementReference WizardRegion { get; set; }

    private string Note { get; set; } = string.Empty;

    private bool Drawing { get; set; }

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

    // The save of the wizard: the mark of the input so far is taken as it begins, the request is sent (here, a pause
    // of SaveDuration stands for the server's answer, then the line under the wizard), the wizard starts again, and only
    // then the banner is told that the wizard's region is saved up to that mark. The room of the first step, out of the
    // page since Next, no longer holds the reload; a note typed while the request is sent, or a name typed in the form
    // above, is not part of this save and still holds it. Such a note is not discarded either: only the note sent is
    // emptied, and one typed during the send waits in the model for the next request.
    private async Task FinishAsync()
    {
        var mark = Banner is null ? 0 : await Banner.BeginSaveAsync();
        var noteSent = Note;
        WizardStatus = $"Sending the request for room {Room}...";
        StateHasChanged();
        await Task.Delay(SaveDuration);
        WizardStatus = $"Request sent for room {Room}.";
        Room = string.Empty;
        if (string.Equals(Note, noteSent, StringComparison.Ordinal))
        {
            Note = string.Empty;
        }

        WizardStep = 0;
        if (Banner is not null)
        {
            await Banner.MarkSavedAsync(WizardRegion, mark);
        }
    }

    // Work no field shows (here, a drawing): the banner holds the reload while it is in progress.
    private void ToggleDrawing() => Drawing = !Drawing;

    // The same page at another address: a navigation to another path, the banner staying, which forgets the typed fields
    // that are no longer in the page.
    private void OpenElsewhere() => Navigation.NavigateTo(
        Navigation.ToBaseRelativePath(Navigation.Uri).StartsWith(ElsewherePath, StringComparison.Ordinal) ? HomePath : ElsewherePath);
}
