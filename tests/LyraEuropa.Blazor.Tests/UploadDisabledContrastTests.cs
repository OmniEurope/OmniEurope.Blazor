namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A disabled upload keeps its text readable (an accessibility audit of colour contrast passes on it): the zone
/// and the field are no longer faded as a whole, which took their text below 4.5:1, but drawn on the muted
/// surface with the muted text, a pair every theme keeps at 4.5:1 (<see cref="ThemeContrastMatrixTests"/>). Only
/// the decorative disc fades. The hint, readable even while the control is disabled, keeps its colour.
/// </summary>
public sealed class UploadDisabledContrastTests
{
    [Fact]
    public void TheDisabledZoneAndField_FadeNoText()
    {
        var faded = ShippedLookTests.Rules()
            .Where(rule => rule.Selector.Contains(".lyra-upload--disabled", StringComparison.Ordinal)
                && rule.Body.Contains("opacity", StringComparison.Ordinal))
            .Select(rule => rule.Selector)
            .ToArray();

        Assert.Equal([".lyra-upload--disabled .lyra-upload__disc"], faded);
    }

    [Fact]
    public void TheDisabledZone_IsTheMutedSurface_AndItsTextTheMutedText()
    {
        Assert.Equal("var(--lyra-color-surface-muted)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-upload--disabled .lyra-upload__zone"), "background"));
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-upload--disabled :is(.lyra-upload__prompt, .lyra-upload__browse)"), "color"));
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-upload__hint"), "color"));
    }

    [Fact]
    public void TheDisabledField_AndItsButton_AreTheMutedSurface_AndTheMutedText()
    {
        var body = ShippedLookTests.Body(".lyra-upload--disabled .lyra-upload__field > :is(.lyra-upload__field-value, .lyra-upload__field-button)");
        Assert.Equal("var(--lyra-color-surface-muted)", ShippedLookTests.Value(body, "background"));
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(body, "color"));
    }

    [Fact]
    public void TheDisabledFieldRule_ComesAfterTheHoverOfTheField_SoAPointerOverItChangesNothing()
    {
        var selectors = ShippedLookTests.Rules().Select(rule => rule.Selector).ToList();
        var hover = selectors.IndexOf(".lyra-upload__field:hover > .lyra-upload__field-button");
        var disabled = selectors.IndexOf(".lyra-upload--disabled .lyra-upload__field > :is(.lyra-upload__field-value, .lyra-upload__field-button)");

        Assert.True(hover >= 0 && disabled > hover, $"hover rule at {hover}, disabled rule at {disabled}");
    }
}
