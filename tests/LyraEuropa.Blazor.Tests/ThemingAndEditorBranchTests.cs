using Bunit;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// Theming and editor components in shapes their suites leave out: a palette picked in the appearance
/// window, a summary that names the control size once the host binds it, and a renamed diff file that
/// lacks one of its two paths.
/// </summary>
public sealed class ThemingAndEditorBranchTests : LyraBunitContext
{
    [Fact]
    public void AppearanceWindow_PaletteChosenInItsList_IsHandedToTheHost()
    {
        var picked = new List<LyraThemePalette?>();
        var window = Render<LyraAppearanceWindow>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.PaletteChanged, value => picked.Add(value)));

        window.Find("select[aria-label='Palette']").Change("1");

        Assert.NotNull(Assert.Single(picked));
    }

    [Fact]
    public void AppearanceSummary_NamesTheControlSize_OnceTheHostBindsIt()
    {
        var settings = Render<LyraAppearanceSettings>(parameters => parameters
            .Add(component => component.Compact, true)
            .Add(component => component.ControlSizeLevel, 7)
            .Add(component => component.ControlSizeLevelChanged, _ => { }));

        Assert.EndsWith("Contrôles 7", settings.Find(".lyra-appearance-settings__summary").TextContent.Trim(), StringComparison.Ordinal);

        // A host that controls the settings (another callback bound) without the control size never shows it.
        var unbound = Render<LyraAppearanceSettings>(parameters => parameters
            .Add(component => component.Compact, true)
            .Add(component => component.DensityChanged, _ => { }));
        Assert.DoesNotContain("Contrôles", unbound.Find(".lyra-appearance-settings__summary").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void UnifiedDiff_RenamedFileWithoutItsOldPath_ShowsTheOneItHas()
    {
        var diff = Render<LyraUnifiedDiff>(parameters => parameters
            .Add(component => component.Files, [new LyraDiffFile(null, "src/nouveau.cs", LyraDiffFileStatus.Renamed, false, [])]));

        Assert.Contains("src/nouveau.cs", diff.Markup, StringComparison.Ordinal);

        var withoutNew = Render<LyraUnifiedDiff>(parameters => parameters
            .Add(component => component.Files, [new LyraDiffFile("src/ancien.cs", null, LyraDiffFileStatus.Renamed, false, [])]));
        Assert.Contains("src/ancien.cs", withoutNew.Markup, StringComparison.Ordinal);
    }
}
