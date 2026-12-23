using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraStatusStrip"/>, which paints the host's own statuses with the tones it is given, and
/// <see cref="LyraBootSplash"/>, which asks <c>lyraInterop.js</c> to remove the host's boot splash
/// once the application has rendered. The fade itself runs in a browser.
/// </summary>
public sealed class StatusStripAndBootSplashTests : LyraBunitContext
{
    private const string InteropPath = LyraModules.Interop;

    private static readonly IReadOnlyList<LyraStatusStripItem> Runs =
    [
        new() { Status = "success", Label = "Exécution 41 : réussie" },
        new() { Status = "failed", Label = "Exécution 42 : en échec" },
        new() { Status = "running", Label = "Exécution 43 : en cours" },
        new() { Status = "unknown", Label = "Exécution 44 : inconnue" }
    ];

    // The strip reads only the tone of each status; the texts of the map are never shown.
    private static readonly LyraStatusMap<string> Tones = new(StringComparer.Ordinal)
    {
        { "success", LyraTone.Success, "Réussi" },
        { "failed", LyraTone.Danger, "Échoué" },
        { "running", LyraTone.Accent, "En cours" }
    };

    [Fact]
    public void Strip_IsANamedList_OfNamedMarks_PaintedWithTheirTone()
    {
        var strip = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, Runs)
            .Add(component => component.Map, Tones)
            .Add(component => component.Pulsing, ["running"]));

        var list = strip.Find("ul.lyra-status-strip");
        Assert.Equal("list", list.GetAttribute("role"));
        Assert.Equal("Historique des états", list.GetAttribute("aria-label"));
        Assert.Contains("lyra-status-strip--dot", list.ClassList);
        var marks = strip.FindAll("li > span.lyra-status-strip__item");
        Assert.Equal(4, marks.Count);
        Assert.All(marks, mark => Assert.Equal("img", mark.GetAttribute("role")));
        Assert.Equal(Runs.Select(run => run.Label), marks.Select(mark => mark.GetAttribute("aria-label")));
        Assert.Equal(Runs.Select(run => run.Label), marks.Select(mark => mark.GetAttribute("title")));
        Assert.Equal(Runs.Select(run => run.Status), marks.Select(mark => mark.GetAttribute("data-lyra-status")));
        Assert.Contains("lyra-status-strip__item--success", marks[0].ClassList);
        Assert.Contains("lyra-status-strip__item--danger", marks[1].ClassList);
        Assert.Contains("lyra-status-strip__item--accent", marks[2].ClassList);
        Assert.Contains("lyra-status-strip__item--neutral", marks[3].ClassList);
        Assert.Equal([false, false, true, false], marks.Select(mark => mark.ClassList.Contains("lyra-status-strip__item--pulse")));
        Assert.Empty(strip.FindAll("a, button"));
        Assert.DoesNotContain("style=", strip.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void EveryTone_HasItsClass(LyraTone tone)
    {
        var strip = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, [new LyraStatusStripItem { Status = "s", Label = "S" }])
            .Add(component => component.Map, new LyraStatusMap<string> { { "s", tone, "S" } }));

        Assert.Contains($"lyra-status-strip__item--{tone.ToString().ToLowerInvariant()}", strip.Find(".lyra-status-strip__item").ClassList);
    }

    [Fact]
    public void WithoutAMap_EveryItemIsNeutral()
    {
        var strip = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, Runs));

        Assert.All(strip.FindAll(".lyra-status-strip__item"), mark => Assert.Contains("lyra-status-strip__item--neutral", mark.ClassList));
    }

    public static TheoryData<LyraTone> Variants() => [.. Enum.GetValues<LyraTone>()];

    [Theory]
    [InlineData(LyraStatusStripShape.Dot, "lyra-status-strip--dot")]
    [InlineData(LyraStatusStripShape.Segment, "lyra-status-strip--segment")]
    public void EveryShape_HasItsClass(LyraStatusStripShape shape, string expected)
    {
        var strip = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, Runs)
            .Add(component => component.Shape, shape));

        Assert.Contains(expected, strip.Find("ul").ClassList);
    }

    [Fact]
    public void AnItemWithAnAddress_IsALink_AndAnUnsafeAddressIsRefused()
    {
        var strip = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, [new LyraStatusStripItem { Status = "success", Label = "Exécution 41", Href = "/runs/41" }]));

        var link = strip.Find("a.lyra-status-strip__item");
        Assert.Equal("/runs/41", link.GetAttribute("href"));
        Assert.Equal("Exécution 41", link.GetAttribute("aria-label"));
        Assert.Null(link.GetAttribute("role"));

        Assert.Throws<InvalidOperationException>(() => Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, [new LyraStatusStripItem { Status = "success", Label = "X", Href = "javascript:alert(1)" }])));
    }

    [Fact]
    public void WithAClickHandler_ItemsAreNativeButtons_ThatReportTheirItem()
    {
        LyraStatusStripItem? clicked = null;
        var strip = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, Runs)
            .Add(component => component.OnItemClick, item => clicked = item));

        var buttons = strip.FindAll("button.lyra-status-strip__item");
        Assert.Equal(4, buttons.Count);
        Assert.All(buttons, button => Assert.Equal("button", button.GetAttribute("type")));
        Assert.Equal("Exécution 42 : en échec", buttons[1].GetAttribute("aria-label"));

        buttons[1].Click();

        Assert.Same(Runs[1], clicked);
    }

    [Fact]
    public void EmptyStrip_WritesItsText_AndTheParametersReplaceTheDefaults()
    {
        var empty = Render<LyraStatusStrip>(parameters => parameters.Add(component => component.Items, []));
        Assert.Equal("Aucun état à afficher", empty.Find(".lyra-status-strip__empty").TextContent);

        var custom = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, [])
            .Add(component => component.EmptyText, "Jamais lancé")
            .Add(component => component.Id, "runs"));
        Assert.Equal("Jamais lancé", custom.Find("#runs").TextContent);

        var named = Render<LyraStatusStrip>(parameters => parameters
            .Add(component => component.Items, Runs)
            .Add(component => component.Label, "Dernières exécutions"));
        Assert.Equal("Dernières exécutions", named.Find("ul").GetAttribute("aria-label"));
    }

    [Fact]
    public void BootSplash_RendersNothing_AndAsksTheScriptToRemoveTheDefaultSplash()
    {
        var module = JSInterop.SetupModule(InteropPath);
        module.Setup<bool>("hideBootSplash", _ => true).SetResult(true);
        bool? hidden = null;

        var splash = Render<LyraBootSplash>(parameters => parameters
            .Add(component => component.OnHide, EventCallback.Factory.Create<bool>(this, found => hidden = found)));

        Assert.True(string.IsNullOrWhiteSpace(splash.Markup));
        splash.WaitForAssertion(() => Assert.True(hidden));
        Assert.Equal("lyra-boot-splash", Assert.Single(module.Invocations["hideBootSplash"]).Arguments[0]);
    }

    [Fact]
    public void BootSplash_ReportsAPageWithoutSplash_AndUsesTheIdItIsGiven()
    {
        var module = JSInterop.SetupModule(InteropPath);
        module.Setup<bool>("hideBootSplash", _ => true).SetResult(false);
        bool? hidden = null;

        var splash = Render<LyraBootSplash>(parameters => parameters
            .Add(component => component.SplashId, "app-splash")
            .Add(component => component.OnHide, EventCallback.Factory.Create<bool>(this, found => hidden = found)));

        splash.WaitForAssertion(() => Assert.False(hidden));
        Assert.Equal("app-splash", Assert.Single(module.Invocations["hideBootSplash"]).Arguments[0]);

        splash.Render(parameters => parameters.Add(component => component.SplashId, "other"));
        Assert.Single(module.Invocations["hideBootSplash"]);
    }

    [Fact]
    public void BootSplash_RefusesAttributesItHasNoElementToCarry()
    {
        var module = JSInterop.SetupModule(InteropPath);
        module.Setup<bool>("hideBootSplash", _ => true).SetResult(true);

        foreach (var attribute in new[] { "class", "id", "data-zone" })
        {
            Assert.Throws<InvalidOperationException>(() => Render(builder =>
            {
                builder.OpenComponent<LyraBootSplash>(0);
                builder.AddAttribute(1, attribute, "splash");
                builder.CloseComponent();
            }));
        }
    }
}
