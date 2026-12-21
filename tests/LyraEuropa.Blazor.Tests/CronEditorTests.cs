using System.Globalization;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraCronEditor"/>: the simple kinds write the right expression, an expression already bound selects its
/// kind, an invalid text shows its error without touching the bound value, and the description and the next runs
/// follow the clock, the time zone and the interface language.
/// </summary>
public sealed class CronEditorTests : LyraBunitContext
{
    private static readonly DateTimeOffset Now = new(2026, 1, 4, 0, 0, 0, TimeSpan.Zero);

    private string _value = default!;
    private int _changes;

    public CronEditorTests() => Services.AddSingleton<TimeProvider>(new ManualTimeProvider(Now));

    private IRenderedComponent<LyraCronEditor> RenderEditor(string? initial = null, Action<ComponentParameterCollectionBuilder<LyraCronEditor>>? more = null)
    {
        _value = initial!;
        return Render<LyraCronEditor>(parameters =>
        {
            parameters
                .Add(component => component.Value, _value)
                .Add(component => component.ValueExpression, () => _value)
                .Add(component => component.ValueChanged, EventCallback.Factory.Create<string>(this, changed =>
                {
                    _value = changed;
                    _changes++;
                }));
            more?.Invoke(parameters);
        });
    }

    private static void Pick(IRenderedComponent<LyraCronEditor> editor, int index) =>
        editor.FindAll("button[role=radio]")[index].Click();

    private static IElement Radio(IRenderedComponent<LyraCronEditor> editor, int index) => editor.FindAll("button[role=radio]")[index];

    private static IElement Number(IRenderedComponent<LyraCronEditor> editor, int index) => editor.FindAll("input[type=number]")[index];

    private static IElement Day(IRenderedComponent<LyraCronEditor> editor, string name) =>
        editor.Find($"button[aria-pressed][aria-label='{name}']");

    private static IDisposable English()
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        return new Restore(culture, uiCulture);
    }

    private sealed class Restore(CultureInfo culture, CultureInfo uiCulture) : IDisposable
    {
        public void Dispose()
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }

    [Fact]
    public void A_daily_time_writes_the_expression_without_seconds()
    {
        using var _ = English();
        var editor = RenderEditor();

        Number(editor, 0).Change("3");
        Assert.Equal("0 3 * * *", _value);
        Number(editor, 1).Change("45");
        Assert.Equal("45 3 * * *", _value);
    }

    [Fact]
    public void The_six_field_format_writes_the_seconds_first()
    {
        using var _ = English();
        var editor = RenderEditor(null, parameters => parameters.Add(component => component.Format, LyraCronFormat.WithSeconds));

        Number(editor, 0).Change("1");
        Number(editor, 1).Change("30");

        Assert.Equal("0 30 1 * * *", _value);
    }

    [Fact]
    public void Chosen_weekdays_write_a_list_and_the_last_one_cannot_be_removed()
    {
        using var _ = English();
        var editor = RenderEditor(null, parameters => parameters.Add(component => component.Format, LyraCronFormat.WithSeconds));

        Pick(editor, 1);
        Assert.Equal("0 0 0 * * 1", _value);
        Day(editor, "Friday").Click();
        Assert.Equal("0 0 0 * * 1,5", _value);
        Day(editor, "Sunday").Click();
        Assert.Equal("0 0 0 * * 0,1,5", _value);
        Day(editor, "Monday").Click();
        Day(editor, "Friday").Click();
        Day(editor, "Sunday").Click();
        // Sunday was the last one left.
        Assert.Equal("0 0 0 * * 0", _value);
        Assert.Equal("true", Day(editor, "Sunday").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void Weekday_buttons_follow_the_first_day_of_the_week_of_the_culture()
    {
        using var _ = English();
        var editor = RenderEditor("30 1 * * 1");

        var names = editor.FindAll("button[aria-pressed]").Select(button => button.GetAttribute("aria-label")).ToArray();

        Assert.Equal(["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"], names);

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            editor.Render();
            Assert.Equal("lundi", editor.FindAll("button[aria-pressed]")[0].GetAttribute("aria-label"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void An_hour_gap_writes_a_step_and_a_gap_of_one_writes_a_star()
    {
        using var _ = English();
        var editor = RenderEditor();

        Pick(editor, 2);
        Assert.Equal("0 */6 * * *", _value);
        Number(editor, 0).Change("4");
        Assert.Equal("0 */4 * * *", _value);
        Number(editor, 1).Change("15");
        Assert.Equal("15 */4 * * *", _value);
        Number(editor, 0).Change("1");
        Assert.Equal("15 * * * *", _value);
    }

    [Fact]
    public void A_day_of_the_month_writes_that_day()
    {
        using var _ = English();
        var editor = RenderEditor();

        Pick(editor, 3);
        Assert.Equal("0 0 1 * *", _value);
        Number(editor, 0).Change("15");
        Number(editor, 1).Change("4");
        Number(editor, 2).Change("30");

        Assert.Equal("30 4 15 * *", _value);
    }

    [Fact]
    public void A_number_out_of_range_is_brought_back_and_the_field_shows_it()
    {
        using var _ = English();
        var editor = RenderEditor("0 3 * * *");

        Number(editor, 0).Change("30");

        Assert.Equal("0 23 * * *", _value);
        Assert.Equal("23", Number(editor, 0).GetAttribute("value"));
        Number(editor, 1).Change("-5");
        Assert.Equal("0 23 * * *", _value);
    }

    [Fact]
    public void An_expression_already_bound_selects_its_kind_and_its_settings()
    {
        using var _ = English();
        var editor = RenderEditor("0 30 1 * * 1,5", parameters => parameters.Add(component => component.Format, LyraCronFormat.WithSeconds));

        Assert.Equal("true", Radio(editor, 1).GetAttribute("aria-checked"));
        Assert.Equal("true", Day(editor, "Monday").GetAttribute("aria-pressed"));
        Assert.Equal("true", Day(editor, "Friday").GetAttribute("aria-pressed"));
        Assert.Equal("false", Day(editor, "Tuesday").GetAttribute("aria-pressed"));
        Assert.Equal("1", Number(editor, 0).GetAttribute("value"));
        Assert.Equal("30", Number(editor, 1).GetAttribute("value"));
        Assert.Equal(0, _changes);
    }

    [Theory]
    [InlineData("30 1 * * *", 0)]
    [InlineData("30 1 * * 1,5", 1)]
    [InlineData("0 */6 * * *", 2)]
    [InlineData("30 4 15 * *", 3)]
    [InlineData("*/5 * * * *", 4)]
    [InlineData("30 1 * 6 *", 4)]
    public void Each_expression_selects_the_kind_it_is_equivalent_to_and_nothing_is_rewritten(string expression, int radio)
    {
        using var _ = English();

        var editor = RenderEditor(expression);

        Assert.Equal("true", Radio(editor, radio).GetAttribute("aria-checked"));
        Assert.Equal(expression, _value);
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void A_value_changed_from_outside_is_shown_again()
    {
        using var _ = English();
        var editor = RenderEditor("30 1 * * *");

        editor.Render(parameters => parameters
            .Add(component => component.Value, "0 */6 * * *")
            .Add(component => component.ValueExpression, () => _value));

        Assert.Equal("true", Radio(editor, 2).GetAttribute("aria-checked"));
        Assert.Equal("6", Number(editor, 0).GetAttribute("value"));
    }

    [Fact]
    public void A_text_that_is_not_an_expression_shows_its_error_and_does_not_overwrite_the_bound_value()
    {
        using var _ = English();
        var editor = RenderEditor("*/5 * * * *");
        var input = editor.Find("input.lyra-text-box");

        input.Input("not a cron");
        Assert.Equal("*/5 * * * *", _value);
        Assert.Equal(0, _changes);
        Assert.Equal("5 fields separated by spaces are expected.", editor.Find(".lyra-cron__error").TextContent);
        Assert.Equal("alert", editor.Find(".lyra-cron__error").GetAttribute("role"));
        Assert.Contains(editor.Find(".lyra-cron__error").Id!, editor.Find("input.lyra-text-box").GetAttribute("aria-describedby")!);

        input.Input("61 * * * *");
        Assert.Equal("Invalid value in the field Minutes.", editor.Find(".lyra-cron__error").TextContent);
        Assert.Equal("*/5 * * * *", _value);

        input.Input("");
        Assert.Equal("Enter a cron expression.", editor.Find(".lyra-cron__error").TextContent);
        Assert.Equal("*/5 * * * *", _value);
        Assert.Empty(editor.FindAll(".lyra-cron__next"));
    }

    [Fact]
    public void A_valid_text_is_written_once_it_is_complete_and_the_error_goes()
    {
        using var _ = English();
        var editor = RenderEditor("*/5 * * * *");
        var input = editor.Find("input.lyra-text-box");

        input.Input("*/10 * * *");
        Assert.Equal("*/5 * * * *", _value);
        input.Input("  */10 * * * * ");

        Assert.Equal("*/10 * * * *", _value);
        Assert.Empty(editor.FindAll(".lyra-cron__error"));
        Assert.Equal(5, editor.FindAll(".lyra-cron__next li").Count);
    }

    [Fact]
    public void A_bound_value_that_is_not_valid_shows_its_error_and_is_kept()
    {
        using var _ = English();

        var editor = RenderEditor("61 * * * *");

        Assert.Equal("true", Radio(editor, 4).GetAttribute("aria-checked"));
        Assert.Equal("61 * * * *", editor.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Equal("Invalid value in the field Minutes.", editor.Find(".lyra-cron__error").TextContent);
        Assert.Equal("61 * * * *", _value);
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void An_expression_of_the_other_format_is_an_error_not_a_rewrite()
    {
        using var _ = English();

        var editor = RenderEditor("0 30 1 * * 1,5");

        Assert.Equal("5 fields separated by spaces are expected.", editor.Find(".lyra-cron__error").TextContent);
        Assert.Equal("0 30 1 * * 1,5", _value);
    }

    [Fact]
    public void Changing_the_format_reads_the_value_again()
    {
        using var _ = English();
        var editor = RenderEditor("0 30 1 * * 1,5");
        Assert.NotEmpty(editor.FindAll(".lyra-cron__error"));

        editor.Render(parameters => parameters
            .Add(component => component.Format, LyraCronFormat.WithSeconds)
            .Add(component => component.Value, _value)
            .Add(component => component.ValueExpression, () => _value));

        Assert.Empty(editor.FindAll(".lyra-cron__error"));
        Assert.Equal("true", Radio(editor, 1).GetAttribute("aria-checked"));
    }

    [Fact]
    public void Choosing_the_raw_expression_changes_nothing_and_choosing_a_kind_writes_it()
    {
        using var _ = English();
        var editor = RenderEditor("30 1 * * 1,5");

        Pick(editor, 4);
        Assert.Equal("30 1 * * 1,5", editor.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Equal(0, _changes);
        Pick(editor, 0);

        Assert.Equal("30 1 * * *", _value);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void A_null_value_says_no_schedule_is_set_and_stays_null_until_a_setting_changes()
    {
        using var _ = English();

        var editor = RenderEditor();

        Assert.Equal("No schedule set.", editor.Find(".lyra-cron__description").TextContent);
        Assert.Empty(editor.FindAll(".lyra-cron__next"));
        Assert.Null(_value);
        Assert.Equal(0, _changes);
        Pick(editor, 4);
        Assert.Null(_value);
        Assert.Empty(editor.FindAll(".lyra-cron__error"));
    }

    [Fact]
    public void The_description_and_the_next_five_runs_are_shown_in_the_zone_with_its_label()
    {
        using var _ = English();

        var editor = RenderEditor("0 30 1 * * 1,5", parameters => parameters.Add(component => component.Format, LyraCronFormat.WithSeconds));

        Assert.Equal("Every week: Monday, Friday, at 1:30 AM.", editor.Find(".lyra-cron__description").TextContent);
        Assert.Equal("Time zone: UTC", editor.Find(".lyra-cron__zone").TextContent);
        var runs = editor.FindAll(".lyra-cron__next time");
        Assert.Equal(5, runs.Count);
        Assert.Equal(
            ["2026-01-05T01:30:00+00:00", "2026-01-09T01:30:00+00:00", "2026-01-12T01:30:00+00:00", "2026-01-16T01:30:00+00:00", "2026-01-19T01:30:00+00:00"],
            runs.Select(run => run.GetAttribute("datetime")).ToArray());
        Assert.Equal("Mon 1/5/2026 1:30:00 AM", runs[0].TextContent);
        Assert.Equal(editor.Find(".lyra-cron__next").GetAttribute("aria-labelledby"), editor.FindAll("p.lyra-cron__caption")[0].Id);
        Assert.Equal("0 30 1 * * 1,5", editor.Find(".lyra-cron__expression code").TextContent);
    }

    [Fact]
    public void The_zone_label_replaces_the_zone_identifier()
    {
        using var _ = English();

        var editor = RenderEditor("30 1 * * *", parameters => parameters.Add(component => component.TimeZoneLabel, "Server time (UTC)"));

        Assert.Equal("Time zone: Server time (UTC)", editor.Find(".lyra-cron__zone").TextContent);
    }

    [Fact]
    public void The_next_runs_are_in_the_zone_across_the_clock_changes_of_Paris()
    {
        using var _ = English();
        var paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
        Services.AddSingleton<TimeProvider>(new ManualTimeProvider(new DateTimeOffset(2026, 3, 27, 12, 0, 0, TimeSpan.Zero)));

        var editor = RenderEditor("30 2 * * *", parameters => parameters.Add(component => component.TimeZone, paris));

        Assert.Equal("Time zone: Europe/Paris", editor.Find(".lyra-cron__zone").TextContent);
        Assert.Equal(
            ["2026-03-28T02:30:00+01:00", "2026-03-29T03:00:00+02:00", "2026-03-30T02:30:00+02:00", "2026-03-31T02:30:00+02:00", "2026-04-01T02:30:00+02:00"],
            editor.FindAll(".lyra-cron__next time").Select(run => run.GetAttribute("datetime")).ToArray());
    }

    [Fact]
    public void An_expression_no_kind_describes_is_read_field_by_field()
    {
        using var _ = English();

        var editor = RenderEditor("*/20 8-18 1,2 jan,MAR 1-5");

        Assert.Equal(
            "Minutes: 0, 20, 40; Hours: 8-18; Days of the month: 1, 2; Months: January, March; Days of the week: Monday-Friday",
            editor.Find(".lyra-cron__description").TextContent);
        Assert.Empty(editor.FindAll(".lyra-cron__expression"));
    }

    [Fact]
    public void A_field_by_field_description_names_the_wildcards_and_the_seconds()
    {
        using var _ = English();

        var editor = RenderEditor("*/30 * * * * *", parameters => parameters.Add(component => component.Format, LyraCronFormat.WithSeconds));

        Assert.StartsWith("Seconds: 0, 30; Minutes: any value; Hours: any value;", editor.Find(".lyra-cron__description").TextContent);
    }

    [Fact]
    public void The_other_kinds_are_described_in_a_sentence()
    {
        using var _ = English();

        Assert.Equal("Every day at 1:30 AM.", RenderEditor("30 1 * * *").Find(".lyra-cron__description").TextContent);
        Assert.Equal("Every 6 h, at minute 15.", RenderEditor("15 */6 * * *").Find(".lyra-cron__description").TextContent);
        Assert.Equal("Every month, on day 15, at 4:30 AM.", RenderEditor("30 4 15 * *").Find(".lyra-cron__description").TextContent);
    }

    [Fact]
    public void A_schedule_with_no_run_in_the_coming_years_says_so()
    {
        using var _ = English();

        var editor = RenderEditor("0 0 31 2 *");

        Assert.Equal("No run in the coming years.", editor.Find(".lyra-cron__summary .lyra-cron__hint").TextContent);
        Assert.Empty(editor.FindAll(".lyra-cron__next"));
    }

    [Fact]
    public void A_read_only_editor_shows_everything_and_writes_nothing()
    {
        using var _ = English();
        var editor = RenderEditor("30 1 * * 1", parameters => parameters.Add(component => component.ReadOnly, true));

        Number(editor, 0).Change("4");
        Day(editor, "Friday").Click();
        Pick(editor, 0);

        Assert.Equal("30 1 * * 1", _value);
        Assert.Equal(0, _changes);
        Assert.Equal(5, editor.FindAll(".lyra-cron__next li").Count);
        Assert.NotNull(Number(editor, 0).GetAttribute("readonly"));
    }

    [Fact]
    public void A_disabled_editor_disables_every_field()
    {
        using var _ = English();
        var editor = RenderEditor("30 1 * * 1", parameters => parameters.Add(component => component.Disabled, true));

        Assert.All(editor.FindAll("button[role=radio],button[aria-pressed],input"), element => Assert.True(element.HasAttribute("disabled")));
        Assert.Equal("true", editor.Find("div.lyra-cron").GetAttribute("aria-disabled"));
        Day(editor, "Friday").Click();
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void A_read_only_raw_expression_ignores_typing()
    {
        using var _ = English();
        var editor = RenderEditor("*/5 * * * *", parameters => parameters.Add(component => component.ReadOnly, true));

        editor.Find("input.lyra-text-box").Input("*/10 * * * *");

        Assert.Equal("*/5 * * * *", _value);
    }

    [Fact]
    public void The_group_is_named_by_its_label_or_the_default_and_carries_the_id()
    {
        using var _ = English();

        var named = RenderEditor("30 1 * * *", parameters => parameters.Add(component => component.Label, "Reboot schedule").Add(component => component.Id, "reboot"));
        var plain = RenderEditor("30 1 * * *");

        Assert.Equal("Reboot schedule", named.Find("div.lyra-cron").GetAttribute("aria-label"));
        Assert.Equal("reboot", named.Find("div.lyra-cron").Id);
        Assert.Equal("group", plain.Find("div.lyra-cron").GetAttribute("role"));
        Assert.Equal("Schedule", plain.Find("div.lyra-cron").GetAttribute("aria-label"));
        Assert.All(plain.FindAll("input"), input => Assert.False(string.IsNullOrEmpty(input.GetAttribute("aria-label"))));
    }

    [Fact]
    public void Every_field_has_an_accessible_name_and_no_style_attribute()
    {
        using var _ = English();
        var editor = RenderEditor("30 1 * * 1");

        Assert.Equal(["Hours", "Minutes"], editor.FindAll("input[type=number]").Select(input => input.GetAttribute("aria-label")).ToArray());
        Assert.Equal("Type of schedule", editor.Find("[role=radiogroup]").GetAttribute("aria-label"));
        Assert.Empty(editor.FindAll("[style]"));
    }

    [Fact]
    public void The_editor_takes_part_in_the_edit_context_of_a_form()
    {
        using var _ = English();
        var model = new Model { Schedule = "30 1 * * *" };
        var form = Render<EditForm>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.ChildContent, (EditContext _) => (RenderFragment)(builder =>
            {
                builder.OpenComponent<LyraCronEditor>(0);
                builder.AddAttribute(1, "Value", model.Schedule);
                builder.AddAttribute(2, "ValueChanged", EventCallback.Factory.Create<string>(this, changed => model.Schedule = changed));
                builder.AddAttribute(3, "ValueExpression", (Expression<Func<string>>)(() => model.Schedule));
                builder.CloseComponent();
            })));

        form.FindAll("input[type=number]")[0].Change("5");

        Assert.Equal("30 5 * * *", model.Schedule);
    }

    [Fact]
    public void Every_language_has_every_text_of_the_editor()
    {
        var keys = new Regex("Cron[A-Z][A-Za-z]+");
        var uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var culture in new[] { "bg", "cs", "da", "de", "el", "en", "es", "et", "fi", "fr", "ga", "hr", "hu", "it", "lt", "lv", "mt", "nl", "pl", "pt", "ro", "sk", "sl", "sv" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                foreach (var expression in new[] { "30 1 * * 1,5", "30 1 * * *", "0 */6 * * *", "30 4 15 * *", "*/5 8 * * *", "61 * * * *", "* * *" })
                {
                    var text = RenderEditor(expression).Markup;
                    Assert.False(keys.IsMatch(text.Replace("lyra-cron", string.Empty, StringComparison.Ordinal)), $"{culture}: {expression}: {keys.Match(text).Value}");
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }

    private sealed class Model
    {
        public string? Schedule { get; set; }
    }
}
