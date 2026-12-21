namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A choice of one option among radio buttons grouped in a fieldset, with an optional legend and error
/// line. It shares its surface with <see cref="LyraCheckBoxList{TValue}"/>: <see cref="Label"/>,
/// <see cref="Disabled"/>, <see cref="AriaDescribedBy"/>, <see cref="Error"/> and the validation state of
/// the form.
/// </summary>
/// <typeparam name="TValue">The value of each option.</typeparam>
public partial class LyraRadioButtonList<TValue>
{
    private readonly string _generatedName = $"lyra-radio-{Guid.NewGuid():N}";

    /// <summary>The options, in order.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<LyraOption<TValue>> Options { get; set; } = Array.Empty<LyraOption<TValue>>();

    /// <summary>
    /// The legend of the group, which names it. Null or blank draws none: the group is then named by the
    /// label of an enclosing <see cref="LyraFormField"/> whose <c>For</c> is
    /// <see cref="LyraInputBase{TValue}.Id"/> (<c>aria-labelledby</c>).
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>The <c>name</c> shared by the radio buttons; the <see cref="LyraInputBase{TValue}.Id"/>, or a generated name, when null.</summary>
    [Parameter]
    public string? Name { get; set; }

    /// <summary>Whether the whole group is disabled.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Whether the choice can be read and the buttons focused but not changed: a click or a key leaves the
    /// value as it is, and the group is not dimmed. Off by default.
    /// </summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>Ids of elements that describe the group, written in its <c>aria-describedby</c> before the error line.</summary>
    [Parameter]
    public string? AriaDescribedBy { get; set; }

    /// <summary>
    /// A message drawn under the choices with the error glyph, as <see cref="LyraFormField.Error"/>
    /// draws it under a field. While it is set the group carries <c>aria-invalid="true"</c> and is
    /// described by the message (<c>{Id}-error</c>, or <c>{Name}-error</c> without an id), after
    /// <see cref="AriaDescribedBy"/>. Null or blank, the default, renders nothing. A validation message
    /// of the enclosing form also marks the group invalid, without drawing a line.
    /// </summary>
    [Parameter]
    public string? Error { get; set; }

    private string GroupName => Name ?? Id ?? _generatedName;
    private bool HasError => !string.IsNullOrWhiteSpace(Error);
    private bool IsInvalid => HasError || AriaInvalid is not null;
    private string ErrorId => $"{Id ?? GroupName}-error";
    private string? DescribedBy => LyraChoiceListParts.DescribedBy(AriaDescribedBy, HasError ? ErrorId : null);

    private static string ItemClass(LyraOption<TValue> option) => LyraChoiceListParts.ItemClass(option.Disabled);

    private bool IsSelected(TValue value) => EqualityComparer<TValue>.Default.Equals(CurrentValue, value);

    private void SelectOption(LyraOption<TValue> option)
    {
        if (!Disabled && !ReadOnly && !option.Disabled)
        {
            CurrentValue = option.Value;
        }
    }

    /// <summary>Never parses: the list sets its value from the button chosen, never from text.</summary>
    /// <param name="value">The text, ignored.</param>
    /// <param name="result">Always the default value.</param>
    /// <param name="validationErrorMessage">The localized "invalid selection" message.</param>
    /// <returns>Always false.</returns>
    protected override bool TryParseValueFromString(string? value, out TValue result, out string validationErrorMessage)
    {
        result = default!;
        validationErrorMessage = Localize("RadioButtonListInvalid");
        return false;
    }
}
