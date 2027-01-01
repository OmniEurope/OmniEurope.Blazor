using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The app bar pieces the showcase used to draw with its own stylesheet (PLAN-004 lot 9), now in the
/// package: the indicator dot of a button, the icon of a text box, the brand of the header, the avatar
/// and the identity header of the account menu, the icon and description of a menu item, and the
/// error line of a radio list. Each is checked rendered, with its accessibility attributes, absent
/// when not asked for, and against the stylesheet rules that draw it.
/// </summary>
public sealed class AppBarComponentTests : LyraBunitContext
{
    // ---- LyraButton.Indicator ----

    [Fact]
    public void ButtonIndicator_DrawsADecorativeDot_AndTheNameKeepsTheMeaning()
    {
        var button = Render<LyraButton>(parameters => parameters
            .Add(component => component.Variant, LyraButtonVariant.Ghost)
            .Add(component => component.Label, "Notifications, 3 non lues")
            .Add(component => component.Indicator, true)
            .AddChildContent("B"));

        var root = button.Find("button");
        Assert.Contains("lyra-button--indicator", root.ClassName, StringComparison.Ordinal);
        Assert.Equal("Notifications, 3 non lues", root.GetAttribute("aria-label"));
        var dot = root.QuerySelector(":scope > .lyra-button__indicator");
        Assert.NotNull(dot);
        Assert.Equal("true", dot!.GetAttribute("aria-hidden"));
        Assert.Equal(string.Empty, dot.TextContent);

        // Outside the content span, so an icon alone still makes the button square.
        Assert.Null(root.QuerySelector(".lyra-button__content .lyra-button__indicator"));
    }

    [Fact]
    public void ButtonIndicator_IsAbsentByDefault()
    {
        var button = Render<LyraButton>(parameters => parameters.AddChildContent("B"));

        Assert.Empty(button.FindAll(".lyra-button__indicator"));
        Assert.DoesNotContain("lyra-button--indicator", button.Find("button").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void ButtonIndicator_IsTheDangerFillRingedByTheSurface_AtTheTopEndCorner()
    {
        Assert.Equal("relative", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-button--indicator"), "position"));
        var dot = ShippedLookTests.Body(".lyra-button__indicator");
        Assert.Equal("var(--lyra-color-danger-fill)", ShippedLookTests.Value(dot, "background"));
        Assert.Equal("0 0 0 2px var(--lyra-color-surface)", ShippedLookTests.Value(dot, "box-shadow"));
        Assert.Equal("absolute", ShippedLookTests.Value(dot, "position"));
        // 5 px from the outer edge, as the mockup places it: the offset is taken inside the border.
        Assert.Equal("calc(5px - var(--lyra-button-border-width, 1px))", ShippedLookTests.Value(dot, "inset-inline-end"));
        Assert.Equal("none", ShippedLookTests.Value(dot, "pointer-events"));
    }

    // ---- LyraTextBox.Icon ----

    [Fact]
    public void TextBoxIcon_LiesOverTheStartOfTheField_Decoratively()
    {
        var value = string.Empty;
        var box = Render<LyraTextBox>(parameters => parameters
            .Add(component => component.Id, "search")
            .Add(component => component.Type, LyraTextBoxType.Search)
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.AriaDescribedBy, "search-help")
            .AddUnmatched("aria-label", "Rechercher")
            .Add(component => component.Icon, builder =>
            {
                builder.OpenComponent<LyraIcon>(0);
                builder.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Search);
                builder.CloseComponent();
            }));

        var field = box.Find(".lyra-text-box-field");
        var icon = field.QuerySelector(":scope > .lyra-text-box-field__icon");
        Assert.NotNull(icon);
        Assert.Equal("true", icon!.GetAttribute("aria-hidden"));
        Assert.NotNull(icon.QuerySelector("svg.lyra-icon"));

        var input = field.QuerySelector(":scope > input")!;
        Assert.Equal("search", input.Id);
        Assert.Equal("search", input.GetAttribute("type"));
        Assert.Equal("Rechercher", input.GetAttribute("aria-label"));
        Assert.Equal("search-help", input.GetAttribute("aria-describedby"));
        Assert.Contains("lyra-text-box--icon", input.ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void TextBoxIcon_IsAbsentByDefault_AndTheInputStandsAlone()
    {
        var value = string.Empty;
        var box = Render<LyraTextBox>(parameters => parameters
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value));

        Assert.Equal("INPUT", box.Nodes.OfType<AngleSharp.Dom.IElement>().Single().TagName);
        Assert.DoesNotContain("lyra-text-box--icon", box.Find("input").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void TextBoxIcon_IsMutedAndClickThrough_AndTheTextStartsAfterIt()
    {
        var icon = ShippedLookTests.Body(".lyra-text-box-field__icon");
        Assert.Equal("var(--lyra-color-text-muted)", ShippedLookTests.Value(icon, "color"));
        Assert.Equal("none", ShippedLookTests.Value(icon, "pointer-events"));
        // 30 px at the drawn control size, scaled with the control like the field's side padding.
        Assert.Equal("calc(1.875rem * var(--lyra-control-scale, 1))", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-input.lyra-text-box--icon"), "padding-inline-start"));
    }

    // ---- LyraIcon tooltip ----

    [Fact]
    public void IconTitleAttribute_BecomesTheSvgTitle_SoTheTooltipShows()
    {
        // A title attribute on an svg shows no tooltip; a <title> child does (recette R-077).
        var icon = Render<LyraIcon>(parameters => parameters
            .Add(component => component.Name, LyraIconName.WifiHigh)
            .AddUnmatched("title", "Connected to backend"));

        Assert.Equal("Connected to backend", icon.Find("svg > title").TextContent);
    }

    [Fact]
    public void IconWithoutTitleOrName_HasNoSvgTitle()
    {
        var icon = Render<LyraIcon>(parameters => parameters.Add(component => component.Name, LyraIconName.WifiHigh));

        Assert.Empty(icon.FindAll("svg > title"));
    }

    // ---- LyraTextBox.Debounce ----

    [Fact]
    public async Task TextBoxDebounce_RaisesOnlyTheLastValue_AfterThePause()
    {
        var clock = new ManualTimeProvider();
        Services.AddSingleton<TimeProvider>(clock);
        var raised = new List<string>();
        var box = RenderRaisingTextBox(raised, TimeSpan.FromMilliseconds(150));

        var input = box.Find("input");
        var first = input.InputAsync(new ChangeEventArgs { Value = "a" });
        clock.Advance(TimeSpan.FromMilliseconds(149));
        var second = input.InputAsync(new ChangeEventArgs { Value = "ab" });
        clock.Advance(TimeSpan.FromMilliseconds(149));
        var third = input.InputAsync(new ChangeEventArgs { Value = "abc" });
        clock.Advance(TimeSpan.FromMilliseconds(149));

        Assert.Equal(1, clock.Pending);
        Assert.Empty(raised);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        await Task.WhenAll(first, second, third);
        Assert.Equal(["abc"], raised);
    }

    [Fact]
    public async Task TextBoxDebounce_IsOffByDefault_EveryKeystrokeRaises()
    {
        var raised = new List<string>();
        var box = RenderRaisingTextBox(raised);

        await box.Find("input").InputAsync(new ChangeEventArgs { Value = "a" });
        await box.Find("input").InputAsync(new ChangeEventArgs { Value = "ab" });

        Assert.Equal(["a", "ab"], raised);
    }

    [Fact]
    public async Task TextBoxDebounce_ANewKeystrokeCancelsTheWaitingOne_AndOnlyItsTextIsRaised()
    {
        // No race on the clock: the first keystroke waits an hour, so only the second one can cancel it, and the second
        // waits a millisecond, so it is the one raised. A cleared field (no value) raises an empty text.
        var raised = new List<string>();
        var value = "x";
        void Parameters(ComponentParameterCollectionBuilder<LyraTextBox> parameters, TimeSpan pause) => parameters
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.ValueChanged, (string next) => raised.Add(next))
            .Add(component => component.Debounce, pause);
        var box = Render<LyraTextBox>(parameters => Parameters(parameters, TimeSpan.FromHours(1)));
        var first = box.Find("input").InputAsync(new ChangeEventArgs { Value = "a" });

        box.Render(parameters => Parameters(parameters, TimeSpan.FromMilliseconds(1)));
        await box.Find("input").InputAsync(new ChangeEventArgs { Value = null });
        await first;

        Assert.Equal([string.Empty], raised);
    }

    /// <summary>An empty text box that records every value it raises; a debounce is set only when one is given.</summary>
    private IRenderedComponent<LyraTextBox> RenderRaisingTextBox(List<string> raised, TimeSpan? debounce = null)
    {
        var value = string.Empty;
        return Render<LyraTextBox>(parameters =>
        {
            parameters
                .Add(component => component.Value, value)
                .Add(component => component.ValueExpression, () => value)
                .Add(component => component.ValueChanged, (string next) => raised.Add(next));
            if (debounce is { } pause)
            {
                parameters.Add(component => component.Debounce, pause);
            }
        });
    }

    // ---- LyraHeader.Brand, BrandLogo ----

    [Fact]
    public void HeaderBrand_ShowsADecorativeLogoAndTheNameAsText()
    {
        var header = Render<LyraHeader>(parameters => parameters
            .Add(component => component.Brand, "Boutique")
            .Add(component => component.BrandLogo, "logo.svg")
            .AddChildContent("<button type=\"button\" class=\"lyra-sidebar-toggle\">menu</button>"));

        var root = header.Find("header");
        Assert.Contains("lyra-header--branded", root.ClassName, StringComparison.Ordinal);
        var logo = header.Find(".lyra-header__brand > img.lyra-header__logo-image");
        Assert.Equal("logo.svg", logo.GetAttribute("src"));
        Assert.Equal(string.Empty, logo.GetAttribute("alt"));
        Assert.Equal("true", logo.GetAttribute("aria-hidden"));
        Assert.Equal("Boutique", header.Find(".lyra-header__brand > .lyra-header__brand-name").TextContent);
        Assert.Null(header.Find(".lyra-header__brand-name").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void HeaderBrand_IsAbsentByDefault()
    {
        var header = Render<LyraHeader>(parameters => parameters.AddChildContent("Titre"));

        Assert.Empty(header.FindAll(".lyra-header__brand"));
        Assert.DoesNotContain("lyra-header--branded", header.Find("header").ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void HeaderBrand_TheToggleStaysAtTheEdge()
    {
        Assert.Equal("-1", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-header--branded > .lyra-sidebar-toggle"), "order"));
    }

    // ---- LyraProfileMenu: avatar trigger and header ----

    [Fact]
    public void ProfileMenu_WithoutSummary_DrawsTheAvatar_NamedByTheLabel()
    {
        var menu = Render<LyraProfileMenu>(parameters => parameters
            .Add(component => component.Label, "Compte de Camille Martin"));

        Assert.Contains("lyra-profile-menu--avatar", menu.Find(".lyra-profile-menu").ClassName, StringComparison.Ordinal);
        var trigger = menu.Find("button.lyra-profile-menu__trigger");
        Assert.Equal("Compte de Camille Martin", trigger.GetAttribute("aria-label"));
        Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        var avatar = trigger.QuerySelector(":scope > .lyra-disc.lyra-profile-menu__avatar")!;
        Assert.Equal("true", avatar.GetAttribute("aria-hidden"));
        Assert.NotNull(avatar.QuerySelector("svg.lyra-icon"));
        Assert.Null(avatar.QuerySelector(".lyra-profile-menu__initials"));
    }

    [Fact]
    public void ProfileMenu_Initials_ReplaceTheUserGlyph()
    {
        var menu = Render<LyraProfileMenu>(parameters => parameters
            .Add(component => component.Initials, " ST ")
            .Add(component => component.Label, "Compte"));

        var avatar = menu.Find(".lyra-profile-menu__trigger > .lyra-profile-menu__avatar");
        Assert.Equal("ST", avatar.QuerySelector(".lyra-profile-menu__initials")!.TextContent);
        Assert.Null(avatar.QuerySelector("svg"));
    }

    [Fact]
    public void ProfileMenu_WithASummary_KeepsItAndDrawsNoAvatar()
    {
        var menu = Render<LyraProfileMenu>(parameters => parameters
            .Add(component => component.SummaryContent, (RenderFragment)(builder => builder.AddContent(0, "Camille")))
            .Add(component => component.Initials, "CA"));

        Assert.DoesNotContain("lyra-profile-menu--avatar", menu.Find(".lyra-profile-menu").ClassName, StringComparison.Ordinal);
        Assert.Equal("Camille", menu.Find(".lyra-profile-menu__trigger").TextContent.Trim());
        Assert.Empty(menu.FindAll(".lyra-profile-menu__avatar"));
    }

    [Fact]
    public void ProfileMenuHeader_SitsOutsideTheMenuRole_BesideALargeAvatar()
    {
        var menu = Render<LyraProfileMenu>(parameters => parameters
            .Add(component => component.Initials, "ST")
            .Add(component => component.HeaderContent, (RenderFragment)(builder =>
            {
                builder.OpenElement(0, "strong");
                builder.AddContent(1, "Camille Martin");
                builder.CloseElement();
                builder.OpenElement(2, "span");
                builder.AddContent(3, "Administrateur");
                builder.CloseElement();
            }))
            .AddChildContent<LyraMenuItem>(item => item.AddChildContent("Profil")));

        menu.Find(".lyra-profile-menu__trigger").Click();

        var panel = menu.Find(".lyra-profile-menu__popup--header[data-lyra-menu-surface]");
        Assert.Contains("lyra-menu", panel.ClassList);
        var header = panel.QuerySelector(":scope > .lyra-profile-menu__header")!;
        var list = panel.QuerySelector(":scope > .lyra-profile-menu__items")!;
        Assert.Equal("menu", list.GetAttribute("role"));
        Assert.Null(header.GetAttribute("role"));
        Assert.Null(list.QuerySelector(".lyra-profile-menu__header"));
        Assert.Single(list.QuerySelectorAll("[role=menuitem]"));

        var avatar = header.QuerySelector(":scope > .lyra-disc.lyra-disc--large.lyra-profile-menu__avatar")!;
        Assert.Equal("true", avatar.GetAttribute("aria-hidden"));
        Assert.Equal("ST", avatar.TextContent);
        Assert.Equal("Camille Martin", header.QuerySelector(".lyra-profile-menu__identity > strong")!.TextContent);
    }

    [Fact]
    public void ProfileMenuHeader_IsAbsentByDefault_AndTheListIsTheFloatingSurface()
    {
        var menu = Render<LyraProfileMenu>(parameters => parameters
            .Add(component => component.SummaryContent, (RenderFragment)(builder => builder.AddContent(0, "AB")))
            .AddChildContent<LyraMenuItem>(item => item.AddChildContent("Profil")));

        Assert.Empty(menu.FindAll("[role=menu]"));
        menu.Find(".lyra-profile-menu__trigger").Click();

        Assert.Empty(menu.FindAll(".lyra-profile-menu__popup--header"));
        Assert.Empty(menu.FindAll(".lyra-profile-menu__header"));
        Assert.NotNull(menu.Find(".lyra-menu.lyra-profile-menu__popup[role=menu]"));
    }

    [Fact]
    public void ProfileMenu_AvatarKeepsA44PixelTarget_TheFocusRing_AndTheInitialsInThePageText()
    {
        var trigger = ShippedLookTests.Body(".lyra-profile-menu--avatar > .lyra-profile-menu__trigger");
        Assert.Equal("var(--lyra-radius-circle)", ShippedLookTests.Value(trigger, "border-radius"));
        Assert.Equal("relative", ShippedLookTests.Value(trigger, "position"));
        Assert.Equal(
            "min(0px, calc((var(--lyra-icon-box) * 0.9 - 2.75rem) / 2))",
            ShippedLookTests.Value(ShippedLookTests.Body(".lyra-profile-menu--avatar > .lyra-profile-menu__trigger::before"), "inset"));
        Assert.Equal("var(--lyra-focus-ring)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-profile-menu__trigger:focus-visible"), "box-shadow"));

        // The initials are text on the palette grey: the pair text on neutral-fill of the contrast matrix.
        Assert.Equal("var(--lyra-color-text)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-profile-menu__initials"), "color"));
        Assert.Equal("var(--lyra-color-neutral-fill)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-disc"), "background"));
        Assert.Contains(ThemeContrastMatrixTests.Pairs, pair => pair is ("--lyra-color-text", "--lyra-color-neutral-fill", _));
    }

    [Fact]
    public void ProfileMenuPopup_IsTheSharedMenuSurface_AndItsItemIconsSitInADisc()
    {
        var surface = DialogIntentAndOverflowMenuTests.BodyWith(".lyra-menu", "backdrop-filter");
        Assert.Equal("var(--lyra-overlay-background, var(--lyra-color-surface))", ShippedLookTests.Value(surface, "background"));
        Assert.Equal("var(--lyra-overlay-shadow, var(--lyra-shadow-md))", ShippedLookTests.Value(surface, "box-shadow"));
        Assert.Equal("fixed", ShippedLookTests.Value(surface, "position"));

        var disc = ShippedLookTests.Body(".lyra-profile-menu__popup .lyra-menu__icon:not(:empty)");
        Assert.Equal("var(--lyra-color-neutral-fill)", ShippedLookTests.Value(disc, "background"));
        Assert.Equal("var(--lyra-radius-circle)", ShippedLookTests.Value(disc, "border-radius"));
        Assert.Equal("none", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-profile-menu__popup .lyra-menu__icon:empty"), "display"));
    }

    // ---- LyraMenuItem in a profile menu ----

    private static readonly RenderFragment SettingsIcon = builder =>
    {
        builder.OpenComponent<LyraIcon>(0);
        builder.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Settings);
        builder.CloseComponent();
    };

    [Fact]
    public void MenuItem_Icon_IsDecorativeBeforeTheLabel()
    {
        var item = Render<LyraMenuItem>(parameters => parameters
            .Add(component => component.Icon, SettingsIcon)
            .AddChildContent("Paramètres"));

        var button = item.Find("button[role=menuitem]");
        Assert.Equal("-1", button.GetAttribute("tabindex"));
        var icon = button.QuerySelector(":scope > .lyra-menu__icon")!;
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.NotNull(icon.QuerySelector("svg.lyra-icon"));
        Assert.Equal("Paramètres", button.QuerySelector(":scope > .lyra-menu__label")!.TextContent);
    }

    [Fact]
    public void MenuItem_LinkItemTakesTheIconToo_AndADisabledOneIsAButton()
    {
        var item = Render<LyraMenuItem>(parameters => parameters
            .Add(component => component.Href, "/profil")
            .Add(component => component.Icon, SettingsIcon)
            .AddChildContent("Profil"));

        var link = item.Find("a[role=menuitem]");
        Assert.Equal("/profil", link.GetAttribute("href"));
        Assert.Equal("-1", link.GetAttribute("tabindex"));
        Assert.NotNull(link.QuerySelector(":scope > .lyra-menu__icon svg"));
        Assert.Equal("Profil", link.QuerySelector(".lyra-menu__label")!.TextContent);

        item.Render(parameters => parameters.Add(component => component.Disabled, true));
        Assert.Empty(item.FindAll("a"));
        Assert.True(item.Find("button[role=menuitem]").HasAttribute("disabled"));
    }

    [Theory]
    [InlineData(LyraTone.Neutral, null)]
    [InlineData(LyraTone.Danger, "lyra-menu__item--danger")]
    [InlineData(LyraTone.Accent, "lyra-menu__item--accent")]
    public void MenuItem_Tone_ColoursTheItem(LyraTone tone, string? expectedClass)
    {
        var item = Render<LyraMenuItem>(parameters => parameters
            .Add(component => component.Tone, tone)
            .AddChildContent("Supprimer"));

        var modifiers = item.Find(".lyra-menu__item").ClassList.Where(name => name.StartsWith("lyra-menu__item--", StringComparison.Ordinal)).ToList();
        string[] expected = expectedClass is null ? [] : [expectedClass];
        Assert.Equal(expected, modifiers);
        Assert.Equal("var(--lyra-color-danger)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-menu__item--danger"), "color"));
    }

    // ---- LyraRadioButtonList.Error ----

    [Fact]
    public void RadioListError_MarksTheGroupInvalid_AndDescribesItAfterTheConsumersOwnDescription()
    {
        var value = "a";
        var list = Render<LyraRadioButtonList<string>>(parameters => parameters
            .Add(component => component.Id, "strategy")
            .Add(component => component.Label, "Stratégie")
            .Add(component => component.Options, [new LyraOption<string>("a", "Progressif"), new LyraOption<string>("b", "Bleu vert")])
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.Error, "Choisissez une stratégie.")
            .Add(component => component.AriaDescribedBy, "strategy-help"));

        var fieldset = list.Find("fieldset");
        Assert.Equal("true", fieldset.GetAttribute("aria-invalid"));
        Assert.Equal("strategy-help strategy-error", fieldset.GetAttribute("aria-describedby"));
        Assert.Contains("lyra-choice-list--invalid", fieldset.ClassName, StringComparison.Ordinal);

        // The error line sits in the polite live region of the field, last in the group: a field error is
        // not a blocking one, so it is not role="alert".
        var region = fieldset.LastElementChild!;
        Assert.Contains("lyra-form-field__message", region.ClassList);
        Assert.Equal("polite", region.GetAttribute("aria-live"));
        var error = region.QuerySelector(":scope > #strategy-error.lyra-form-field__error")!;
        Assert.False(error.HasAttribute("role"));
        Assert.Equal("true", error.QuerySelector("svg.lyra-form-field__error-icon")!.GetAttribute("aria-hidden"));
        Assert.Equal("Choisissez une stratégie.", error.TextContent.Trim());
    }

    [Fact]
    public void RadioListError_WithoutAnId_IsNamedAfterTheGroup()
    {
        string? value = null;
        var list = Render<LyraRadioButtonList<string?>>(parameters => parameters
            .Add(component => component.Name, "delivery")
            .Add(component => component.Options, [new LyraOption<string?>("a", "Standard")])
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.Error, "Obligatoire"));

        Assert.Equal("delivery-error", list.Find("fieldset").GetAttribute("aria-describedby"));
        Assert.NotNull(list.Find("#delivery-error"));
    }

    [Fact]
    public void RadioListError_IsAbsentByDefault_AndTheConsumersDescriptionPassesThrough()
    {
        // The description is the AriaDescribedBy parameter, shared with LyraCheckBoxList; the invalid
        // state comes from Error or from the form's validation, no longer from a raw attribute.
        var value = "a";
        var list = Render<LyraRadioButtonList<string>>(parameters => parameters
            .Add(component => component.Id, "strategy")
            .Add(component => component.Options, [new LyraOption<string>("a", "Progressif")])
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.AriaDescribedBy, "own-error"));

        var fieldset = list.Find("fieldset");
        Assert.Empty(list.FindAll(".lyra-form-field__error"));
        Assert.Equal("own-error", fieldset.GetAttribute("aria-describedby"));
        Assert.False(fieldset.HasAttribute("aria-invalid"));
        Assert.DoesNotContain("lyra-choice-list--invalid", fieldset.ClassName, StringComparison.Ordinal);

        var plain = Render<LyraRadioButtonList<string>>(parameters => parameters
            .Add(component => component.Options, [new LyraOption<string>("a", "Progressif")])
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value));
        Assert.False(plain.Find("fieldset").HasAttribute("aria-describedby"));
        Assert.False(plain.Find("fieldset").HasAttribute("aria-invalid"));
    }

    [Fact]
    public void RadioListError_GivesEveryRadioTheDangerBorder()
    {
        Assert.Equal("var(--lyra-color-danger)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-choice-list--invalid :is(.lyra-radio, .lyra-checkbox)"), "border-color"));
    }
}
