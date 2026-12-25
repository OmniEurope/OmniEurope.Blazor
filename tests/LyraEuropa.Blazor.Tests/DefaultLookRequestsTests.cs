using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The recurring requests of the applications on the default look (PLAN-001 lot 5): stat tiles of one
/// row as tall as each other, a chart never taller than the window, an icon-only button square whatever
/// names it, and the line numbers of a log that stay in place when it scrolls sideways. What only a
/// browser measures (the heights, the scroll) is left to the showcase.
/// </summary>
public sealed class DefaultLookRequestsTests : LyraBunitContext
{
    private static readonly RenderFragment LoneIcon = builder =>
    {
        builder.OpenComponent<LyraIcon>(0);
        builder.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Delete);
        builder.CloseComponent();
    };

    // ---- G-D23-03: stat tiles of a row share the tallest height ----

    [Fact]
    public void A_stat_tile_fills_the_height_of_its_column_like_a_navigation_tile()
    {
        var tile = ShippedLookTests.Body(".lyra-stat-tile");

        Assert.Equal("100%", ShippedLookTests.Value(tile, "block-size"));
        // Border and padding count inside that height, so a stretched tile does not overflow its column.
        Assert.Contains(ShippedLookTests.Rules(), rule => rule.Selector.Contains(".lyra-stat-tile", StringComparison.Ordinal) && rule.Body.Contains("box-sizing: border-box", StringComparison.Ordinal));
    }

    // ---- G-D35-02: a default height cap and MaxHeight ----

    [Fact]
    public void A_chart_drawing_is_capped_in_height_by_default_and_keeps_its_proportions()
    {
        var svg = ShippedLookTests.Body(".lyra-chart__svg");
        Assert.Equal("var(--lyra-chart-max-height, min(32rem, 70vh))", ShippedLookTests.Value(svg, "max-height"));

        var chart = Render<LyraChart>(parameters => parameters.Add(component => component.Label, "Soldes"));
        // Capped, the drawing is fitted whole in the middle of its box, never stretched.
        Assert.Equal("xMidYMid meet", chart.Find("svg.lyra-chart__svg").GetAttribute("preserveAspectRatio"));
        Assert.Null(chart.Instance.MaxHeight);
        // The default cap is the stylesheet's alone: the script that writes a cap of the host is not loaded.
        Assert.DoesNotContain(JSInterop.Invocations, invocation => invocation.Identifier == "import" && Equals(invocation.Arguments[0], LyraModules.Interop));
    }

    // A chart capped at <paramref name="maxHeight"/>, once the interop script has been given the cap.
    private (BunitJSModuleInterop Module, IRenderedComponent<LyraChart> Chart) RenderCappedOnce(string maxHeight)
    {
        var module = JSInterop.SetupModule(LyraModules.Interop);
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Soldes")
            .Add(component => component.MaxHeight, maxHeight));
        chart.WaitForAssertion(() => Assert.Single(module.Invocations["applyChartMaxHeight"]));
        return (module, chart);
    }

    [Theory]
    [InlineData("20rem")]
    [InlineData("480px")]
    [InlineData("60vh")]
    [InlineData("none")]
    public void A_chart_MaxHeight_is_pushed_as_a_custom_property_by_the_interop_script(string maxHeight)
    {
        var (module, _) = RenderCappedOnce(maxHeight);
        Assert.Equal(maxHeight, module.Invocations["applyChartMaxHeight"][0].Arguments[1]);
    }

    [Fact]
    public void A_chart_MaxHeight_removed_gives_the_default_cap_back_and_is_not_pushed_again_unchanged()
    {
        var (module, chart) = RenderCappedOnce("20rem");

        chart.Render(parameters => parameters.Add(component => component.Description, "Par mois"));
        Assert.Single(module.Invocations["applyChartMaxHeight"]);

        chart.Render(parameters => parameters.Add(component => component.MaxHeight, (string?)null));
        chart.WaitForAssertion(() => Assert.Equal(2, module.Invocations["applyChartMaxHeight"].Count));
        Assert.Null(module.Invocations["applyChartMaxHeight"][1].Arguments[1]);
    }

    [Theory]
    [InlineData("20")]
    [InlineData("20rem; color: red")]
    [InlineData("calc(100vh - 2rem)")]
    public void A_chart_refuses_a_MaxHeight_that_is_not_a_plain_length(string maxHeight)
    {
        var exception = Assert.Throws<ArgumentException>(() => Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Soldes")
            .Add(component => component.MaxHeight, maxHeight)));

        Assert.Equal(nameof(LyraChart.MaxHeight), exception.ParamName);
    }

    [Fact]
    public async Task A_chart_on_a_lost_circuit_neither_sizes_nor_fails_and_still_releases_its_script()
    {
        var runtime = new ManualJSRuntime { Module = new RecordingModule { DisposeFailure = new JSDisconnectedException("gone") } };
        runtime.Module.CallFailures["applyChartMaxHeight"] = new JSDisconnectedException("gone");
        Services.AddSingleton<IJSRuntime>(runtime);
        var chart = Render<LyraChart>(parameters => parameters
            .Add(component => component.Label, "Soldes")
            .Add(component => component.MaxHeight, "20rem"));
        chart.WaitForAssertion(() => Assert.Equal(["applyChartMaxHeight", "attach"], runtime.Module.Calls));

        await chart.Instance.DisposeAsync();

        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public async Task A_chart_that_never_set_MaxHeight_only_measures_its_drawing()
    {
        var runtime = new ManualJSRuntime();
        Services.AddSingleton<IJSRuntime>(runtime);
        var chart = Render<LyraChart>(parameters => parameters.Add(component => component.Label, "Soldes"));

        chart.WaitForAssertion(() => Assert.Equal(["attach"], runtime.Module.Calls));
        await chart.Instance.DisposeAsync();

        // Measured for the size of its text, then detached and released; no cap is written.
        Assert.Equal(["attach", "detach"], runtime.Module.Calls);
        Assert.True(runtime.Module.Disposal.Task.IsCompleted);
    }

    [Fact]
    public void The_interop_script_writes_the_chart_cap_through_the_CSSOM()
    {
        var script = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "lyraInterop.js"));

        Assert.Contains("export function applyChartMaxHeight(figure, maxHeight)", script, StringComparison.Ordinal);
        Assert.Contains("style.setProperty('--lyra-chart-max-height'", script, StringComparison.Ordinal);
        Assert.Contains("style.removeProperty('--lyra-chart-max-height')", script, StringComparison.Ordinal);
    }

    // ---- G-D25-03: an icon-only button is square whatever names it ----

    [Fact]
    public void An_icon_only_button_named_by_its_title_is_square_and_named_by_that_title()
    {
        var button = Render<LyraButton>(parameters => parameters
            .AddUnmatched("title", "Supprimer")
            .Add(component => component.Icon, LoneIcon));

        var element = button.Find("button");
        Assert.Contains("lyra-button--icon", element.ClassList);
        Assert.Equal("Supprimer", element.GetAttribute("aria-label"));
        Assert.Equal("Supprimer", element.GetAttribute("title"));
        Assert.Single(button.FindAll(".lyra-button__content > .lyra-icon"));

        var square = ShippedLookTests.Body(".lyra-button--icon");
        Assert.Equal("max(1.5rem, var(--lyra-button-size, var(--lyra-control-height)))", ShippedLookTests.Value(square, "min-inline-size"));
        Assert.Equal("0", ShippedLookTests.Value(square, "padding-inline"));
    }

    [Fact]
    public void An_icon_only_button_keeps_its_Label_over_its_title_and_is_square_without_any_name()
    {
        var labelled = Render<LyraButton>(parameters => parameters
            .AddUnmatched("title", "Info-bulle")
            .Add(component => component.Label, "Supprimer la ligne")
            .Add(component => component.Icon, LoneIcon));
        var bare = Render<LyraButton>(parameters => parameters.Add(component => component.Icon, LoneIcon));

        Assert.Equal("Supprimer la ligne", labelled.Find("button").GetAttribute("aria-label"));
        Assert.Contains("lyra-button--icon", bare.Find("button").ClassList);
        Assert.False(bare.Find("button").HasAttribute("aria-label"));
    }

    [Fact]
    public void A_button_with_an_icon_and_text_draws_the_icon_before_the_text_and_is_neither_squared_nor_renamed_by_its_title()
    {
        var withIcon = Render<LyraButton>(parameters => parameters
            .AddUnmatched("title", "Supprimer la sélection")
            .Add(component => component.Icon, LoneIcon)
            .AddChildContent("Supprimer"));

        var element = withIcon.Find("button");
        Assert.DoesNotContain("lyra-button--icon", element.ClassList);
        Assert.False(element.HasAttribute("aria-label"));

        var content = withIcon.Find(".lyra-button__content");
        Assert.True(content.FirstElementChild!.ClassList.Contains("lyra-icon"));
        Assert.Equal("Supprimer", content.TextContent.Trim());
        Assert.True(content.InnerHtml.IndexOf("lyra-icon", StringComparison.Ordinal) < content.InnerHtml.IndexOf("Supprimer", StringComparison.Ordinal));
    }

    [Fact]
    public void A_button_with_text_only_has_no_icon_markup_and_is_neither_squared_nor_renamed_by_its_title()
    {
        var textOnly = Render<LyraButton>(parameters => parameters
            .AddUnmatched("title", "Enregistrer le brouillon")
            .AddChildContent("Enregistrer"));
        var markup = Render<LyraButton>(parameters => parameters.AddChildContent("<b>Gras</b>"));

        foreach (var component in new[] { textOnly, markup })
        {
            var element = component.Find("button");
            Assert.DoesNotContain("lyra-button--icon", element.ClassList);
            Assert.False(element.HasAttribute("aria-label"));
            Assert.Empty(component.FindAll(".lyra-icon"));
        }
    }

    [Fact]
    public void An_icon_only_button_without_a_usable_title_gets_no_invented_name()
    {
        var untitled = Render<LyraButton>(parameters => parameters
            .AddUnmatched("data-probe", "kept")
            .Add(component => component.Icon, LoneIcon));
        var blank = Render<LyraButton>(parameters => parameters
            .AddUnmatched("title", "   ")
            .Add(component => component.Icon, LoneIcon));
        var nullTitle = Render<LyraButton>(parameters => parameters
            .AddUnmatched("title", null!)
            .Add(component => component.Icon, LoneIcon));
        var empty = Render<LyraButton>();

        foreach (var button in new[] { untitled, blank, nullTitle })
        {
            Assert.Contains("lyra-button--icon", button.Find("button").ClassList);
            Assert.False(button.Find("button").HasAttribute("aria-label"));
        }

        Assert.DoesNotContain("lyra-button--icon", empty.Find("button").ClassList);
    }

    // ---- G-D26-05: line number and time stay at the start of the log ----

    [Fact]
    public void The_number_and_the_time_of_a_log_line_share_a_gutter_that_sticks_to_the_start()
    {
        var viewer = Render<LyraLogViewer>(parameters => parameters
            .Add(component => component.Lines, [new LyraLogLine("Démarrage", LyraLogLevel.Information, new DateTimeOffset(2026, 10, 12, 8, 30, 0, TimeSpan.Zero))])
            .Add(component => component.TimeZone, TimeZoneInfo.Utc));

        var gutter = viewer.Find(".lyra-log-viewer__line > .lyra-log-viewer__gutter");
        Assert.NotNull(gutter.QuerySelector(".lyra-log-viewer__number"));
        Assert.NotNull(gutter.QuerySelector("time.lyra-log-viewer__time"));

        var css = ShippedLookTests.Body(".lyra-log-viewer__gutter");
        Assert.Equal("sticky", ShippedLookTests.Value(css, "position"));
        Assert.Equal("0", ShippedLookTests.Value(css, "inset-inline-start"));
        // Opaque: the tint of the row laid over the surface of the log, so no scrolled text shows through.
        Assert.Equal("linear-gradient(var(--lyra-log-row-tint, transparent), var(--lyra-log-row-tint, transparent)), var(--lyra-log-viewer-surface)", ShippedLookTests.Value(css, "background"));
    }

    [Theory]
    [InlineData(".lyra-log-viewer__line--warning", "var(--lyra-color-warning-subtle)")]
    [InlineData(".lyra-log-viewer__line--error", "var(--lyra-color-danger-subtle)")]
    [InlineData(".lyra-log-viewer__line--current", "color-mix(in srgb, var(--lyra-color-accent) 14%, transparent)")]
    public void Every_tinted_log_row_gives_its_gutter_the_same_tint(string selector, string tint)
    {
        var row = ShippedLookTests.Body(selector);

        Assert.Equal(tint, ShippedLookTests.Value(row, "--lyra-log-row-tint"));
        Assert.Equal("var(--lyra-log-row-tint)", ShippedLookTests.Value(row, "background"));
    }

    [Fact]
    public void A_log_without_numbers_nor_times_draws_no_gutter()
    {
        var viewer = Render<LyraLogViewer>(parameters => parameters
            .Add(component => component.Lines, [new LyraLogLine("Démarrage", LyraLogLevel.Information, null)])
            .Add(component => component.ShowLineNumbers, false));

        Assert.Empty(viewer.FindAll(".lyra-log-viewer__gutter"));
    }

    [Theory]
    [InlineData(true, false, true, ".lyra-log-viewer__number")]
    [InlineData(false, true, true, "time.lyra-log-viewer__time")]
    [InlineData(true, true, false, ".lyra-log-viewer__number")]
    public void The_gutter_holds_only_what_the_log_shows(bool numbers, bool timestamps, bool hasTime, string shown)
    {
        var timestamp = hasTime ? new DateTimeOffset(2026, 10, 12, 8, 30, 0, TimeSpan.Zero) : (DateTimeOffset?)null;
        var viewer = Render<LyraLogViewer>(parameters => parameters
            .Add(component => component.Lines, [new LyraLogLine("Démarrage", LyraLogLevel.Information, timestamp)])
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.ShowLineNumbers, numbers)
            .Add(component => component.ShowTimestamps, timestamps));

        var gutter = viewer.Find(".lyra-log-viewer__gutter");
        Assert.Single(gutter.Children);
        Assert.NotNull(gutter.QuerySelector(shown));
    }

    [Fact]
    public void A_log_with_its_times_hidden_and_no_numbers_draws_no_gutter()
    {
        var viewer = Render<LyraLogViewer>(parameters => parameters
            .Add(component => component.Lines, [new LyraLogLine("Démarrage", LyraLogLevel.Information, new DateTimeOffset(2026, 10, 12, 8, 30, 0, TimeSpan.Zero))])
            .Add(component => component.TimeZone, TimeZoneInfo.Utc)
            .Add(component => component.ShowLineNumbers, false)
            .Add(component => component.ShowTimestamps, false));

        Assert.Empty(viewer.FindAll(".lyra-log-viewer__gutter"));
    }
}
