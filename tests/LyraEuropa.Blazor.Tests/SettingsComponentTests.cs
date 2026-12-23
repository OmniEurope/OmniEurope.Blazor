using System.Linq.Expressions;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

public sealed class SettingsComponentTests : LyraBunitContext
{
    private readonly ToggleModel _model = new();

    [Fact]
    public void SettingsSection_IsACardWithItsHeadingAndSettings()
    {
        var section = Render<LyraSettingsSection>(parameters => parameters
            .Add(component => component.Title, "Apparence")
            .Add(component => component.Description, "Thème et densité.")
            .AddChildContent("<div class=\"setting\">Thème</div>"));

        var card = section.Find("section.lyra-card.lyra-settings-section");
        Assert.Equal("Apparence", card.QuerySelector("h2.lyra-settings-section__title")!.TextContent);
        Assert.Equal("Thème et densité.", card.QuerySelector(".lyra-settings-section__heading .lyra-settings-hint")!.TextContent);
        Assert.NotNull(card.QuerySelector(".lyra-card__body .setting"));
        Assert.DoesNotContain("style=", section.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SettingsSection_Flat_AddsItsModifierClass_AndFramedIsTheDefault()
    {
        var flat = Render<LyraSettingsSection>(parameters => parameters
            .Add(component => component.Title, "Compte")
            .Add(component => component.Flat, true)
            .AddChildContent("<div class=\"setting\">Nom</div>"));
        var framed = Render<LyraSettingsSection>(parameters => parameters.Add(component => component.Title, "Compte"));

        Assert.Contains("lyra-settings-section--flat", flat.Find("section.lyra-settings-section").ClassList);
        Assert.NotNull(flat.Find(".lyra-card__body .setting"));
        Assert.DoesNotContain("lyra-settings-section--flat", framed.Find("section.lyra-settings-section").ClassList);
        Assert.DoesNotContain("style=", flat.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SettingsSection_Flat_StylesTilesWithNoFillNoFrameAndAHairlineBetweenThem_KeepingTheHover()
    {
        // The framed tile is the baseline the flat rules take away from.
        var framed = ShippedLookTests.Body(".lyra-settings-tile");
        Assert.StartsWith("var(--lyra-border-width) solid", ShippedLookTests.Value(framed, "border"), StringComparison.Ordinal);

        var tile = ShippedLookTests.Body(".lyra-settings-section--flat .lyra-settings-tile");
        Assert.Equal("transparent", ShippedLookTests.Value(tile, "background"));
        Assert.Equal("0", ShippedLookTests.Value(tile, "border"));

        Assert.Equal("none", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-settings-section--flat .lyra-settings-tile::before"), "content"));

        var divider = ShippedLookTests.Body(".lyra-settings-section--flat .lyra-settings-tile + .lyra-settings-tile");
        Assert.Equal("var(--lyra-border-width) solid var(--lyra-color-border)", ShippedLookTests.Value(divider, "border-block-start"));

        // Hover and keyboard focus inside the tile still tint it, so the affordance of the tile survives.
        var hover = ShippedLookTests.Body(".lyra-settings-section--flat .lyra-settings-tile:hover,\n.lyra-settings-section--flat .lyra-settings-tile:focus-within");
        Assert.Contains("color-mix(in srgb, var(--lyra-color-text)", ShippedLookTests.Value(hover, "background"), StringComparison.Ordinal);

        // Paired and flat: spacing alone separates the tiles.
        var paired = ShippedLookTests.Body(".lyra-settings-section--flat.lyra-settings-section--paired .lyra-settings-tile + .lyra-settings-tile");
        Assert.Equal("0", ShippedLookTests.Value(paired, "border-block-start"));
    }

    [Fact]
    public void SettingsSection_WithoutDescription_RendersNoHint()
    {
        var section = Render<LyraSettingsSection>(parameters => parameters.Add(component => component.Title, "Données"));

        Assert.Empty(section.FindAll(".lyra-settings-hint"));
    }

    [Fact]
    public void SettingsTile_PutsTheControlOnTheRowAndDetailsUnderIt()
    {
        var tile = Render<LyraSettingsTile>(parameters => parameters
            .Add(component => component.Title, "Densité")
            .Add(component => component.Description, "L'espace entre les éléments.")
            .Add(component => component.Icon, (RenderFragment)(builder => builder.AddContent(0, "icon")))
            .Add(component => component.Details, (RenderFragment)(builder => builder.AddMarkupContent(0, "<input class=\"slider\" />")))
            .AddChildContent("<button class=\"control\">+</button>"));

        var row = tile.Find(".lyra-settings-tile > .lyra-settings-tile__row");
        Assert.Equal("true", row.QuerySelector(".lyra-settings-tile__icon")!.GetAttribute("aria-hidden"));
        Assert.Equal("Densité", row.QuerySelector(".lyra-settings-tile__title")!.TextContent);
        Assert.Equal("L'espace entre les éléments.", row.QuerySelector(".lyra-settings-hint")!.TextContent);
        Assert.NotNull(row.QuerySelector("button.control"));
        Assert.NotNull(tile.Find(".lyra-settings-tile > input.slider"));
    }

    [Fact]
    public void SettingsTile_WithASwitch_LabelsItByTheNameAndStretchesTheLabelOverTheTile()
    {
        var value = false;
        var tile = Render<LyraSettingsTile>(parameters => parameters
            .Add(component => component.Title, "Thème sombre")
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraSwitch<bool>>(0);
                builder.AddComponentParameter(1, nameof(LyraSwitch<bool>.Value), value);
                builder.AddComponentParameter(2, nameof(LyraSwitch<bool>.ValueChanged), EventCallback.Factory.Create<bool>(this, next => value = next));
                builder.AddComponentParameter(3, nameof(LyraSwitch<bool>.ValueExpression), (Expression<Func<bool>>)(() => value));
                builder.CloseComponent();
            })));

        var control = tile.Find("button.lyra-switch");
        var label = tile.Find("label.lyra-settings-tile__title");
        Assert.False(string.IsNullOrEmpty(control.Id));
        Assert.Equal(control.Id, label.GetAttribute("for"));
        Assert.Equal("Thème sombre", label.TextContent);
        Assert.Contains("lyra-settings-tile--toggle", tile.Find(".lyra-settings-tile").ClassList);
        // The control itself toggles once, whatever the label does around it.
        control.Click();
        Assert.True(value);
    }

    [Fact]
    public void SettingsTile_KeepsTheIdTheCheckBoxWasGiven()
    {
        var tile = Render<LyraSettingsTile>(parameters => parameters
            .Add(component => component.Title, "Notifications")
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraCheckBox<bool>>(0);
                builder.AddComponentParameter(1, nameof(LyraCheckBox<bool>.Id), "notify");
                builder.AddComponentParameter(2, nameof(LyraCheckBox<bool>.Value), true);
                builder.AddComponentParameter(3, nameof(LyraCheckBox<bool>.ValueExpression), (Expression<Func<bool>>)(() => _model.On));
                builder.CloseComponent();
            })));

        Assert.Equal("notify", tile.Find("input.lyra-checkbox").Id);
        Assert.Equal("notify", tile.Find("label.lyra-settings-tile__title").GetAttribute("for"));
    }

    [Theory]
    [InlineData(typeof(LyraSwitch<bool?>), "button.lyra-switch")]
    [InlineData(typeof(LyraCheckBox<bool?>), "button.lyra-checkbox-nullable")]
    public void SettingsTile_LabelsTheNullableToggles(Type toggle, string selector)
    {
        var tile = Render<LyraSettingsTile>(parameters => parameters
            .Add(component => component.Title, "Sauvegarde")
            .Add(component => component.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent(0, toggle);
                builder.AddComponentParameter(1, "ValueExpression", (Expression<Func<bool?>>)(() => _model.Maybe));
                builder.CloseComponent();
            })));

        Assert.Equal(tile.Find(selector).Id, tile.Find("label.lyra-settings-tile__title").GetAttribute("for"));
    }

    [Fact]
    public void SettingsTile_WithAnotherControl_KeepsAPlainNameAndNoToggleSurface()
    {
        var tile = Render<LyraSettingsTile>(parameters => parameters
            .Add(component => component.Title, "Densité")
            .AddChildContent("<button class=\"control\">+</button>"));

        Assert.Empty(tile.FindAll("label"));
        Assert.Equal("SPAN", tile.Find(".lyra-settings-tile__title").TagName);
        Assert.DoesNotContain("lyra-settings-tile--toggle", tile.Find(".lyra-settings-tile").ClassList);
    }

    [Fact]
    public void Toggle_OutsideATile_RendersNoIdOfItsOwn()
    {
        var control = Render<LyraSwitch<bool>>(parameters => parameters
            .Add(component => component.ValueExpression, () => _model.On));

        Assert.False(control.Find("button").HasAttribute("id"));
    }

    [Fact]
    public void SettingsTile_ReleasesTheLabelWhenItsToggleGoes()
    {
        var tile = Render<LyraSettingsTile>(parameters => parameters
            .Add(component => component.Title, "Thème sombre")
            .Add(component => component.ChildContent, Toggle(show: true)));
        Assert.NotEmpty(tile.FindAll("label.lyra-settings-tile__title"));

        tile.Render(parameters => parameters.Add(component => component.ChildContent, Toggle(show: false)));

        tile.WaitForAssertion(() => Assert.Empty(tile.FindAll("label")));
        Assert.DoesNotContain("lyra-settings-tile--toggle", tile.Find(".lyra-settings-tile").ClassList);
    }

    private RenderFragment Toggle(bool show) => builder =>
    {
        if (show)
        {
            builder.OpenComponent<LyraSwitch<bool>>(0);
            builder.AddComponentParameter(1, nameof(LyraSwitch<bool>.ValueExpression), (Expression<Func<bool>>)(() => _model.On));
            builder.CloseComponent();
        }
    };

    [Fact]
    public void SettingsTile_WithoutIconOrDescription_RendersOnlyTheName()
    {
        var tile = Render<LyraSettingsTile>(parameters => parameters.Add(component => component.Title, "Version"));

        Assert.Empty(tile.FindAll(".lyra-settings-tile__icon"));
        Assert.Empty(tile.FindAll(".lyra-settings-hint"));
        Assert.Equal("Version", tile.Find(".lyra-settings-tile__title").TextContent);
    }

    private sealed class ToggleModel
    {
        public bool On { get; set; } = true;

        public bool? Maybe { get; set; }
    }
}
