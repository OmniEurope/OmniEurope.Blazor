using System.Text.RegularExpressions;
using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The scope carries the mode it draws (<c>data-lyra-theme-resolved</c>), and the scope that keeps a
/// snapshot writes what it painted for <c>lyra-boot.js</c> to replay before Blazor starts, then takes
/// over from that boot copy in the call that paints it.
/// </summary>
public sealed class ThemeScopeBootSnapshotTests : LyraBunitContext
{
    private const string ThemeModule = LyraModules.Theme;

    [Theory]
    [InlineData(LyraAppearance.Light, "light")]
    [InlineData(LyraAppearance.Dark, "dark")]
    public void A_light_or_dark_scope_renders_the_resolved_mode_without_any_script(LyraAppearance appearance, string expected)
    {
        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, appearance)
            .AddChildContent("Contenu"));

        var element = scope.Find(".lyra-theme-scope");
        Assert.Equal(expected, element.GetAttribute("data-lyra-theme"));
        Assert.Equal(expected, element.GetAttribute("data-lyra-theme-resolved"));
        Assert.DoesNotContain(JSInterop.Invocations, invocation => invocation.Identifier == "import");
    }

    [Fact]
    public void A_system_scope_leaves_the_resolved_mode_to_the_script_that_follows_the_system()
    {
        var module = JSInterop.SetupModule(ThemeModule);

        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.System)
            .AddChildContent("Contenu"));

        var element = scope.Find(".lyra-theme-scope");
        Assert.Equal("system", element.GetAttribute("data-lyra-theme"));
        Assert.False(element.HasAttribute("data-lyra-theme-resolved"));
        Assert.Single(module.Invocations["followSystem"]);
        Assert.Empty(module.Invocations["apply"]);

        // A render that keeps the system mode does not subscribe again.
        scope.Render(parameters => parameters.Add(component => component.Density, LyraDensity.Compact));
        Assert.Single(module.Invocations["followSystem"]);
    }

    [Fact]
    public void Leaving_the_system_mode_stops_following_and_the_markup_carries_the_mode_again()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.System)
            .AddChildContent("Contenu"));

        scope.Render(parameters => parameters.Add(component => component.Appearance, LyraAppearance.Dark));

        Assert.Single(module.Invocations["unfollowSystem"]);
        Assert.Equal("dark", scope.Find(".lyra-theme-scope").GetAttribute("data-lyra-theme-resolved"));

        scope.Render(parameters => parameters.Add(component => component.Appearance, LyraAppearance.System));
        Assert.Equal(2, module.Invocations["followSystem"].Count);
        Assert.False(scope.Find(".lyra-theme-scope").HasAttribute("data-lyra-theme-resolved"));
    }

    [Fact]
    public void A_dark_only_theme_resolves_to_dark_whatever_the_mode_asked()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var darkOnly = (LyraThemePresets.All[0] with { DarkOnly = true });

        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.System)
            .Add(component => component.Preset, darkOnly)
            .AddChildContent("Contenu"));

        Assert.Equal("dark", scope.Find(".lyra-theme-scope").GetAttribute("data-lyra-theme-resolved"));
        Assert.Empty(module.Invocations["followSystem"]);
    }

    [Fact]
    public void A_scope_without_a_snapshot_key_writes_nothing_and_takes_over_nothing()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var preset = ShippedThemes.Preset("Halo");

        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.Dark)
            .Add(component => component.Preset, preset)
            .AddChildContent("Contenu"));

        Assert.Empty(module.Invocations["snapshot"]);
        Assert.False(scope.Find(".lyra-theme-scope").HasAttribute("data-lyra-theme-snapshot"));
        Assert.False((bool)Assert.Single(module.Invocations["apply"]).Arguments[4]!);
    }

    [Fact]
    public void The_snapshot_holds_the_attributes_and_both_halves_the_scope_paints()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var halo = ShippedThemes.Preset("Halo");
        var braise = ShippedThemes.Palette("Braise");
        var font = LyraThemeFonts.All[^1];

        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.System)
            .Add(component => component.Preset, halo)
            .Add(component => component.Palette, braise)
            .Add(component => component.Font, font)
            .Add(component => component.Density, LyraDensity.Spacious)
            .Add(component => component.BackdropMotion, false)
            .Add(component => component.SnapshotKey, "site:theme")
            .AddChildContent("Contenu"));

        Assert.Equal("site:theme", scope.Find(".lyra-theme-scope").GetAttribute("data-lyra-theme-snapshot"));
        var apply = Assert.Single(module.Invocations["apply"]);
        var snapshot = Assert.Single(module.Invocations["snapshot"]).Arguments;
        Assert.Equal("site:theme", snapshot[1]);
        Assert.Equal(LyraThemeScope.SnapshotVersion, snapshot[2]);
        Assert.Equal("system", snapshot[3]);
        Assert.Equal("spacious", snapshot[4]);
        Assert.False((bool)snapshot[5]!);

        // The halves are the very tokens the scope painted: theme shape, palette colours and font.
        var light = Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(snapshot[6]);
        var dark = Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(snapshot[7]);
        Assert.Equal((IReadOnlyDictionary<string, string>)apply.Arguments[1]!, light);
        Assert.Equal((IReadOnlyDictionary<string, string>)apply.Arguments[2]!, dark);
        Assert.Equal(braise.Dark["--lyra-color-accent"], dark["--lyra-color-accent"]);
        Assert.Equal(font.Family, light["--lyra-font-family"]);

        // The scope that keeps the snapshot takes over from the boot copy in the call that paints it.
        Assert.True((bool)apply.Arguments[4]!);
    }

    [Fact]
    public void The_snapshot_is_written_again_only_when_the_look_changes()
    {
        var module = JSInterop.SetupModule(ThemeModule);
        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.Light)
            .Add(component => component.SnapshotKey, "site:theme")
            .AddChildContent("Contenu"));

        var first = Assert.Single(module.Invocations["snapshot"]).Arguments;
        Assert.Equal("light", first[3]);
        Assert.Null(first[6]);
        Assert.Null(first[7]);

        scope.Render(parameters => parameters.Add(component => component.Appearance, LyraAppearance.Light));
        Assert.Single(module.Invocations["snapshot"]);

        scope.Render(parameters => parameters.Add(component => component.Density, LyraDensity.Compact));
        Assert.Equal(2, module.Invocations["snapshot"].Count);
        Assert.Equal("compact", module.Invocations["snapshot"][1].Arguments[4]);

        scope.Render(parameters => parameters.Add(component => component.Palette, LyraThemePalettes.All[1]));
        Assert.Equal(3, module.Invocations["snapshot"].Count);
        Assert.Same(LyraThemePalettes.All[1].Light, module.Invocations["snapshot"][2].Arguments[6]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_snapshot_key_is_no_key(string key)
    {
        var module = JSInterop.SetupModule(ThemeModule);

        var scope = Render<LyraThemeScope>(parameters => parameters
            .Add(component => component.Appearance, LyraAppearance.Dark)
            .Add(component => component.SnapshotKey, key)
            .AddChildContent("Contenu"));

        Assert.Empty(module.Invocations["snapshot"]);
        Assert.False(scope.Find(".lyra-theme-scope").HasAttribute("data-lyra-theme-snapshot"));
    }

    /// <summary>
    /// The boot script and the scope share a contract the compiler cannot see: the snapshot version, the
    /// attribute that names the scope, the hand-over entry point and the root marker the stylesheet paints.
    /// </summary>
    [Fact]
    public void The_boot_script_reads_the_contract_the_scope_writes()
    {
        var wwwroot = Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot");
        var boot = File.ReadAllText(Path.Combine(wwwroot, "lyra-boot.js"));
        var theme = File.ReadAllText(Path.Combine(wwwroot, "lyra-theme.js"));

        var version = Regex.Match(boot, @"var snapshotVersion = (\d+);", RegexOptions.None, TimeSpan.FromSeconds(1));
        Assert.True(version.Success);
        Assert.Equal(LyraThemeScope.SnapshotVersion, int.Parse(version.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Contains("data.themeSnapshotKey", boot, StringComparison.Ordinal);
        Assert.Contains("'[data-lyra-theme-snapshot]'", boot, StringComparison.Ordinal);
        Assert.Contains("handOverTheme: handOverTheme", boot, StringComparison.Ordinal);
        Assert.Contains("boot.handOverTheme()", theme, StringComparison.Ordinal);
        foreach (var attribute in new[] { "data-lyra-theme", "data-lyra-theme-resolved", "data-lyra-density", "data-lyra-backdrop-motion", "data-lyra-theme-boot" })
        {
            Assert.Contains($"setOnRoot('{attribute}'", boot, StringComparison.Ordinal);
        }

        Assert.Contains(":root[data-lyra-theme-boot]", StylesheetSource.Read(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The limits <c>lyra-boot.js</c> puts on a stored snapshot (token count, name, value length and content)
    /// must let through every look the scope can paint: a limit tighter than the catalog would silently drop a
    /// real look on the next visit.
    /// </summary>
    [Fact]
    public void The_boot_script_limits_admit_every_look_of_the_catalog()
    {
        var boot = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "lyra-boot.js"));
        var maxTokens = Limit(boot, "maxTokens");
        var maxValue = Limit(boot, "maxTokenValueLength");
        var module = JSInterop.SetupModule(ThemeModule);
        var combinations = LyraThemePresets.All.Select(preset => (preset, LyraThemePalettes.All[0], LyraThemeFonts.All[0]))
            .Concat(LyraThemePalettes.All.Select(palette => (LyraThemePresets.All[0], palette, LyraThemeFonts.All[0])))
            .Concat(LyraThemeFonts.All.Select(font => (LyraThemePresets.All[0], LyraThemePalettes.All[0], font)))
            .ToList();
        var refused = new[] { "url(", "image(", "image-set(", "src(", "expression(", "@import", "/*" };

        foreach (var (preset, palette, font) in combinations)
        {
            Render<LyraThemeScope>(parameters => parameters
                .Add(component => component.Appearance, LyraAppearance.Light)
                .Add(component => component.Preset, preset)
                .Add(component => component.Palette, palette)
                .Add(component => component.Font, font)
                .Add(component => component.SnapshotKey, "site:theme")
                .AddChildContent("Contenu"));
            var arguments = module.Invocations["snapshot"].Last().Arguments;
            foreach (var half in new[] { arguments[6], arguments[7] })
            {
                var tokens = Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(half);
                var look = $"{preset.Name} / {palette.Name} / {font.Name}";
                Assert.True(tokens.Count <= maxTokens, $"{look}: {tokens.Count} tokens");
                foreach (var (name, value) in tokens)
                {
                    Assert.Matches("^--[A-Za-z0-9_-]{1,64}$", name);
                    Assert.True(value.Length <= maxValue, $"{look}: {name} is {value.Length} characters long");
                    Assert.DoesNotContain(value, character => character is ';' or '{' or '}' or '<' or '>' or '\\' || char.IsControl(character));
                    Assert.DoesNotContain(refused, token => value.Contains(token, StringComparison.OrdinalIgnoreCase));
                }
            }
        }
    }

    private static int Limit(string script, string name)
    {
        var match = Regex.Match(script, @"var " + name + @" = (\d+);", RegexOptions.None, TimeSpan.FromSeconds(1));
        Assert.True(match.Success, name + " is not declared in lyra-boot.js");
        return int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
