using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// A secret that is not the user's login password (a vault value): a masked text field that password
/// managers leave alone, with the same eye as a password field.
/// </summary>
public sealed class PasswordIgnoreManagersTests : LyraBunitContext
{
    private string _value = "s3cret";

    [Fact]
    public void IgnorePasswordManagers_IsAMaskedTextField_MarkedForManagersToSkip()
    {
        var field = Render<LyraPassword>(parameters => parameters
            .Add(component => component.Value, _value)
            .Add(component => component.ValueExpression, () => _value)
            .Add(component => component.IgnorePasswordManagers, true));

        var input = field.Find("input");
        Assert.Equal("text", input.GetAttribute("type"));
        Assert.Contains("lyra-password__input--masked", input.ClassList);
        Assert.Equal("off", input.GetAttribute("autocomplete"));
        Assert.Equal("true", input.GetAttribute("data-lpignore"));
        Assert.Equal("true", input.GetAttribute("data-1p-ignore"));
        Assert.Equal("true", input.GetAttribute("data-bwignore"));
        Assert.Equal("other", input.GetAttribute("data-form-type"));

        field.Find(".lyra-password__toggle").Click();

        Assert.DoesNotContain("lyra-password__input--masked", field.Find("input").ClassList);
        Assert.Equal("text", field.Find("input").GetAttribute("type"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Input_IsMarkedSensitive_MaskedOrRevealed(bool ignoreManagers)
    {
        var field = Render<LyraPassword>(parameters => parameters
            .Add(component => component.Value, _value)
            .Add(component => component.ValueExpression, () => _value)
            .Add(component => component.IgnorePasswordManagers, ignoreManagers));

        Assert.True(field.Find("input").HasAttribute("data-lyra-sensitive"));

        field.Find(".lyra-password__toggle").Click();

        Assert.Equal("text", field.Find("input").GetAttribute("type"));
        Assert.True(field.Find("input").HasAttribute("data-lyra-sensitive"));
    }

    [Fact]
    public void ByDefault_StaysAPasswordField()
    {
        var field = Render<LyraPassword>(parameters => parameters
            .Add(component => component.ValueExpression, () => _value));

        var input = field.Find("input");
        Assert.Equal("password", input.GetAttribute("type"));
        Assert.Equal("current-password", input.GetAttribute("autocomplete"));
        Assert.Null(input.GetAttribute("data-lpignore"));
        Assert.DoesNotContain("lyra-password__input--masked", input.ClassList);
    }
}
