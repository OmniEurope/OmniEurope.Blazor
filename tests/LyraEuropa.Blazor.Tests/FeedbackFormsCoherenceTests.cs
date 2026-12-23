using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// PLAN-007 lot 7: one tone and one fill vocabulary, the behaviour fixes of the feedback and form
/// families, Class on the outermost element, and the selectable card group.
/// </summary>
public sealed class FeedbackFormsCoherenceTests : LyraBunitContext
{
    // ---- progress bar ---------------------------------------------------------------------------

    [Fact]
    public void IndeterminateProgress_WithShowValue_WritesInProgress_NeverAFakePercentage()
    {
        var progress = Render<LyraProgressBar>(parameters => parameters
            .Add(component => component.Indeterminate, true)
            .Add(component => component.ShowValue, true));

        var label = progress.Find(".lyra-progress__label").TextContent;
        Assert.Equal("En cours", label);
        Assert.DoesNotContain("%", label, StringComparison.Ordinal);
        var root = progress.Find("[role=progressbar]");
        Assert.False(root.HasAttribute("aria-valuenow"));
        Assert.False(root.HasAttribute("aria-valuetext"));
    }

    [Fact]
    public void DeterminateProgress_StillWritesItsPercentage_AndValueTextWins()
    {
        var progress = Render<LyraProgressBar>(parameters => parameters
            .Add(component => component.Value, 40)
            .Add(component => component.ShowValue, true));
        Assert.Equal("40 %", progress.Find(".lyra-progress__label").TextContent);

        var named = Render<LyraProgressBar>(parameters => parameters
            .Add(component => component.Indeterminate, true)
            .Add(component => component.ValueText, "3 fichiers sur 12")
            .Add(component => component.ShowValue, true));
        Assert.Equal("3 fichiers sur 12", named.Find(".lyra-progress__label").TextContent);
    }

    [Theory]
    [MemberData(nameof(Tones))]
    public void Progress_EveryTone_HasItsModifier_AndAccentIsTheDefault(LyraTone tone)
    {
        var progress = Render<LyraProgressBar>(parameters => parameters
            .Add(component => component.Value, 10)
            .Add(component => component.Tone, tone));

        Assert.Contains($"lyra-progress--{tone.ToString().ToLowerInvariant()}", progress.Find(".lyra-progress").ClassList);
        Assert.Contains("lyra-progress--accent", Render<LyraProgressBar>().Find(".lyra-progress").ClassList);
        if (tone != LyraTone.Accent)
        {
            // Accent is the colour of the bar itself; every other tone has its own rule.
            Assert.Contains("color:", ShippedLookTests.Body($".lyra-progress--{tone.ToString().ToLowerInvariant()}"), StringComparison.Ordinal);
        }
    }

    public static TheoryData<LyraTone> Tones() => [.. Enum.GetValues<LyraTone>()];

    // ---- badge ----------------------------------------------------------------------------------

    [Theory]
    [InlineData(LyraFill.Tonal, "lyra-badge--tonal")]
    [InlineData(LyraFill.Outline, "lyra-badge--outline")]
    [InlineData(LyraFill.Solid, "lyra-badge--solid")]
    public void Badge_EveryFill_HasItsModifier(LyraFill fill, string expected)
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Fill, fill)
            .AddChildContent("Nouveau"));

        Assert.Contains(expected, badge.Find(".lyra-badge").ClassList);
    }

    [Fact]
    public void Badge_DefaultsToASolidNeutralBadge_AndDrawsItsTextOnce()
    {
        var badge = Render<LyraBadge>(parameters => parameters.AddChildContent("Nouveau"));

        var root = badge.Find(".lyra-badge");
        Assert.Contains("lyra-badge--neutral", root.ClassList);
        Assert.Contains("lyra-badge--solid", root.ClassList);
        Assert.Equal("Nouveau", root.TextContent.Trim());
        Assert.DoesNotContain(root.ClassList, name => name.StartsWith("lyra-badge--ink-", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(LyraFill.Solid, LyraBadgeInk.White, null)]
    [InlineData(LyraFill.Solid, LyraBadgeInk.WhiteOutlined, "lyra-badge--ink-white-outlined")]
    [InlineData(LyraFill.Solid, LyraBadgeInk.Black, "lyra-badge--ink-black")]
    [InlineData(LyraFill.Tonal, LyraBadgeInk.WhiteOutlined, null)]
    [InlineData(LyraFill.Tonal, LyraBadgeInk.Black, null)]
    [InlineData(LyraFill.Outline, LyraBadgeInk.WhiteOutlined, null)]
    [InlineData(LyraFill.Outline, LyraBadgeInk.Black, null)]
    public void Badge_Ink_ChangesTheLettersOfASolidBadgeOnly(LyraFill fill, LyraBadgeInk ink, string? expected)
    {
        var badge = Render<LyraBadge>(parameters => parameters
            .Add(component => component.Fill, fill)
            .Add(component => component.Ink, ink)
            .AddChildContent("Nouveau"));

        var inkClasses = badge.Find(".lyra-badge").ClassList.Where(name => name.StartsWith("lyra-badge--ink-", StringComparison.Ordinal)).ToArray();
        Assert.Equal(expected is null ? [] : [expected], inkClasses);
    }

    [Fact]
    public void Badge_InkRules_OutlineTheWhiteLetters_OrWriteBlackOnTheFillsLightenedForIt()
    {
        // Eight shadows of 1 px, one per direction, all black: the outline the owner validated.
        var outlined = ShippedLookTests.Body(".lyra-badge--solid.lyra-badge--ink-white-outlined");
        Assert.Equal(
            "-1px -1px 0 #000, 0 -1px 0 #000, 1px -1px 0 #000, -1px 0 0 #000, 1px 0 0 #000, -1px 1px 0 #000, 0 1px 0 #000, 1px 1px 0 #000",
            ShippedLookTests.Value(outlined, "text-shadow"));

        // Black letters without any outline, each tone on its own fill lightened for black.
        var black = ShippedLookTests.Body(".lyra-badge--solid.lyra-badge--ink-black");
        Assert.Equal("#000000", ShippedLookTests.Value(black, "color"));
        Assert.DoesNotContain("text-shadow", black, StringComparison.Ordinal);
        Assert.Equal("var(--lyra-badge-solid-black-fill-accent)", ShippedLookTests.Value(black, "background"));
        foreach (var tone in Enum.GetValues<LyraTone>().Where(tone => tone != LyraTone.Accent))
        {
            var name = tone.ToString().ToLowerInvariant();
            var body = ShippedLookTests.Body($".lyra-badge--solid.lyra-badge--ink-black.lyra-badge--{name}");
            Assert.Equal($"var(--lyra-badge-solid-black-fill-{name})", ShippedLookTests.Value(body, "background"));
        }
    }

    // ---- form field -----------------------------------------------------------------------------

    [Fact]
    public void FormField_TakesItsLabelAsText_OrAsMarkup_WhichWins()
    {
        var text = Render<LyraFormField>(parameters => parameters
            .Add(component => component.For, "nom")
            .Add(component => component.Label, "Nom")
            .AddChildContent("<input id=\"nom\" />"));
        Assert.Equal("Nom", text.Find("label.lyra-label").TextContent.Trim());

        var markup = Render<LyraFormField>(parameters => parameters
            .Add(component => component.For, "nom")
            .Add(component => component.Label, "Ignoré")
            .Add(component => component.LabelContent, (RenderFragment)(builder => builder.AddMarkupContent(0, "<em>Nom</em>")))
            .Add(component => component.EndContent, (RenderFragment)(builder => builder.AddMarkupContent(0, "<span class=\"unit\">kg</span>")))
            .AddChildContent("<input id=\"nom\" />"));
        Assert.Equal("Nom", markup.Find("label.lyra-label em").TextContent);
        Assert.DoesNotContain("Ignoré", markup.Markup, StringComparison.Ordinal);
        Assert.NotNull(markup.Find(".lyra-form-field__control > .unit"));
    }

    [Fact]
    public void FormField_Error_IsAnnouncedPolitely_FromARegionThatExistsBeforeIt()
    {
        var field = Render<LyraFormField>(parameters => parameters
            .Add(component => component.Id, "poids")
            .Add(component => component.For, "poids-input")
            .Add(component => component.Label, "Poids")
            .AddChildContent("<input id=\"poids-input\" />"));

        var region = field.Find(".lyra-form-field > .lyra-form-field__message");
        Assert.Equal("polite", region.GetAttribute("aria-live"));
        Assert.Empty(region.Children);

        field.Render(parameters => parameters.Add(component => component.Error, "Trop lourd."));

        region = field.Find(".lyra-form-field > .lyra-form-field__message");
        var error = region.QuerySelector("#poids-error.lyra-form-field__error")!;
        Assert.False(error.HasAttribute("role"));
        Assert.Empty(field.FindAll("[role=alert]"));
        Assert.Equal("Trop lourd.", error.TextContent.Trim());
        Assert.Contains("lyra-form-field--invalid", field.Find(".lyra-form-field").ClassList);
        // Empty, the region keeps one error line (R-12); a validator's own message still takes no room.
        Assert.Equal("1lh", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-form-field__message"), "min-block-size"));
        // A validator's message inside the control takes that line over instead of adding a second one.
        Assert.Equal("1lh", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-form-field__control .lyra-validation-message"), "min-block-size"));
        Assert.Equal("static", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-form-field__control .lyra-validation-message:empty"), "position"));
        Assert.Equal("absolute", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-form-field:has(> .lyra-form-field__control .lyra-validation-message) > .lyra-form-field__message:empty"), "position"));
        // Blazor's ValidationMessage, written only on error, replaces the reserved line at the same distance.
        Assert.Equal("0.125rem", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-form-field__control .validation-message"), "margin-block-start"));
        // The reserved line is the room between two fields (R1-17): its top margin cancels the grid gap above it
        // and leaves the same 0.125rem, and a form of the package keeps no gap of its own between its fields.
        Assert.Equal("calc(0.125rem - var(--lyra-field-gap))", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-form-field__message"), "margin-block-start"));
        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-dynamic-form"), "gap"));
        Assert.Equal("absolute", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-form-field:has(> .lyra-form-field__control .validation-message) > .lyra-form-field__message:empty"), "position"));
        Assert.Equal("absolute", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-validation-message:empty"), "position"));
    }

    // ---- Class on the outermost element ---------------------------------------------------------

    [Fact]
    public void WrappedControls_PutClassOnTheirWrapper_AndIdWithTheAttributesOnTheControl()
    {
        var value = "x";
        var password = Render<LyraPassword>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Id, "secret")
            .Add(component => component.Class, "hote")
            .AddUnmatched("data-probe", "1"));
        Assert.Contains("hote", password.Find(".lyra-password").ClassList);
        Assert.DoesNotContain("hote", password.Find("input").ClassList);
        Assert.Equal("secret", password.Find("input").Id);
        Assert.Equal("1", password.Find("input").GetAttribute("data-probe"));

        var area = Render<LyraTextArea>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Id, "note")
            .Add(component => component.Class, "hote"));
        Assert.Contains("hote", area.Find(".lyra-text-area").ClassList);
        Assert.DoesNotContain("hote", area.Find("textarea").ClassList);
        Assert.Equal("note", area.Find("textarea").Id);

        var withIcon = Render<LyraTextBox>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Class, "hote")
            .Add(component => component.Icon, (RenderFragment)(builder => builder.AddMarkupContent(0, "<i></i>"))));
        Assert.Contains("hote", withIcon.Find(".lyra-text-box-field").ClassList);
        Assert.DoesNotContain("hote", withIcon.Find("input").ClassList);

        var alone = Render<LyraTextBox>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Class, "hote"));
        Assert.Contains("hote", alone.Find("input").ClassList);
    }

    [Fact]
    public void TextAreaCount_IsWrittenThroughTheResources()
    {
        var value = "abc";
        var area = Render<LyraTextArea>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.MaxLength, 10)
            .Add(component => component.ShowCount, true));

        Assert.Equal("3 / 10", area.Find(".lyra-text-area__count").TextContent);
    }

    [Fact]
    public void Numeric_WritesItsDoubleBoundsInTheInvariantCulture()
    {
        decimal value = 1;
        var numeric = Render<LyraNumeric<decimal>>(parameters => parameters
            .BindValue(() => value)
            .Add(component => component.Minimum, 0.5)
            .Add(component => component.Maximum, 1250.75)
            .Add(component => component.Step, 0.25));

        var input = numeric.Find("input");
        Assert.Equal(("0.5", "1250.75", "0.25"), (input.GetAttribute("min"), input.GetAttribute("max"), input.GetAttribute("step")));
    }

    // ---- header ---------------------------------------------------------------------------------

    [Fact]
    public void HeaderLogoWithoutAName_IsNeverANamelessLink()
    {
        var link = Render<LyraHeader>(parameters => parameters
            .Add(component => component.BrandLogo, "logo.svg")
            .Add(component => component.BrandHref, "/")
            .AddChildContent("actions"));
        var linkLogo = link.Find("a.lyra-header__brand img");
        Assert.Equal("Accueil", linkLogo.GetAttribute("alt"));
        Assert.False(linkLogo.HasAttribute("aria-hidden"));

        var label = Render<LyraHeader>(parameters => parameters
            .Add(component => component.BrandLogo, "logo.svg")
            .AddChildContent("actions"));
        Assert.Equal("Logo", label.Find("span.lyra-header__brand img").GetAttribute("alt"));
    }

    // ---- selectable card group ------------------------------------------------------------------

    private static readonly IReadOnlyList<LyraOption<string>> Systems =
    [
        new("linux", "Linux"),
        new("mac", "macOS", Disabled: true),
        new("windows", "Windows"),
        new("bsd", "BSD")
    ];

    [Fact]
    public void CardGroup_IsANamedRadioGroup_WithOneTabStopThatFollowsTheChoice()
    {
        var value = "windows";
        var group = Render<LyraSelectableCardGroup<string, string>>(parameters => parameters
            .Add(component => component.Options, Systems)
            .Add(component => component.Label, "Système")
            .BindValue(() => value, next => value = next));

        var root = group.Find(".lyra-selectable-card-group");
        Assert.Equal("radiogroup", root.GetAttribute("role"));
        Assert.Equal("Système", root.GetAttribute("aria-label"));
        var cards = group.FindAll("button.lyra-selectable-card");
        Assert.Equal(["radio", "radio", "radio", "radio"], cards.Select(card => card.GetAttribute("role")));
        Assert.Equal(["false", "false", "true", "false"], cards.Select(card => card.GetAttribute("aria-checked")));
        Assert.Equal(["-1", "-1", "0", "-1"], cards.Select(card => card.GetAttribute("tabindex")));
        Assert.Equal("true", cards[1].GetAttribute("aria-disabled"));

        cards[0].Click();
        Assert.Equal("linux", value);
    }

    [Fact]
    public void CardGroup_ArrowsMoveTheChoiceAmongTheAvailableCards()
    {
        var value = "linux";
        var group = Render<LyraSelectableCardGroup<string, string>>(parameters => parameters
            .Add(component => component.Options, Systems)
            .BindValue(() => value, next => value = next));

        // macOS is disabled: the arrow skips it.
        group.FindAll("button.lyra-selectable-card")[0].KeyDown("ArrowDown");
        Assert.Equal("windows", value);
        group.Render(parameters => parameters.Add(component => component.Value, value));
        Assert.Equal("0", group.FindAll("button.lyra-selectable-card")[2].GetAttribute("tabindex"));

        group.FindAll("button.lyra-selectable-card")[2].KeyDown("ArrowUp");
        Assert.Equal("linux", value);
        group.FindAll("button.lyra-selectable-card")[0].KeyDown("ArrowLeft");
        Assert.Equal("bsd", value);
        group.FindAll("button.lyra-selectable-card")[3].KeyDown("Home");
        Assert.Equal("linux", value);
        group.FindAll("button.lyra-selectable-card")[0].KeyDown("End");
        Assert.Equal("bsd", value);
    }

    [Fact]
    public void CardGroup_WithoutAChoice_PutsTheFirstAvailableCardInTheTabOrder()
    {
        string? value = null;
        var group = Render<LyraSelectableCardGroup<string, string?>>(parameters => parameters
            .Add(component => component.Options, [new LyraOption<string>("mac", "macOS", Disabled: true), new LyraOption<string>("linux", "Linux")])
            .BindValue(() => value));

        Assert.Equal(["-1", "0"], group.FindAll("button.lyra-selectable-card").Select(card => card.GetAttribute("tabindex")));
    }

    [Fact]
    public void CardGroup_Multiple_IsAGroupOfCheckBoxesBindingTheChosenValuesInCardOrder()
    {
        IReadOnlyList<string> value = ["bsd"];
        var group = Render<LyraSelectableCardGroup<string, IReadOnlyList<string>>>(parameters => parameters
            .Add(component => component.Options, Systems)
            .Add(component => component.Multiple, true)
            .BindValue(() => value, next => value = next));

        Assert.Equal("group", group.Find(".lyra-selectable-card-group").GetAttribute("role"));
        var cards = group.FindAll("button.lyra-selectable-card");
        Assert.All(cards, card => Assert.Equal("checkbox", card.GetAttribute("role")));
        Assert.All(cards, card => Assert.False(card.HasAttribute("tabindex")));

        cards[0].Click();
        Assert.Equal(["linux", "bsd"], value);
        group.Render(parameters => parameters.Add(component => component.Value, value));
        group.FindAll("button.lyra-selectable-card")[3].Click();
        Assert.Equal(["linux"], value);
        group.FindAll("button.lyra-selectable-card")[1].Click();
        Assert.Equal(["linux"], value);
    }

    [Fact]
    public void CardGroup_TakesCardsWrittenInside_EachStandingForItsChoice()
    {
        var value = "b";
        var group = Render<LyraSelectableCardGroup<string, string>>(parameters => parameters
            .BindValue(() => value, next => value = next)
            .AddChildContent<LyraSelectableCard>(card => card.Add(c => c.Title, "A").Add(c => c.Choice, "a"))
            .AddChildContent<LyraSelectableCard>(card => card.Add(c => c.Title, "B").Add(c => c.Choice, "b")));

        var cards = group.FindAll("button.lyra-selectable-card");
        Assert.Equal(["false", "true"], cards.Select(card => card.GetAttribute("aria-checked")));

        cards[0].Click();
        Assert.Equal("a", value);
        // The cards redraw on their own: their parameters did not change, the group's value did.
        Assert.Equal(["true", "false"], group.FindAll("button.lyra-selectable-card").Select(card => card.GetAttribute("aria-checked")));
    }

    [Fact]
    public void CardGroup_RefusesACardOfAnotherTypeAndABindingThatDoesNotMatchMultiple()
    {
        var value = "a";
        Assert.Throws<InvalidOperationException>(() => Render<LyraSelectableCardGroup<string, string>>(parameters => parameters
            .BindValue(() => value)
            .AddChildContent<LyraSelectableCard>(card => card.Add(c => c.Title, "Un").Add(c => c.Choice, 1))));

        Assert.Throws<InvalidOperationException>(() => Render<LyraSelectableCardGroup<string, string>>(parameters => parameters
            .Add(component => component.Options, Systems)
            .Add(component => component.Multiple, true)
            .BindValue(() => value)));
    }

    [Fact]
    public void Card_Alone_BindsABoolean()
    {
        var picked = new List<bool>();
        var card = this.RenderDockerCard(false, picked);

        Assert.False(card.Find("button").HasAttribute("tabindex"));
        card.Find("button").Click();
        Assert.Equal([true], picked);
    }
}
