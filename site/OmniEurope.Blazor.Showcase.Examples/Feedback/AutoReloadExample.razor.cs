using Microsoft.AspNetCore.Components.Forms;

namespace OmniEurope.Blazor.Showcase.Examples.Feedback;

/// <summary>
/// A form next to a banner that reloads on its own: a name refused by the validation stays in its field and holds the
/// reload; a booking added empties the form, and nothing then holds it.
/// </summary>
public partial class AutoReloadExample
{
    private AutoReloadModel Model { get; } = new();

    private EditContext Context { get; set; } = default!;

    private string? Error { get; set; }

    private string? Status { get; set; }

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
}
