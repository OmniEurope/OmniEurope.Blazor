using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Layout and theming at their edges: scripts that load after their component went or on a lost circuit,
/// a column span out of range, a header logo, a settings tile shared by two controls, a stack that stops
/// scrolling, the canvas field of a theme repainted or stopped, a font without a theme, and the appearance
/// settings and window resets.
/// </summary>
public sealed class LayoutThemingEdgeTests : LyraBunitContext
{
    /// <summary>
    /// Renders a boot splash whose script hides it and whose release fails on a lost circuit, recording each
    /// hide it reports; the script import waits for the test when <paramref name="holdImports"/> is set.
    /// </summary>
    private (ManualJSRuntime Runtime, List<bool> Hidden, IRenderedComponent<LyraBootSplash> Splash) RenderBootSplash(bool holdImports)
    {
        var runtime = new ManualJSRuntime { HoldImports = holdImports, Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("perdu") } };
        runtime.Module.Answers["hideBootSplash"] = true;
        Services.AddSingleton<IJSRuntime>(runtime);
        var hidden = new List<bool>();
        var splash = Render<LyraBootSplash>(parameters => parameters.Add(component => component.OnHide, value => hidden.Add(value)));
        return (runtime, hidden, splash);
    }

    [Fact]
    public async Task BootSplashGoneWhileItsScriptAnswers_ReleasesIt_AndALostCircuitIsQuiet()
    {
        var (runtime, hidden, splash) = RenderBootSplash(holdImports: true);

        await splash.Instance.DisposeAsync();
        await runtime.ReleaseHeldImportAsync();

        Assert.Equal(["hideBootSplash"], runtime.Module.Calls);
        Assert.Empty(hidden);
    }

    [Fact]
    public async Task BootSplash_OnALostCircuit_IsQuiet_AndReleasesQuietly()
    {
        var (runtime, hidden, splash) = RenderBootSplash(holdImports: false);
        Assert.Equal([true], hidden);
        await splash.Instance.DisposeAsync();

        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public void BootSplash_LostBeforeItsSplashWasHidden_IsQuiet()
    {
        var lost = new ManualJSRuntime();
        lost.Module.CallFailures["hideBootSplash"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(lost);

        Render<LyraBootSplash>();

        Assert.Equal(["hideBootSplash"], lost.Module.Calls);
    }

    [Fact]
    public void Column_RefusesASpanAboveTwelve() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<LyraColumn>(parameters => parameters.Add(component => component.LargeSpan, 13)));

    [Fact]
    public void Header_DrawsItsLogo()
    {
        var header = Render<LyraHeader>(parameters => parameters.Add(component => component.Brand, "LE").Add(component => component.BrandLogo, "/logo.svg"));

        Assert.NotEmpty(header.FindAll("img"));
    }

    [Fact]
    public async Task ScriptsOfMainStackAndFieldset_OnALostCircuit_AreQuiet()
    {
        var runtime = new ManualJSRuntime();
        foreach (var call in new[] { "watchScrolling", "unwatchScrolling", "configureScrollOverflow", "disposeFieldsetToggle" })
        {
            runtime.Module.CallFailures[call] = new JSDisconnectedException("perdu");
        }

        Services.AddSingleton<IJSRuntime>(runtime);
        var main = Render<LyraMain>(parameters => parameters.Add(component => component.Scrollable, true).Add(component => component.AutoHideScrollbar, true).AddChildContent("page"));
        var stack = Render<LyraStack>(parameters => parameters.Add(component => component.Overflow, LyraStackOverflow.Scroll).AddChildContent("a"));
        var fieldset = Render<LyraFieldset>(parameters => parameters.Add(component => component.Collapsible, true).Add(component => component.Legend, "Options"));

        await main.Instance.DisposeAsync();
        await fieldset.Instance.DisposeAsync();
        await stack.Instance.DisposeAsync();

        Assert.Contains("watchScrolling", runtime.Module.Calls);
        Assert.Contains("configureScrollOverflow", runtime.Module.Calls);
    }

    [Fact]
    public void Stack_ThatStopsScrolling_ReleasesItsChevrons()
    {
        var module = JSInterop.SetupModule(LyraModules.Focus);
        module.Mode = JSRuntimeMode.Loose;
        var stack = Render<LyraStack>(parameters => parameters.Add(component => component.Overflow, LyraStackOverflow.Scroll).AddChildContent("a"));

        stack.Render(parameters => parameters.Add(component => component.Overflow, LyraStackOverflow.None));

        Assert.Single(module.Invocations["disposeScrollOverflow"]);
    }

    /// <summary>Adds a check box <paramref name="id"/> bound to <paramref name="value"/>, from <paramref name="sequence"/> to <paramref name="sequence"/> + 2.</summary>
    private static void CheckBox(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder, int sequence, string id, System.Linq.Expressions.Expression<Func<bool>> value)
    {
        builder.OpenComponent<LyraCheckBox<bool>>(sequence);
        builder.AddComponentParameter(sequence + 1, nameof(LyraCheckBox<bool>.Id), id);
        builder.AddComponentParameter(sequence + 2, nameof(LyraCheckBox<bool>.ValueExpression), value);
        builder.CloseComponent();
    }

    [Fact]
    public void SettingsTile_SharedByTwoControls_NamesTheFirst_AndIgnoresTheOtherLeaving()
    {
        var flag = false;
        var tile = Render<LyraSettingsTile>(parameters => parameters
            .Add(component => component.Title, "Nom")
            .AddChildContent(builder =>
            {
                CheckBox(builder, 0, "premier", () => flag);
                CheckBox(builder, 3, "second", () => flag);
            }));

        Assert.Contains("for=\"premier\"", tile.Markup, StringComparison.Ordinal);
        tile.Render(parameters => parameters.AddChildContent(builder => CheckBox(builder, 0, "premier", () => flag)));

        Assert.Contains("for=\"premier\"", tile.Markup, StringComparison.Ordinal);
    }

    // ---- theming ----------------------------------------------------------------------------------

    private static LyraThemePreset BlackHole => LyraThemePresets.All.Single(theme => theme.Name == "Trou noir");

    [Fact]
    public void CanvasField_DrawnRepaintedWithNewTokens_AndKeptWhenTheMotionIsTheSame()
    {
        var module = JSInterop.SetupModule(LyraModules.BlackHole);
        module.Mode = JSRuntimeMode.Loose;
        module.Setup<bool>("start", _ => true).SetResult(true);
        var scope = Render<LyraThemeScope>(parameters => parameters.Add(component => component.Preset, BlackHole).AddChildContent("page"));
        scope.WaitForAssertion(() => Assert.Contains("lyra-theme-scope--canvas", scope.Find(".lyra-theme-scope").ClassList));

        scope.Render(parameters => parameters.Add(component => component.Palette, LyraThemePalettes.All[1]));

        scope.WaitForAssertion(() => Assert.NotEmpty(module.Invocations["refresh"]));
        Assert.Single(module.Invocations["start"]);
    }

    [Fact]
    public void FontWithoutATheme_SetsTheTextFonts()
    {
        var module = JSInterop.SetupModule(LyraModules.Theme);
        module.Mode = JSRuntimeMode.Loose;
        var font = LyraThemeFonts.All[1];

        Render<LyraThemeScope>(parameters => parameters.Add(component => component.Font, font).AddChildContent("page"));

        var light = (IReadOnlyDictionary<string, string>)Assert.Single(module.Invocations["apply"]).Arguments[1]!;
        Assert.Equal(font.Family, light["--lyra-font-family"]);
        Assert.Equal(font.Family, light["--lyra-heading-font-family"]);
    }

    [Fact]
    public async Task ThemeScope_ReleasedOnALostCircuit_IsQuiet()
    {
        var runtime = new ManualJSRuntime();
        runtime.Module.Answers["start"] = true;
        runtime.Module.CallFailures["stop"] = new JSDisconnectedException("perdu");
        runtime.Module.CallFailures["clear"] = new JSDisconnectedException("perdu");
        Services.AddSingleton<IJSRuntime>(runtime);
        var scope = Render<LyraThemeScope>(parameters => parameters.Add(component => component.Preset, BlackHole).AddChildContent("page"));

        await scope.Instance.DisposeAsync();

        Assert.Contains("stop", runtime.Module.Calls);
        Assert.Contains("clear", runtime.Module.Calls);
    }

    [Fact]
    public void WindowControls_OfferTheTrayWhenTheHostListens()
    {
        var tray = 0;
        var controls = Render<LyraWindowControls>(parameters => parameters.Add(component => component.OnMinimizeToTray, () => tray++));

        controls.FindAll("button")[0].Click();

        Assert.Equal(1, tray);
    }

    [Fact]
    public void AppearanceSettings_WithTheControlSize_SummarisesIt_AndTheWindowOpenedByTheHostFollowsIt()
    {
        var densities = new List<LyraDensity>();
        var settings = Render<LyraAppearanceSettings>(parameters => parameters
            .Add(component => component.ControlSizeLevelChanged, _ => { })
            .Add(component => component.DensityChanged, density => densities.Add(density))
            .Add(component => component.WindowOpen, true));

        settings.Render(parameters => parameters.Add(component => component.WindowOpen, true));
        settings.FindAll(".lyra-select-bar__item").First(item => item.TextContent.Contains("Compact", StringComparison.OrdinalIgnoreCase)).Click();

        Assert.Equal([LyraDensity.Compact], densities);
    }

    [Fact]
    public void AppearanceWindow_ResetsThemePaletteAndFont_AndPicksAPalette()
    {
        LyraThemePreset? preset = LyraThemePresets.All[1];
        LyraThemePalette? palette = LyraThemePalettes.All[2];
        LyraThemeFont? font = LyraThemeFonts.All[2];
        var window = Render<LyraAppearanceWindow>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Preset, preset)
            .Add(component => component.PresetChanged, next => preset = next)
            .Add(component => component.Palette, palette)
            .Add(component => component.PaletteChanged, next => palette = next)
            .Add(component => component.Font, font)
            .Add(component => component.FontChanged, next => font = next)
            .Add(component => component.ControlSizeLevelChanged, _ => { }));

        // Review R1-1: the resets are icon buttons named "Défaut" (theme, palette, font, and the size of the controls).
        var resets = window.FindAll("button").Where(button => button.GetAttribute("aria-label") == "Défaut").ToList();
        Assert.Equal(4, resets.Count);
        foreach (var reset in resets)
        {
            reset.Click();
        }

        Assert.Null(preset);
        Assert.Null(palette);
        Assert.Null(font);
    }

    [Fact]
    public void ScopeOfAPresetWhoseCanvasIsNone_DrawsNoCanvas()
    {
        var preset = new LyraThemePreset("Sans fond", "Aucun champ", new Dictionary<string, string>(), new Dictionary<string, string>())
        {
            Shape = new Dictionary<string, string> { ["--lyra-scope-canvas"] = "none" }
        };

        var scope = Render<LyraThemeScope>(parameters => parameters.Add(component => component.Preset, preset).AddChildContent("page"));

        Assert.Empty(scope.FindAll("canvas"));
        Assert.DoesNotContain("lyra-theme-scope--canvas", scope.Find(".lyra-theme-scope").ClassList);
    }
}
