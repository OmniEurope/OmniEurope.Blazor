using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The size of a one-line field (recette R-052): a small drop-down sits on the line of small
/// buttons in a toolbar. The class lands on the field element of every one-line control; the
/// stylesheet gives it the height of the button of the same size.
/// </summary>
public sealed class InputSizeTests : LyraBunitContext
{
    private static readonly IReadOnlyList<LyraOption<int>> Options = [new LyraOption<int>(0, "Normal"), new LyraOption<int>(1, "Build")];

    [Theory]
    [InlineData(LyraControlSize.Small, "lyra-input--small")]
    [InlineData(LyraControlSize.Large, "lyra-input--large")]
    public void EveryOneLineField_CarriesItsSizeOnTheFieldElement(LyraControlSize size, string sizeClass)
    {
        var value = 0;
        var text = "";
        DateOnly? day = null;
        TimeOnly? time = null;
        DateTime? moment = null;
        var fields = new[]
        {
            Render<LyraDropDown<int>>(parameters => parameters.Add(c => c.Options, Options).Add(c => c.Value, value).Add(c => c.ValueExpression, () => value).Add(c => c.Size, size)).Find("select"),
            Render<LyraTextBox>(parameters => parameters.Add(c => c.Value, text).Add(c => c.ValueExpression, () => text).Add(c => c.Size, size)).Find("input"),
            Render<LyraPassword>(parameters => parameters.Add(c => c.Value, text).Add(c => c.ValueExpression, () => text).Add(c => c.Size, size)).Find("input"),
            Render<LyraNumeric<int>>(parameters => parameters.Add(c => c.Value, value).Add(c => c.ValueExpression, () => value).Add(c => c.Size, size)).Find("input"),
            Render<LyraDatePicker>(parameters => parameters.Add(c => c.Value, day).Add(c => c.ValueExpression, () => day).Add(c => c.Size, size)).Find("input"),
            Render<LyraTimePicker>(parameters => parameters.Add(c => c.Value, time).Add(c => c.ValueExpression, () => time).Add(c => c.Size, size)).Find("input"),
            Render<LyraDateTimePicker>(parameters => parameters.Add(c => c.Value, moment).Add(c => c.ValueExpression, () => moment).Add(c => c.Size, size)).Find("input"),
            Render<LyraAutocomplete<string>>(parameters => parameters.Add(c => c.Value, text).Add(c => c.ValueExpression, () => text).Add(c => c.Size, size)
                .Add(c => c.Search, (_, _) => Task.FromResult<IReadOnlyList<LyraOption<string>>>([]))).Find("input")
        };

        Assert.All(fields, field => Assert.Contains(sizeClass, field.ClassList));
    }

    [Fact]
    public void WithoutSize_AFieldKeepsTheControlHeight_AndTheStylesheetMatchesTheButtons()
    {
        var value = 0;
        var select = Render<LyraDropDown<int>>(parameters => parameters.Add(c => c.Options, Options).Add(c => c.Value, value).Add(c => c.ValueExpression, () => value)).Find("select");

        Assert.DoesNotContain(select.ClassList, name => name.StartsWith("lyra-input--", StringComparison.Ordinal));
        var css = StylesheetSource.Read();
        Assert.Contains("select.lyra-input.lyra-input--small:not([multiple]):not([size]) { block-size: max(1.5rem, calc(var(--lyra-control-height) - 0.5rem));", css, StringComparison.Ordinal);
        Assert.Contains("--lyra-button-size: calc(var(--lyra-control-height) - 0.5rem);", css, StringComparison.Ordinal);
        // Both floored at 24 px (WCAG 2.5.8): the button by its min-height, the field by its block size.
        Assert.Contains("min-height: max(1.5rem, var(--lyra-button-size, var(--lyra-control-height)));", css, StringComparison.Ordinal);
    }
}
