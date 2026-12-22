namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What an <see cref="Components.LyraFormField"/> cascades to its control: the id its label names
/// (<c>For</c>) and the id of the label itself. A control that is not a native labelable element (an
/// editable <c>div</c>, a radio group, a fieldset without legend), which a <c>label for</c> cannot name,
/// points <c>aria-labelledby</c> at the label instead.
/// </summary>
/// <param name="controlId">The id the label names.</param>
/// <param name="labelId">The id of the label element.</param>
internal sealed class LyraFormFieldLabel(string controlId, string labelId)
{
    public string ControlId { get; } = controlId;
    public string LabelId { get; } = labelId;

    /// <summary>
    /// The label id when <paramref name="controlId"/> is the control the label names, else null: a
    /// control only takes the name of a label written for it.
    /// </summary>
    internal static string? For(LyraFormFieldLabel? field, string? controlId) =>
        field is not null && !string.IsNullOrWhiteSpace(controlId) && string.Equals(field.ControlId, controlId, StringComparison.Ordinal)
            ? field.LabelId
            : null;
}
