using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

using Row = LyraEuropa.Blazor.Tests.NamedRow;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The recurring requests of the client applications on the grid (PLAN-001 lot 5): Enter and Escape in a
/// row being edited, a row that keeps its height when it enters edit mode, rows that alternate by default
/// and a header written in the cell font.
/// </summary>
public sealed partial class DataGridEditRowAndDefaultsTests : LyraBunitContext
{
    private static readonly IReadOnlyList<Row> Rows = DataGridTestSetup.ThreeNamed;

    private IRenderedComponent<LyraDataGrid<Row>> RenderGrid(Action<ComponentParameterCollectionBuilder<LyraDataGrid<Row>>>? configure = null) =>
        this.RenderDataGrid(Rows, builder => DataGridTestSetup.PropertyColumn<Row>(builder, 0, nameof(Row.Name), "Nom"), configure);

    // ---- G-D29-03: Enter saves, Escape cancels ----

    /// <summary>
    /// The keys are read by the grid script (bUnit runs no script): a keydown listener on the document,
    /// in the capture phase so the editor's state is read before any handler of the page changes it, that
    /// presses the row's own save or cancel button (the path of a click: OnRowUpdate, OnRowEditCancel),
    /// commits the value typed in the field first, and leaves both keys to an open list, calendar or
    /// disclosure in the cell and Enter to a multi-line field. The behaviour itself is driven with real
    /// keys by the scripts probe (eng/scripts-probe/keys.mjs, grid step).
    /// </summary>
    [Fact]
    public void The_grid_script_saves_on_Enter_and_cancels_on_Escape_through_the_row_buttons()
    {
        var script = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "grid", "edit-focus.js"));
        var grid = File.ReadAllText(Path.Combine(ShippedLookTests.RepositoryRoot(), "src", "LyraEuropa.Blazor", "wwwroot", "lyra-grid.js"));

        Assert.Contains("from './grid/edit-focus.js'", grid, StringComparison.Ordinal);
        Assert.Matches(@"document\.addEventListener\('keydown', event => \{[\s\S]*?\}, \{ capture: true \}\);", script);
        Assert.Contains("lyra-data-grid__row--editing", script, StringComparison.Ordinal);
        Assert.Contains("lyra-data-grid__action--save", script, StringComparison.Ordinal);
        Assert.Contains("lyra-data-grid__action--cancel", script, StringComparison.Ordinal);
        Assert.Contains("new Event('change', { bubbles: true })", script, StringComparison.Ordinal);
        // The editors that keep the keys for themselves.
        Assert.Contains("[aria-expanded=\"true\"]", script, StringComparison.Ordinal);
        Assert.Contains("details[open]", script, StringComparison.Ordinal);
        Assert.Contains("HTMLTextAreaElement", script, StringComparison.Ordinal);
        Assert.Contains("isContentEditable", script, StringComparison.Ordinal);
        Assert.Contains("aria-multiline", script, StringComparison.Ordinal);
    }

    /// <summary>The buttons the keys press: one save and one cancel in the row being edited, none elsewhere.</summary>
    [Fact]
    public async Task The_row_being_edited_holds_the_save_and_cancel_buttons_the_keys_press()
    {
        var updated = new List<int>();
        var cancelled = new List<int>();
        var grid = Render<LyraDataGrid<Row>>(parameters => parameters
            .Add(component => component.Items, Rows)
            .Add(component => component.KeyOf, row => row.Id)
            .Add(component => component.OnRowUpdate, row => updated.Add(row.Id))
            .Add(component => component.OnRowEditCancel, row => cancelled.Add(row.Id))
            .Add(component => component.Columns, (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraDataGridColumn<Row>>(0);
                builder.AddComponentParameter(1, nameof(LyraDataGridColumn<Row>.Property), nameof(Row.Name));
                builder.AddComponentParameter(2, nameof(LyraDataGridColumn<Row>.EditTemplate), (RenderFragment<Row>)(row => inner =>
                {
                    inner.OpenElement(0, "input");
                    inner.AddAttribute(1, "value", row.Name);
                    inner.CloseElement();
                }));
                builder.CloseComponent();
            })));

        await grid.InvokeAsync(() => grid.Instance.EditRowAsync(Rows[1]));

        var row = grid.Find("tr.lyra-data-grid__row--editing");
        Assert.Equal("1", row.GetAttribute("data-lyra-row-index"));
        Assert.Single(grid.FindAll(".lyra-data-grid__action--save"));
        Assert.Single(grid.FindAll(".lyra-data-grid__action--cancel"));
        grid.Find("tr.lyra-data-grid__row--editing > td.lyra-data-grid__actions .lyra-data-grid__action--save").Click();
        Assert.Equal([2], updated);

        await grid.InvokeAsync(() => grid.Instance.EditRowAsync(Rows[2]));
        grid.Find("tr.lyra-data-grid__row--editing > td.lyra-data-grid__actions .lyra-data-grid__action--cancel").Click();
        Assert.Equal([3], cancelled);
        Assert.Empty(grid.FindAll("tr.lyra-data-grid__row--editing"));
    }

    // ---- G-D26-04: the edit row keeps the height of a read row ----

    private const string EditorCell = ".lyra-data-grid:not(.lyra-data-grid--fixed-row-height) tbody tr.lyra-data-grid__row--editing > td[data-lyra-col]:not(.lyra-data-grid__cell--text)";

    /// <summary>
    /// A read cell is its block padding twice and one line; an editor is one control tall, taller than the
    /// line in every density (28, 24 and 34 px against a 22.4 px line). The cells holding an editor give
    /// up half of the difference on each side, so the row keeps its read height, measured 40 then 45 px on
    /// the showcase before (default density). A control laid on the top of its line box makes that box
    /// exactly the taller of the line and the control: a baseline or middle alignment added the strut's
    /// overhang to it.
    /// </summary>
    [Fact]
    public void A_cell_holding_an_editor_trades_its_padding_for_the_control_so_the_row_keeps_its_height()
    {
        var cell = ShippedLookTests.Body(EditorCell);
        Assert.Equal(
            "max(0px, var(--lyra-cell-pad-y) - max(0px, (var(--lyra-control-height) - 1lh) / 2))",
            ShippedLookTests.Value(cell, "padding-block"));

        var controls = ShippedLookTests.Body(EditorCell + " :is(input, select, button, .lyra-input, .lyra-button)");
        Assert.Equal("top", ShippedLookTests.Value(controls, "vertical-align"));

        // A fixed row height keeps its own rule (recette R-017).
        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid--fixed-row-height tbody tr.lyra-data-grid__row--editing td"), "padding-block"));
    }

    // ---- D3: alternating rows by default ----

    [Fact]
    public void Rows_alternate_by_default_and_a_grid_can_still_opt_out()
    {
        var grid = RenderGrid();
        Assert.True(grid.Instance.AllowAlternatingRows);
        Assert.Contains("lyra-data-grid--striped", grid.Find(".lyra-data-grid").ClassList);
        Assert.Contains("lyra-data-grid__row--alternate", grid.Find("tbody tr[data-lyra-row-index='1']").ClassList);
        Assert.DoesNotContain("lyra-data-grid__row--alternate", grid.Find("tbody tr[data-lyra-row-index='0']").ClassList);

        var plain = RenderGrid(parameters => parameters.Add(component => component.AllowAlternatingRows, false));
        Assert.DoesNotContain("lyra-data-grid--striped", plain.Find(".lyra-data-grid").ClassList);
        Assert.Empty(plain.FindAll(".lyra-data-grid__row--alternate"));
    }

    /// <summary>
    /// The floor between two adjacent rows in dark mode (owner decision D3): at least the weakest light
    /// set, 1.063:1 at 4 % (Trou noir with the Essentiel palette).
    /// </summary>
    private const double StripeFloor = 1.06;

    /// <summary>
    /// An alternate row lays a share of the text colour over the grid frame. At 4 %, the light sets hold
    /// 1.063 to 1.093:1 between adjacent rows, the dark ones only 1.055:1 on a black frame (the Horizon
    /// palette, 2026-10-12). The dark scopes take 5 %, so every theme and palette in dark mode keeps the
    /// two rows at least as far apart as in light mode, while the light share stays 4 %.
    /// </summary>
    [Theory]
    [MemberData(nameof(ThemeContrastMatrixTests.Sets), MemberType = typeof(ThemeContrastMatrixTests))]
    public void Adjacent_rows_stay_apart_in_dark_mode(string themeName, string paletteName, LyraAppearance mode)
    {
        if (mode != LyraAppearance.Dark)
        {
            return;
        }

        var theme = LyraThemePresets.All.Single(entry => entry.Name == themeName);
        var palette = LyraThemePalettes.All.Single(entry => entry.Name == paletteName);
        var tokens = theme.With(palette).For(mode);
        var frame = ThemeTokenResolution.Resolve(tokens, tokens.TryGetValue("--lyra-grid-background", out var grid) ? grid
            : tokens.TryGetValue("--lyra-card-background", out var card) ? card
            : tokens["--lyra-color-surface"]);
        var stripe = ThemeColor.Mix(ThemeTokenResolution.Resolve(tokens, tokens["--lyra-color-text"]), frame, StripeShare(dark: true));

        var contrast = ThemeColor.Contrast(stripe, frame);
        Assert.True(contrast >= StripeFloor, string.Create(CultureInfo.InvariantCulture, $"{themeName} + {paletteName}: alternate row {stripe} on frame {frame}: {contrast:F3}, below {StripeFloor:F2}"));
    }

    [Fact]
    public void The_stripe_share_is_a_scope_token_four_percent_in_light_and_raised_in_dark()
    {
        var alternate = ShippedLookTests.Body(".lyra-data-grid--striped .lyra-data-grid__row--alternate");
        Assert.Equal("color-mix(in srgb, var(--lyra-color-text) var(--lyra-grid-stripe-share, 4%), transparent)", ShippedLookTests.Value(alternate, "--lyra-row-fill"));
        Assert.Equal(0.04, StripeShare(dark: false));
        Assert.True(StripeShare(dark: true) > 0.04);
    }

    /// <summary>The share of the text colour an alternate row takes, read from the shipped scopes.</summary>
    private static double StripeShare(bool dark)
    {
        var body = ShippedLookTests.BodyWith(dark ? "[data-lyra-theme=\"dark\"]" : "[data-lyra-theme=\"light\"],\n[data-lyra-theme=\"system\"]", "--lyra-grid-stripe-share:");
        var value = ShippedLookTests.Value(body, "--lyra-grid-stripe-share");
        return double.Parse(Percent().Match(value).Groups["value"].Value, CultureInfo.InvariantCulture) / 100;
    }

    [GeneratedRegex(@"^(?<value>\d+(?:\.\d+)?)%$")]
    private static partial Regex Percent();

    // ---- D4: the header in the cell font ----

    /// <summary>
    /// The header titles took the small size (12 px under 14 px cells). They now follow the cell font
    /// through a token whose default is the font of the grid itself (1em on the header cells); a host
    /// gives it <c>var(--lyra-font-size-sm)</c> to restore the small titles. The padding of the header
    /// cells is the one of the body cells, so the header grows with its titles as a row grows with its text.
    /// </summary>
    [Fact]
    public void The_header_is_written_in_the_cell_font_through_its_own_token()
    {
        var head = ShippedLookTests.Body(".lyra-data-grid thead > tr > *");
        Assert.Equal("var(--lyra-grid-header-font-size, 1em)", ShippedLookTests.Value(head, "font-size"));
        Assert.Equal("var(--lyra-font-size-base)", ShippedLookTests.Value(ShippedLookTests.Rules().First(rule => rule.Selector == ".lyra-data-grid").Body, "font-size"));
        Assert.Equal("var(--lyra-cell-pad-y) var(--lyra-space-md)", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid__table :is(th, td)"), "padding"));
    }
}
