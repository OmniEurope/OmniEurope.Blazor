using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The criteria of a new password: which are met, the level they add up to, and what the host and a screen reader are told.</summary>
public sealed class PasswordStrengthTests : LyraBunitContext
{
    private IRenderedComponent<LyraPasswordStrength> RenderFor(string? value, Action<ComponentParameterCollectionBuilder<LyraPasswordStrength>>? more = null) =>
        Render<LyraPasswordStrength>(parameters =>
        {
            parameters.Add(component => component.Value, value);
            more?.Invoke(parameters);
        });

    private static void LengthOnly(ComponentParameterCollectionBuilder<LyraPasswordStrength> parameters, int length) => parameters
        .Add(component => component.MinimumLength, length)
        .Add(component => component.RequireUppercase, false)
        .Add(component => component.RequireLowercase, false)
        .Add(component => component.RequireDigit, false)
        .Add(component => component.RequireNonAlphanumeric, false);

    // One character per criterion, in the order length, uppercase, lowercase, digit, non-alphanumeric.
    private static string Pattern(IRenderedComponent<LyraPasswordStrength> strength) =>
        string.Concat(strength.FindAll("li").Select(item => item.ClassList.Contains("lyra-password-strength__criterion--met") ? '1' : '0'));

    [Theory]
    [InlineData(null, "00000")]
    [InlineData("", "00000")]
    [InlineData("abcdefg", "00100")]
    [InlineData("abcdefgh", "10100")]
    [InlineData("A", "01000")]
    [InlineData("7", "00010")]
    [InlineData(" ", "00001")]
    // Read as ASP.NET Core Identity reads them: an accented capital is no uppercase letter, an Arabic digit no digit.
    [InlineData("É", "00001")]
    [InlineData("٣", "00001")]
    [InlineData("Abcdef1!", "11111")]
    public void EachCriterion_IsMetByItsOwnCharacters(string? value, string expected) =>
        Assert.Equal(expected, Pattern(RenderFor(value)));

    [Theory]
    [InlineData("a", "danger", "Faible")]
    [InlineData("abcdefgh", "danger", "Faible")]
    [InlineData("Abcdefgh", "warning", "Moyenne")]
    [InlineData("Abcdefg1", "warning", "Moyenne")]
    [InlineData("Abcdefghijklm1", "warning", "Moyenne")]
    [InlineData("Abcdef1!", "accent", "Bonne")]
    [InlineData("Abcdefghij1", "warning", "Moyenne")]
    [InlineData("Abcdefghij1!", "success", "Forte")]
    // Long enough for strong, but four different characters only.
    [InlineData("Aa1!Aa1!Aa1!", "accent", "Bonne")]
    public void TheLevel_IsGoodOnceThePolicyIsMet_AndStrongWithAMargin(string value, string tone, string level)
    {
        var bar = RenderFor(value).Find("[role=progressbar]");

        Assert.Contains($"lyra-progress--{tone}", bar.ClassList);
        Assert.Equal(level, bar.GetAttribute("aria-valuetext"));
        Assert.Equal(level, bar.QuerySelector(".lyra-progress__label")!.TextContent);
    }

    [Theory]
    [InlineData("", 0, "danger")]
    [InlineData("abcde", 25, "danger")]
    [InlineData("abcdefghij", 50, "accent")]
    [InlineData("abcdefghijkl", 75, "accent")]
    [InlineData("abcdefghijklmn", 100, "success")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaa", 58, "accent")]
    public void APolicyOfLengthAlone_ShowsOneCriterion_AndFillsAsTheTextGrows(string value, int percentage, string tone)
    {
        var strength = RenderFor(value, parameters => LengthOnly(parameters, 10));

        Assert.Equal("Au moins 10 caractères", Assert.Single(strength.FindAll("li > span")).FirstChild!.TextContent);
        var bar = strength.Find("[role=progressbar]");
        Assert.Equal(percentage.ToString(CultureInfo.InvariantCulture), bar.GetAttribute("aria-valuenow"));
        Assert.Contains($"lyra-progress--{tone}", bar.ClassList);
    }

    [Fact]
    public void ACriterionSwitchedOff_LeavesTheListAndTheCount()
    {
        var strength = RenderFor("abcdefg1", parameters => parameters
            .Add(component => component.RequireUppercase, false)
            .Add(component => component.RequireNonAlphanumeric, false));

        Assert.Equal("111", Pattern(strength));
        Assert.True(strength.Instance.Satisfied);
        Assert.Equal("Robustesse du mot de passe, Bonne. Critères remplis : 3 sur 3", strength.Find("[role=status]").TextContent);
    }

    [Fact]
    public void WithoutAnyCriterion_NoListIsDrawn_AndTheValueIsAccepted()
    {
        var strength = RenderFor("abc", parameters => LengthOnly(parameters, 0));

        Assert.Empty(strength.FindAll("ul"));
        Assert.True(strength.Instance.Satisfied);
        Assert.Equal("Bonne", strength.Find("[role=progressbar]").GetAttribute("aria-valuetext"));
    }

    [Fact]
    public void TheHost_IsToldOncePerChange_NotAtEveryKey()
    {
        var told = new List<bool>();
        var strength = RenderFor("A", parameters => parameters.Add(component => component.SatisfiedChanged, told.Add));
        Assert.Empty(told);

        void Type(string value) => strength.Render(parameters => parameters.Add(component => component.Value, value));
        Type("Abcdef1");
        Type("Abcdef1!");
        Type("Abcdef1!x");
        Assert.Equal([true], told);

        Type("Abcdef");
        Type(string.Empty);
        Assert.Equal([true, false], told);
        Assert.False(strength.Instance.Satisfied);
    }

    [Fact]
    public void AValueAlreadyAccepted_AndAPolicyMadeStricter_AreToldToo()
    {
        var told = new List<bool>();
        var strength = RenderFor("Abcdef1!", parameters => parameters.Add(component => component.SatisfiedChanged, told.Add));
        Assert.Equal([true], told);

        strength.Render(parameters => parameters.Add(component => component.MinimumLength, 12));
        Assert.Equal([true, false], told);
    }

    [Fact]
    public void TheState_IsReadWithoutColour_AndThePasswordIsNeverWritten()
    {
        var strength = RenderFor("Secret-word");

        var items = strength.FindAll("li");
        Assert.Equal("Au moins une lettre majuscule, rempli", items[1].TextContent.Trim());
        Assert.Equal("Au moins un chiffre, non rempli", items[3].TextContent.Trim());
        Assert.NotEqual(items[1].QuerySelector("svg")!.InnerHtml, items[3].QuerySelector("svg")!.InnerHtml);
        Assert.Equal("polite", strength.Find("[role=status]").GetAttribute("aria-live"));
        Assert.Equal("Robustesse du mot de passe, Moyenne. Critères remplis : 4 sur 5", strength.Find("[role=status]").TextContent);
        Assert.DoesNotContain("Secret-word", strength.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void WhileNothingIsTyped_TheBarKeepsItsPlaceHidden_AndNothingIsAnnounced()
    {
        var strength = RenderFor(null);

        Assert.Contains("lyra-password-strength__meter--empty", strength.Find(".lyra-password-strength__meter").ClassList);
        Assert.Equal(string.Empty, strength.Find("[role=status]").TextContent);

        strength.Render(parameters => parameters.Add(component => component.Value, "a"));
        Assert.DoesNotContain("lyra-password-strength__meter--empty", strength.Find(".lyra-password-strength__meter").ClassList);
    }

    [Fact]
    public void Label_NamesTheGroupAndTheBar()
    {
        var strength = RenderFor("a", parameters => parameters.Add(component => component.Label, "Force").Add(component => component.Id, "criteria"));

        var root = strength.Find("#criteria");
        Assert.Equal("group", root.GetAttribute("role"));
        Assert.Equal("Force", root.GetAttribute("aria-label"));
        Assert.Equal("Force", strength.Find("[role=progressbar]").GetAttribute("aria-label"));
    }

    [Fact]
    public void ANegativeLength_IsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderFor("a", parameters => parameters.Add(component => component.MinimumLength, -1)));
}
