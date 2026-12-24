using System.Globalization;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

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
    private readonly List<string> _failures = [];
    private readonly Dictionary<string, string> _references = [];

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

    private static void PickGap(IRenderedComponent<LyraCronEditor> editor, string hours) =>
        editor.FindAll("button[role=radio]").Skip(5).Single(option => option.TextContent == hours).Click();

    /// <summary>Types a text over the raw expression as a reader does: one input event per key, each on the field then on screen.</summary>
    private static void TypeKeyByKey<TComponent>(IRenderedComponent<TComponent> host, string text)
        where TComponent : IComponent
    {
        for (var length = 1; length <= text.Length; length++)
        {
            host.Find("input.lyra-text-box").Input(text[..length]);
        }
    }

    private static IDisposable English()
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        return new Restore(culture, uiCulture);
    }

    /// <summary>
    /// The expected text with the space that the en-US culture of this machine writes before AM: a plain space, or a
    /// narrow no-break space (U+202F) with the globalization data of Linux.
    /// </summary>
    private static string AsFormattedHere(string text)
    {
        var time = new TimeOnly(1, 30).ToString("t", CultureInfo.GetCultureInfo("en-US"));
        Assert.Matches(@"^1:30\sAM$", time);
        return text.Replace(" AM", time[4..], StringComparison.Ordinal);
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

        Pick(editor, 0);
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

        Pick(editor, 0);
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
        PickGap(editor, "4");
        Assert.Equal("0 */4 * * *", _value);
        Number(editor, 0).Change("15");
        Assert.Equal("15 */4 * * *", _value);
        PickGap(editor, "1");
        Assert.Equal("15 * * * *", _value);
        // Only the gaps that divide the day: a cron step of 5 or 7 hours is not regular over midnight.
        Assert.Equal(["1", "2", "3", "4", "6", "8", "12"], editor.FindAll("button[role=radio]").Skip(5).Select(option => option.TextContent).ToArray());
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
        Assert.Equal("6", editor.FindAll("button[role=radio][aria-checked=true]")[1].TextContent);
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

        Assert.Equal(AsFormattedHere("Every week: Monday, Friday, at 1:30 AM."), editor.Find(".lyra-cron__description").TextContent);
        Assert.Equal("Time zone: UTC", editor.Find(".lyra-cron__zone").TextContent);
        var runs = editor.FindAll(".lyra-cron__next time");
        Assert.Equal(5, runs.Count);
        Assert.Equal(
            ["2026-01-05T01:30:00+00:00", "2026-01-09T01:30:00+00:00", "2026-01-12T01:30:00+00:00", "2026-01-16T01:30:00+00:00", "2026-01-19T01:30:00+00:00"],
            runs.Select(run => run.GetAttribute("datetime")).ToArray());
        Assert.Equal(AsFormattedHere("Mon 1/5/2026 1:30:00 AM"), runs[0].TextContent);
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
            "Minutes: 0, 20, 40; Hours: 8-18; Days of the month: 1, 2; Months: January, March; Days of the week: Monday-Friday. A day must match both day fields.",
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

        Assert.Equal(AsFormattedHere("Every day at 1:30 AM."), RenderEditor("30 1 * * *").Find(".lyra-cron__description").TextContent);
        Assert.Equal("Every 6 h, at minute 15.", RenderEditor("15 */6 * * *").Find(".lyra-cron__description").TextContent);
        Assert.Equal(AsFormattedHere("Every month, on day 15, at 4:30 AM."), RenderEditor("30 4 15 * *").Find(".lyra-cron__description").TextContent);
    }

    [Fact]
    public void A_gap_that_does_not_divide_the_day_is_described_by_its_hours()
    {
        using var _ = English();

        var editor = RenderEditor("0 */7 * * *");

        Assert.Equal("true", Radio(editor, 4).GetAttribute("aria-checked"));
        Assert.Contains("Hours: 0, 7, 14, 21;", editor.Find(".lyra-cron__description").TextContent);
    }

    [Fact]
    public void Two_restricted_day_fields_are_described_as_both_required()
    {
        using var _ = English();

        var editor = RenderEditor("0 0 13 * 5");

        Assert.EndsWith("Days of the week: Friday. A day must match both day fields.", editor.Find(".lyra-cron__description").TextContent);
        Assert.Equal("2026-02-13T00:00:00+00:00", editor.Find(".lyra-cron__next time").GetAttribute("datetime"));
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Typing_key_by_key_inside_a_form_field_keeps_the_raw_field_and_the_whole_text(bool savesBeforeAssigning)
    {
        using var _ = English();
        var host = Render<FieldHost>(parameters => parameters
            .Add(component => component.Initial, "0 0 3 * * *")
            .Add(component => component.SavesBeforeAssigning, savesBeforeAssigning));
        host.FindAll("button[role=radio]")[4].Click();
        var field = host.FindComponent<LyraTextBox>().Instance;

        TypeKeyByKey(host, "0 30 1 * * 1,5");

        Assert.Same(field, host.FindComponent<LyraTextBox>().Instance);
        Assert.Equal("0 30 1 * * 1,5", host.Find("input.lyra-text-box").GetAttribute("value"));
        host.Instance.FinishSaves();
        host.WaitForAssertion(() => Assert.Equal("0 30 1 * * 1,5", host.Instance.Value));
        Assert.Same(field, host.FindComponent<LyraTextBox>().Instance);
        Assert.Equal("true", host.FindAll("button[role=radio]")[4].GetAttribute("aria-checked"));
        Assert.Equal("0 30 1 * * 1,5", host.Find("input.lyra-text-box").GetAttribute("value"));
    }

    [Fact]
    public void A_host_that_goes_back_to_a_former_value_is_followed()
    {
        using var _ = English();
        var host = Render<FieldHost>(parameters => parameters.Add(component => component.Initial, "0 0 3 * * *"));
        host.FindAll("button[role=radio]")[4].Click();
        TypeKeyByKey(host, "0 30 1 * * 1,5");

        host.InvokeAsync(() => host.Instance.Set("0 30 1 * * 1"));

        Assert.Equal("true", host.FindAll("button[role=radio]")[1].GetAttribute("aria-checked"));
        Assert.Equal("0 30 1 * * 1", host.Find(".lyra-cron__expression code").TextContent);
        host.InvokeAsync(() => host.Instance.Set(null));
        Assert.Equal("No schedule set.", host.Find(".lyra-cron__description").TextContent);
    }

    [Fact]
    public void A_simple_choice_made_after_typing_starts_from_the_text_typed()
    {
        using var _ = English();
        var editor = RenderEditor("30 1 * * 1,2,3");
        Pick(editor, 4);

        editor.Find("input.lyra-text-box").Input("0 5 * * 2");
        Pick(editor, 1);

        Assert.Equal("0 5 * * 2", _value);
        Assert.Equal("true", Day(editor, "Tuesday").GetAttribute("aria-pressed"));
        Assert.Equal("false", Day(editor, "Monday").GetAttribute("aria-pressed"));
        Assert.Equal("5", Number(editor, 0).GetAttribute("value"));
        Pick(editor, 0);
        Assert.Equal("0 5 * * *", _value);
    }

    [Fact]
    public void Midnight_every_day_is_one_pick_away_from_no_schedule()
    {
        using var _ = English();
        var editor = RenderEditor();

        Assert.Empty(editor.FindAll("button[role=radio][aria-checked=true]"));
        Assert.Single(editor.FindAll("button[role=radio][tabindex='0']"));
        Pick(editor, 0);

        Assert.Equal("0 0 * * *", _value);
        Assert.Equal(AsFormattedHere("Every day at 12:00 AM."), editor.Find(".lyra-cron__description").TextContent);
        // Nothing was replaced: the raw expression shows the choice just made.
        Pick(editor, 4);
        Assert.Equal("0 0 * * *", editor.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Equal("0 0 * * *", _value);
    }

    [Theory]
    [InlineData("0 3 1-7 * 0", 4)]
    [InlineData("30 1 * * MON,FRI", 1)]
    [InlineData("0 0-23/6 * * ?", 2)]
    [InlineData("0 0 L * *", 4)]
    [InlineData("61 * * * *", 4)]
    public void Moving_through_the_choices_and_back_puts_the_original_expression_back(string original, int radio)
    {
        using var _ = English();
        var editor = RenderEditor(original);
        Assert.Equal("true", Radio(editor, radio).GetAttribute("aria-checked"));

        // The arrow keys pick each option on their way, then come back round to the first one.
        for (var step = 1; step <= 5; step++)
        {
            Pick(editor, (radio + step) % 5);
            if (step < 5 && (radio + step) % 5 != 4)
            {
                Assert.NotEqual(original, _value);
            }
        }

        Assert.Equal(original, _value);
        Pick(editor, radio == 0 ? 1 : 0);
        Pick(editor, 4);
        Assert.Equal(original, _value);
        Assert.Equal(original, editor.Find("input.lyra-text-box").GetAttribute("value"));
    }

    [Fact]
    public void An_edited_setting_replaces_the_original_expression()
    {
        using var _ = English();
        var editor = RenderEditor("0 3 1-7 * 0");

        Pick(editor, 0);
        Number(editor, 1).Change("20");
        Pick(editor, 4);

        Assert.Equal("20 3 * * *", _value);
        Assert.Equal("20 3 * * *", editor.Find("input.lyra-text-box").GetAttribute("value"));
    }

    [Theory]
    [InlineData("0 0 L * *")]
    [InlineData("0 0 * * 5#2")]
    [InlineData("@daily")]
    public void An_expression_the_editor_does_not_read_is_kept_and_said_to_have_no_preview(string expression)
    {
        using var _ = English();
        var model = new Model { Schedule = expression };
        var submitted = 0;
        var form = RenderForm(model, () => submitted++);

        Assert.Empty(form.FindAll(".lyra-cron__error"));
        Assert.StartsWith("Preview unavailable:", form.Find(".lyra-cron__unread").TextContent);
        Assert.Contains(form.Find(".lyra-cron__unread").Id!, form.Find("input.lyra-text-box").GetAttribute("aria-describedby")!);
        Assert.Null(form.Find("input.lyra-text-box").GetAttribute("aria-invalid"));
        form.Find("form").Submit();
        Assert.Equal(1, submitted);
        Assert.Equal(expression, model.Schedule);
    }

    [Fact]
    public void A_typed_expression_the_editor_does_not_read_is_not_written_and_holds_the_form()
    {
        using var _ = English();
        var model = new Model { Schedule = "*/5 * * * *" };
        var submitted = 0;
        var form = RenderForm(model, () => submitted++);

        form.Find("input.lyra-text-box").Input("0 0 L * *");
        form.Find("form").Submit();

        Assert.Equal("*/5 * * * *", model.Schedule);
        Assert.Empty(form.FindAll(".lyra-cron__error"));
        Assert.StartsWith("Preview unavailable:", form.Find(".lyra-cron__unread").TextContent);
        Assert.Equal(0, submitted);
    }

    [Fact]
    public void A_non_breaking_space_is_never_bound()
    {
        using var _ = English();
        var editor = RenderEditor("*/5 * * * *");

        editor.Find("input.lyra-text-box").Input("0\u00a01 *\u202f* *");

        Assert.Equal("0 1 * * *", _value);
        Assert.NotEmpty(RenderEditor("0\u00a01 * * *").FindAll(".lyra-cron__error"));
    }

    [Fact]
    public void A_form_does_not_submit_the_former_value_in_place_of_a_wrong_text()
    {
        using var _ = English();
        var model = new Model { Schedule = "*/5 * * * *" };
        var submitted = 0;
        var form = RenderForm(model, () => submitted++);
        Assert.Null(form.Find("input.lyra-text-box").GetAttribute("aria-invalid"));

        form.Find("input.lyra-text-box").Input("61 * * * *");
        form.Find("form").Submit();

        Assert.Equal(0, submitted);
        Assert.Equal("true", form.Find("input.lyra-text-box").GetAttribute("aria-invalid"));
        Assert.Equal("true", form.Find("div.lyra-cron").GetAttribute("aria-invalid"));
        Assert.Equal("*/5 * * * *", model.Schedule);

        form.Find("input.lyra-text-box").Input("*/10 * * * *");
        form.Find("form").Submit();

        Assert.Equal(1, submitted);
        Assert.Equal("*/10 * * * *", model.Schedule);
        Assert.Null(form.Find("input.lyra-text-box").GetAttribute("aria-invalid"));
        Assert.Null(form.Find("div.lyra-cron").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void A_simple_choice_releases_the_form_a_wrong_text_held()
    {
        using var _ = English();
        var model = new Model { Schedule = "*/5 * * * *" };
        var submitted = 0;
        var form = RenderForm(model, () => submitted++);
        form.Find("input.lyra-text-box").Input("garbage");

        form.FindAll("button[role=radio]")[0].Click();
        form.Find("form").Submit();

        Assert.Equal(1, submitted);
        Assert.Equal("0 0 * * *", model.Schedule);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void A_wrong_bound_value_holds_the_form_unless_the_editor_is_locked(bool readOnly, int expected)
    {
        using var _ = English();
        var submitted = 0;

        var form = RenderForm(new Model { Schedule = "61 * * * *" }, () => submitted++, readOnly);
        form.Find("form").Submit();

        Assert.Equal(expected, submitted);
    }

    [Fact]
    public void An_editor_removed_with_a_wrong_text_releases_its_form()
    {
        using var _ = English();
        var model = new Model { Schedule = "*/5 * * * *", Shown = true };
        var submitted = 0;
        var form = RenderForm(model, () => submitted++);
        form.Find("input.lyra-text-box").Input("garbage");

        model.Shown = false;
        form.Render();
        form.Find("form").Submit();

        Assert.Empty(form.FindAll("div.lyra-cron"));
        Assert.Equal(1, submitted);
    }

    [Theory]
    [InlineData(HostAnswer.RefusesAtOnce)]
    [InlineData(HostAnswer.ThrowsAtOnce)]
    [InlineData(HostAnswer.RefusesLate)]
    [InlineData(HostAnswer.ThrowsLate)]
    public void A_choice_the_host_does_not_keep_goes_back_to_the_value_of_the_host(HostAnswer answer)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);

        Act(host, () => host.FindAll("button[role=radio]")[1].Click());
        if (answer is HostAnswer.RefusesLate or HostAnswer.ThrowsLate)
        {
            // Still being saved: the choice made is shown.
            Assert.Equal("0 3 * * 1", host.Find(".lyra-cron__expression code").TextContent);
            Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));
        }

        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal("true", host.FindAll("button[role=radio]")[0].GetAttribute("aria-checked"));
        Assert.Equal(AsFormattedHere("Every day at 3:00 AM."), host.Find(".lyra-cron__description").TextContent);
        Assert.Equal("0 3 * * *", host.Instance.Value);
        var throws = answer is HostAnswer.ThrowsAtOnce or HostAnswer.ThrowsLate;
        Assert.Equal(throws ? ["not saved: 0 3 * * 1"] : [], _failures);

        // What is shown is what the form submits, and the next choice starts from it.
        host.Find("form").Submit();
        Assert.Equal(["0 3 * * *"], host.Instance.Submitted);
        host.Instance.Answer = HostAnswer.Keeps;
        host.FindAll("button[role=radio]")[1].Click();
        Assert.Equal("0 3 * * 1", host.Instance.Value);
        Assert.Equal("0 3 * * 1", host.Find(".lyra-cron__expression code").TextContent);
    }

    [Theory]
    [InlineData(HostAnswer.RefusesAtOnce)]
    [InlineData(HostAnswer.ThrowsLate)]
    public void An_edited_setting_the_host_does_not_keep_is_shown_as_the_host_holds_it(HostAnswer answer)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);

        host.FindAll("input[type=number]")[0].Change("5");
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal("3", host.FindAll("input[type=number]")[0].GetAttribute("value"));
        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
    }

    [Theory]
    [InlineData(HostAnswer.RefusesAtOnce)]
    [InlineData(HostAnswer.RefusesLate)]
    [InlineData(HostAnswer.ThrowsLate)]
    public void A_typed_expression_the_host_does_not_keep_is_replaced_in_the_field_that_stays(HostAnswer answer)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);
        host.FindAll("button[role=radio]")[4].Click();
        var field = host.FindComponent<LyraTextBox>().Instance;

        host.Find("input.lyra-text-box").Input("0 4 * * *");
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal("0 3 * * *", host.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Same(field, host.FindComponent<LyraTextBox>().Instance);
        Assert.Equal("true", host.FindAll("button[role=radio]")[4].GetAttribute("aria-checked"));
    }

    [Fact]
    public void A_text_typed_on_after_an_expression_the_host_refuses_is_not_cut_and_holds_the_form()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.ThrowsLate);
        host.FindAll("button[role=radio]")[4].Click();

        host.Find("input.lyra-text-box").Input("0 4 * * 1");
        host.Find("input.lyra-text-box").Input("0 4 * * 1,");
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));
        Assert.Single(_failures);

        Assert.Equal("0 4 * * 1,", host.Find("input.lyra-text-box").GetAttribute("value"));
        host.Find("form").Submit();
        Assert.Empty(host.Instance.Submitted);
        // Leaving the text puts the value of the host back, not the one it refused.
        host.FindAll("button[role=radio]")[0].Click();
        host.FindAll("button[role=radio]")[4].Click();
        Assert.Equal("0 3 * * *", host.Find("input.lyra-text-box").GetAttribute("value"));
    }

    [Theory]
    [InlineData(1, "0 3 * * 1", 0, 1)]
    [InlineData(1, "0 3 * * 1", 1, 0)]
    [InlineData(0, "0 3 1 * *", 0, 1)]
    [InlineData(0, "0 3 1 * *", 1, 0)]
    public void Of_two_saves_in_flight_the_one_kept_is_shown_whichever_fails_and_ends_first(int failing, string kept, int first, int second)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.KeepsLate);
        host.Instance.FailingSave = failing;
        host.FindAll("button[role=radio]")[1].Click();
        host.FindAll("button[role=radio]")[3].Click();
        Assert.Equal("0 3 1 * *", host.Find(".lyra-cron__expression code").TextContent);

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(first)));
        if (first == 0)
        {
            // The last choice is still being saved: it stays shown.
            Assert.Equal("0 3 1 * *", host.Find(".lyra-cron__expression code").TextContent);
        }

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(second)));

        Assert.Equal(kept, host.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal(kept, host.Instance.Value);
        Assert.Single(_failures);
    }

    [Fact]
    public void Both_saves_in_flight_failing_go_back_to_the_first_value()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.ThrowsLate);
        host.FindAll("button[role=radio]")[1].Click();
        host.FindAll("button[role=radio]")[3].Click();

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(1)));

        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal(2, _failures.Count);
    }

    [Theory]
    [InlineData(HostAnswer.NormalisesAtOnce)]
    [InlineData(HostAnswer.NormalisesLate)]
    public void A_value_the_host_normalises_is_shown_as_the_host_wrote_it(HostAnswer answer)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);
        host.FindAll("button[role=radio]")[4].Click();
        var field = host.FindComponent<LyraTextBox>().Instance;

        host.Find("input.lyra-text-box").Input("0 3 * * mon");
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal("0 3 * * MON", host.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Equal("0 3 * * MON", host.Instance.Value);
        Assert.Same(field, host.FindComponent<LyraTextBox>().Instance);
    }

    [Theory]
    [InlineData(HostAnswer.Keeps)]
    [InlineData(HostAnswer.KeepsLate)]
    public void Forced_renders_while_typing_cut_nothing(HostAnswer answer)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);
        host.FindAll("button[role=radio]")[4].Click();
        var field = host.FindComponent<LyraTextBox>().Instance;
        const string Typed = "30 1 * * 1,5";

        for (var length = 1; length <= Typed.Length; length++)
        {
            host.Find("input.lyra-text-box").Input(Typed[..length]);
            host.Render();
            Assert.Equal(Typed[..length], host.Find("input.lyra-text-box").GetAttribute("value"));
            Assert.Same(field, host.FindComponent<LyraTextBox>().Instance);
        }

        for (var save = 0; save < host.Instance.SaveCount; save++)
        {
            var index = save;
            Act(host, () => host.InvokeAsync(() => host.Instance.Finish(index)));
            host.Render();
            Assert.Equal(Typed, host.Find("input.lyra-text-box").GetAttribute("value"));
        }

        Assert.Equal(Typed, host.Instance.Value);
        Assert.Same(field, host.FindComponent<LyraTextBox>().Instance);
        Assert.Equal("true", host.FindAll("button[role=radio]")[4].GetAttribute("aria-checked"));
    }

    [Fact]
    public void A_value_chosen_again_while_the_former_ones_are_saved_is_not_replaced_by_them()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.KeepsLate);
        host.FindAll("button[role=radio]")[4].Click();
        foreach (var text in new[] { "0 4 * * 1", "0 4 * * 1,5", "0 4 * * 1" })
        {
            host.Find("input.lyra-text-box").Input(text);
        }

        for (var save = 0; save < 3; save++)
        {
            var index = save;
            Act(host, () => host.InvokeAsync(() => host.Instance.Finish(index)));
            Assert.Equal("0 4 * * 1", host.Find("input.lyra-text-box").GetAttribute("value"));
        }

        Assert.Equal("0 4 * * 1", host.Instance.Value);
    }

    [Fact]
    public void A_plain_bound_value_follows_every_choice()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);

        foreach (var (radio, expected) in new[] { (1, "0 3 * * 1"), (2, "0 */6 * * *"), (3, "0 3 1 * *"), (0, "0 3 * * *") })
        {
            host.FindAll("button[role=radio]")[radio].Click();
            Assert.Equal(expected, host.Instance.Value);
            Assert.Equal(expected, host.Find(".lyra-cron__expression code").TextContent);
            Assert.Equal("true", host.FindAll("button[role=radio]")[radio].GetAttribute("aria-checked"));
        }

        Assert.Empty(_failures);
    }

    [Fact]
    public void A_form_reset_to_the_same_value_clears_a_wrong_text_and_a_mere_render_keeps_it()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("garbage");

        host.Render();
        Assert.Equal("garbage", host.Find("input.lyra-text-box").GetAttribute("value"));
        host.Find("form").Submit();
        Assert.Empty(host.Instance.Submitted);

        host.InvokeAsync(() => host.Instance.Reset("0 3 * * *"));

        Assert.Empty(host.FindAll(".lyra-cron__error"));
        Assert.DoesNotContain("garbage", host.Markup, StringComparison.Ordinal);
        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
        host.Find("form").Submit();
        Assert.Equal(["0 3 * * *"], host.Instance.Submitted);
    }

    [Fact]
    public void A_new_key_clears_a_wrong_text_and_releases_the_form()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("garbage");

        host.InvokeAsync(() => host.Instance.Recreate());
        host.Find("form").Submit();

        Assert.DoesNotContain("garbage", host.Markup, StringComparison.Ordinal);
        Assert.Equal(["0 3 * * *"], host.Instance.Submitted);
    }

    [Fact]
    public void A_save_that_marks_the_form_unmodified_does_not_cut_the_text_typed_on()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.KeepsLate);
        host.Instance.MarksUnmodified = true;
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 4 * * 1");
        host.Find("input.lyra-text-box").Input("0 4 * * 1,");

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));
        host.Render();

        Assert.Equal("0 4 * * 1", host.Instance.Value);
        Assert.Equal("0 4 * * 1,", host.Find("input.lyra-text-box").GetAttribute("value"));
    }

    [Fact]
    public void A_save_that_ends_after_the_editor_is_removed_changes_nothing()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.ThrowsLate);
        host.FindAll("button[role=radio]")[1].Click();

        host.InvokeAsync(() => host.Instance.Remove());
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Empty(host.FindAll("div.lyra-cron"));
        Assert.Equal("0 3 * * *", host.Instance.Value);
        // As with any other input, nothing is left to hand the failure to.
        Assert.Empty(_failures);
    }

    [Theory]
    [InlineData(HostAnswer.NormalisesLate, "0 4 * * mon", "0 4 * * mon,fri", "0 4 * * MON,FRI")]
    [InlineData(HostAnswer.OptimisticLate, "0 4 * * 1", "0 4 * * 1,5", "0 4 * * 1,5")]
    public void A_text_whose_save_runs_is_kept_when_a_former_save_renders_another_value(HostAnswer answer, string first, string second, string kept)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);
        host.Instance.FailingSave = answer == HostAnswer.OptimisticLate ? 0 : null;
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input(first);
        host.Find("input.lyra-text-box").Input(second);

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));
        Assert.Equal(second, host.Find("input.lyra-text-box").GetAttribute("value"));

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(1)));
        Assert.Equal(kept, host.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Equal(kept, host.Instance.Value);
    }

    [Theory]
    [InlineData(HostAnswer.NormalisesLate, "0 4 * * mon", "0 4 * * mon,", "0 4 * * MON")]
    [InlineData(HostAnswer.OptimisticLate, "0 4 * * 1", "0 4 * * 1,", "0 3 * * *")]
    [InlineData(HostAnswer.KeepsLateWithoutTask, "0 4 * * 1", "0 4 * * 1,", "0 4 * * 1")]
    public void An_unfinished_text_is_kept_when_the_save_before_it_renders_another_value(HostAnswer answer, string first, string unfinished, string held)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);
        host.Instance.FailingSave = answer == HostAnswer.OptimisticLate ? 0 : null;
        host.FindAll("button[role=radio]")[4].Click();
        var field = host.FindComponent<LyraTextBox>().Instance;
        host.Find("input.lyra-text-box").Input(first);
        host.Find("input.lyra-text-box").Input(unfinished);

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal(held, host.Instance.Value);
        Assert.Equal(unfinished, host.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Same(field, host.FindComponent<LyraTextBox>().Instance);
        host.Find("form").Submit();
        Assert.Empty(host.Instance.Submitted);
        // Leaving the text shows what the host holds.
        host.Instance.Answer = HostAnswer.Keeps;
        host.FindAll("button[role=radio]")[0].Click();
        host.FindAll("button[role=radio]")[4].Click();
        Assert.Equal(held, host.Find("input.lyra-text-box").GetAttribute("value"));
    }

    [Theory]
    [InlineData(HostAnswer.RefusesLate, "0 */6 * * *", 2)]
    [InlineData(HostAnswer.ThrowsLate, "0 */6 * * *", 2)]
    [InlineData(HostAnswer.KeepsLate, "0 3 * * 1", 1)]
    public void A_value_from_elsewhere_during_a_save_waits_for_its_end(HostAnswer answer, string kept, int radio)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);
        host.FindAll("button[role=radio]")[1].Click();

        host.InvokeAsync(() => host.Instance.Set("0 */6 * * *"));
        Assert.Equal("0 3 * * 1", host.Find(".lyra-cron__expression code").TextContent);
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal(kept, host.Instance.Value);
        Assert.Equal(kept, host.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal("true", host.FindAll("button[role=radio]")[radio].GetAttribute("aria-checked"));

        // With no save running and nothing being typed, a value from elsewhere is shown at once.
        host.InvokeAsync(() => host.Instance.Set("0 3 5 * *"));
        Assert.Equal("0 3 5 * *", host.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal("true", host.FindAll("button[role=radio]")[3].GetAttribute("aria-checked"));
    }

    [Fact]
    public void A_value_from_elsewhere_does_not_cut_an_unfinished_text_and_a_reset_shows_it()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 4 * *");

        host.InvokeAsync(() => host.Instance.Set("0 */6 * * *"));
        Assert.Equal("0 4 * *", host.Find("input.lyra-text-box").GetAttribute("value"));
        host.Find("form").Submit();
        Assert.Empty(host.Instance.Submitted);

        host.InvokeAsync(() => host.Instance.Reset("0 */6 * * *"));
        Assert.Equal("0 */6 * * *", host.Find(".lyra-cron__expression code").TextContent);
        host.Find("form").Submit();
        Assert.Equal(["0 */6 * * *"], host.Instance.Submitted);
    }

    [Fact]
    public void An_emptied_text_agrees_with_a_host_that_removes_the_schedule()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input(string.Empty);
        Assert.Single(host.FindAll(".lyra-cron__error"));

        host.InvokeAsync(() => host.Instance.Set(null));

        Assert.Empty(host.FindAll(".lyra-cron__error"));
        Assert.Equal("No schedule set.", host.Find(".lyra-cron__description").TextContent);
        host.Find("form").Submit();
        Assert.Equal([null], host.Instance.Submitted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_form_marked_unmodified_during_a_save_keeps_the_unfinished_text_and_can_be_reset_after_it(bool markedByTheSave)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.RefusesLate);
        host.Instance.MarksUnmodified = markedByTheSave;
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 4 * * 1");
        host.Find("input.lyra-text-box").Input("0 4 * * 1,");
        if (!markedByTheSave)
        {
            host.InvokeAsync(() => host.Instance.Reset("0 3 * * *"));
        }

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        // The text is not saved: it stays, and the field says again that it is modified.
        Assert.Equal("0 4 * * 1,", host.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.True(host.Instance.IsModified);
        host.Find("form").Submit();
        Assert.Empty(host.Instance.Submitted);

        host.InvokeAsync(() => host.Instance.Reset("0 3 * * *"));
        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
        Assert.False(host.Instance.IsModified);
        host.Find("form").Submit();
        Assert.Equal(["0 3 * * *"], host.Instance.Submitted);
    }

    [Fact]
    public void A_host_that_fails_when_the_field_is_marked_modified_again_is_heard()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.KeepsLate);
        host.Instance.MarksUnmodified = true;
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 4 * * 1");
        host.Find("input.lyra-text-box").Input("0 4 * * 1,");
        host.Instance.FailsOnFieldChanged();

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal(["not followed"], _failures);
        Assert.Equal("0 4 * * 1,", host.Find("input.lyra-text-box").GetAttribute("value"));
    }

    [Fact]
    public void A_form_marked_unmodified_during_a_save_with_no_unfinished_text_stays_unmodified()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.RefusesLate);
        host.FindAll("button[role=radio]")[1].Click();

        host.InvokeAsync(() => host.Instance.Reset("0 3 * * *"));
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
        Assert.False(host.Instance.IsModified);
    }

    [Fact]
    public void A_locked_editor_with_an_unfinished_text_is_reset_like_another()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("garbage");
        host.InvokeAsync(() => host.Instance.Lock());

        host.InvokeAsync(() => host.Instance.Reset("0 3 * * *"));

        Assert.DoesNotContain("garbage", host.Markup, StringComparison.Ordinal);
        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
    }

    [Fact]
    public void A_save_the_host_does_not_return_passes_for_a_refusal_until_its_value_arrives()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * 1", HostAnswer.KeepsLateWithoutTask);
        host.FindAll("button[role=radio]")[4].Click();

        host.Find("input.lyra-text-box").Input("0 4 * * *");
        Assert.Equal("0 3 * * 1", host.Find("input.lyra-text-box").GetAttribute("value"));

        // The value then comes as one from elsewhere: the simple choice that writes it replaces the raw field.
        host.InvokeAsync(() => host.Instance.Finish(0));
        Assert.Equal("0 4 * * *", host.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal("true", host.FindAll("button[role=radio]")[0].GetAttribute("aria-checked"));
        Assert.Empty(host.FindAll("input.lyra-text-box"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_host_that_does_not_render_after_the_save_is_answered_by_a_failure_or_by_its_next_render(bool fails)
    {
        using var _ = English();
        var save = new TaskCompletionSource();
        var value = "0 3 * * *";
        var editor = Render<LyraCronEditor>(parameters => parameters
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.ValueChanged, new EventCallback<string>(null, (Func<string, Task>)(_ => save.Task))));
        Pick(editor, 1);

        var failure = Record.Exception(() =>
        {
            editor.InvokeAsync(() =>
            {
                if (fails)
                {
                    save.SetException(new InvalidOperationException("not saved"));
                }
                else
                {
                    save.SetResult();
                }
            });
            // Nothing the host passed says that the choice was refused: it stays until the host renders.
            Assert.Equal(fails ? "0 3 * * *" : "0 3 * * 1", editor.Find(".lyra-cron__expression code").TextContent);
            editor.Render(parameters => parameters.Add(component => component.Value, value));
        });

        Assert.Equal(fails ? "not saved" : null, failure?.Message);
        Assert.Equal("0 3 * * *", editor.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal("true", Radio(editor, 0).GetAttribute("aria-checked"));
    }

    [Fact]
    public void A_save_that_ends_after_the_editor_is_removed_with_an_unfinished_text_leaves_the_form_alone()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.RefusesLate);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 4 * * 1");
        host.Find("input.lyra-text-box").Input("0 4 * * 1,");
        host.InvokeAsync(() => host.Instance.Remove());
        host.InvokeAsync(() => host.Instance.Reset("0 3 * * *"));

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.False(host.Instance.IsModified);
        host.Find("form").Submit();
        Assert.Equal(["0 3 * * *"], host.Instance.Submitted);
    }

    [Theory]
    [InlineData(HostAnswer.RefusesLate)]
    [InlineData(HostAnswer.ThrowsLate)]
    [InlineData(HostAnswer.OptimisticLate)]
    public void A_choice_made_after_an_unfinished_text_whose_save_was_not_kept_is_raised_as_shown(HostAnswer answer)
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", answer);
        host.Instance.FailingSave = 0;
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 4 * * 1");
        host.Find("input.lyra-text-box").Input("0 4 * * 1,");
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));
        Assert.Equal("0 3 * * *", host.Instance.Value);

        host.Instance.Answer = HostAnswer.Keeps;
        host.Instance.FailingSave = null;
        host.FindAll("button[role=radio]")[1].Click();

        Assert.Equal("0 3 * * 1", host.Instance.Value);
        Assert.Null(Contradiction(host, null));
        Assert.Equal(AsFormattedHere("Every week: Monday, at 3:00 AM."), host.Find(".lyra-cron__description").TextContent);
        Assert.Equal(["0 3 * * 1"], host.Instance.Submitted);
    }

    [Fact]
    public void A_choice_made_after_an_unfinished_text_starts_from_the_value_the_host_passed_meanwhile()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 3 * *");
        host.InvokeAsync(() => host.Instance.Set("0 3 5 * *"));

        host.FindAll("button[role=radio]")[0].Click();

        Assert.Equal("0 3 * * *", host.Instance.Value);
        Assert.Null(Contradiction(host, null));
        Assert.Equal(["0 3 * * *"], host.Instance.Submitted);
        // The value of the host is the original expression: its own choice puts it back.
        host.FindAll("button[role=radio]")[3].Click();
        Assert.Equal("0 3 5 * *", host.Instance.Value);
    }

    [Fact]
    public void A_locked_editor_shows_the_value_of_the_host_in_place_of_an_unfinished_text()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.Keeps);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("garbage");

        host.InvokeAsync(() => host.Instance.Lock());

        Assert.Equal("0 3 * * *", host.Find(".lyra-cron__expression code").TextContent);
        Assert.Empty(host.FindAll(".lyra-cron__error"));
        Assert.Null(Contradiction(host, null));
        host.InvokeAsync(() => host.Instance.Set("0 3 5 * *"));
        Assert.Null(Contradiction(host, null));
        // Unlocked, it goes on from that value.
        host.InvokeAsync(() => host.Instance.Lock(false));
        Assert.Null(Contradiction(host, null));
        Assert.Equal(["0 3 * * *", "0 3 5 * *", "0 3 5 * *"], host.Instance.Submitted);
    }

    [Fact]
    public void An_editor_locked_during_a_save_shows_what_is_saved_then_the_value_of_the_host()
    {
        using var _ = English();
        var host = RenderSavingHost("0 3 * * *", HostAnswer.RefusesLate);
        host.FindAll("button[role=radio]")[4].Click();
        host.Find("input.lyra-text-box").Input("0 4 * * 1");
        host.Find("input.lyra-text-box").Input("0 4 * * 1,");

        host.InvokeAsync(() => host.Instance.Lock());
        Assert.Equal("0 4 * * 1", host.Find("input.lyra-text-box").GetAttribute("value"));

        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));
        Assert.Equal("0 3 * * *", host.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Null(Contradiction(host, null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_format_changed_during_a_save_shows_the_latest_value_of_the_host_at_once(bool unfinished)
    {
        using var _ = English();
        var save = new TaskCompletionSource();
        var value = "0 3 * * *";
        var editor = Render<LyraCronEditor>(parameters => parameters
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.ValueChanged, new EventCallback<string>(null, (Func<string, Task>)(_ => save.Task))));
        Pick(editor, 4);
        editor.Find("input.lyra-text-box").Input("0 4 * * 1");
        if (unfinished)
        {
            editor.Find("input.lyra-text-box").Input("0 4 * * 1,");
        }

        editor.Render(parameters => parameters
            .Add(component => component.Format, LyraCronFormat.WithSeconds)
            .Add(component => component.Value, "0 0 5 * * *"));
        Assert.Equal("0 0 5 * * *", editor.Find("input.lyra-text-box").GetAttribute("value"));
        Assert.Empty(editor.FindAll(".lyra-cron__error"));

        editor.InvokeAsync(() => save.SetResult());
        Assert.Equal("0 0 5 * * *", editor.Find("input.lyra-text-box").GetAttribute("value"));
        Pick(editor, 1);
        Assert.Equal("0 0 5 * * 1", editor.Find(".lyra-cron__expression code").TextContent);
    }

    [Fact]
    public void An_entry_brought_back_to_the_number_held_does_not_rewrite_the_original_expression()
    {
        using var _ = English();
        var editor = RenderEditor("30 23 * * MON,FRI");

        Number(editor, 0).Change("99");

        Assert.Equal("23", Number(editor, 0).GetAttribute("value"));
        Assert.Equal("30 23 * * MON,FRI", editor.Find(".lyra-cron__expression code").TextContent);
        Assert.Equal(0, _changes);
    }

    /// <summary>
    /// Random scenarios, the same ones at each run: choices, edits, texts, saves that end in any order, values from
    /// elsewhere, resets and locks, for every answer of the host. Each time no save runs, everything shown agrees with
    /// the value of the host.
    /// </summary>
    [Fact]
    public void Whatever_happens_what_is_shown_is_what_the_host_holds()
    {
        using var _ = English();
        var answers = Enum.GetValues<HostAnswer>();
        for (var seed = 0; seed < 90; seed++)
        {
            Play(StartScenario(seed, answers[seed % answers.Length]));
        }
    }

    private static readonly string[] CompleteTexts = ["0 4 * * 1", "0 4 * * mon,fri", "0 3 5 * *", "*/5 8 * * *", "0 */6 * * *", "0 5 * * * "];
    private static readonly string[] UnfinishedTexts = ["0 4 * *", "0 4 * * 1,", "garbage", ""];
    private static readonly string?[] ValuesFromElsewhere = ["0 4 * * 1", "30 1 * * MON,FRI", "0 3 5 * *", "*/5 8 * * *", "0 0-23/6 * * ?", "0 0 L * *", null];

    private Scenario StartScenario(int seed, HostAnswer answer)
    {
        var random = new Random(seed);
        var host = RenderSavingHost("0 3 * * *", answer);
        host.Instance.FailingSave = random.Next(2) == 0 ? random.Next(3) : null;
        return new Scenario(seed, answer, random, host);
    }

    private void Play(Scenario scenario)
    {
        var host = scenario.Host;
        for (var step = 0; step < 16; step++)
        {
            var saves = host.Instance.SaveCount;
            var saving = scenario.Pending.Count > 0 && scenario.Answer != HostAnswer.KeepsLateWithoutTask;
            var raw = host.FindAll("input.lyra-text-box").Count > 0;
            PlayStep(scenario, step, NextAction(scenario, step), saving, raw);

            scenario.Pending.AddRange(Enumerable.Range(saves, host.Instance.SaveCount - saves));
            if (scenario.Pending.Count == 0 || scenario.Answer == HostAnswer.KeepsLateWithoutTask)
            {
                var contradiction = Contradiction(host, scenario.Typed);
                Assert.True(contradiction is null, $"{contradiction}: {string.Join("; ", scenario.Log)}");
                scenario.Typed = scenario.Typed == (host.Instance.Value ?? string.Empty) ? null : scenario.Typed;
            }
        }
    }

    // Half of the scenarios start in the raw field, an unfinished text is most often followed by something else than
    // typing, a lock is short, and the last steps end the saves left.
    private static int NextAction(Scenario scenario, int step) =>
        step == 0 && scenario.Seed % 2 == 0 ? 5
        : step >= 13 ? 7
        : scenario.Locked && scenario.Random.Next(2) == 0 ? 10
        : scenario.Typed is not null ? scenario.Random.Next(3, 12)
        : scenario.Random.Next(12);

    private void PlayStep(Scenario scenario, int step, int action, bool saving, bool raw)
    {
        switch (action)
        {
            case 7:
                EndOneSave(scenario);
                break;
            case 8 or 9:
                GiveFromElsewhere(scenario);
                break;
            case 10:
                ToggleLock(scenario);
                break;
            case 11:
                Reset(scenario, saving);
                break;
            default:
                if (!scenario.Locked)
                {
                    ActAsReader(scenario, step, action, raw);
                }

                break;
        }
    }

    private void EndOneSave(Scenario scenario)
    {
        if (scenario.Pending.Count == 0)
        {
            return;
        }

        var save = scenario.Pending[scenario.Random.Next(scenario.Pending.Count)];
        scenario.Pending.Remove(save);
        scenario.Log.Add("end " + save);
        Act(scenario.Host, () => scenario.Host.InvokeAsync(() => scenario.Host.Instance.Finish(save)));
    }

    private static void GiveFromElsewhere(Scenario scenario)
    {
        var value = ValuesFromElsewhere[scenario.Random.Next(ValuesFromElsewhere.Length)];
        scenario.Log.Add($"host '{value}'");
        scenario.Host.InvokeAsync(() => scenario.Host.Instance.Set(value));
    }

    private static void ToggleLock(Scenario scenario)
    {
        scenario.Locked = !scenario.Locked;
        scenario.Log.Add("locked " + scenario.Locked);
        scenario.Host.InvokeAsync(() => scenario.Host.Instance.Lock(scenario.Locked));
        scenario.Typed = null;
    }

    private static void Reset(Scenario scenario, bool saving)
    {
        scenario.Log.Add("reset");
        scenario.Host.InvokeAsync(() => scenario.Host.Instance.Reset(scenario.Host.Instance.Value));
        scenario.Typed = saving ? scenario.Typed : null;
    }

    // Unlocked: a choice among the five, a text typed in the raw field, or one of the settings shown.
    private void ActAsReader(Scenario scenario, int step, int action, bool raw)
    {
        if (action is 5 or 6)
        {
            Choose(scenario, step);
        }
        else if (raw)
        {
            TypeText(scenario);
        }
        else
        {
            EditSetting(scenario.Host, scenario.Random, scenario.Log);
        }
    }

    private void Choose(Scenario scenario, int step)
    {
        var radio = step == 0 ? 4 : scenario.Random.Next(5);
        scenario.Log.Add("choose " + radio);
        Act(scenario.Host, () => scenario.Host.FindAll("button[role=radio]")[radio].Click());
        scenario.Typed = radio == 4 ? scenario.Typed : null;
    }

    private void TypeText(Scenario scenario)
    {
        var finished = scenario.Random.Next(2) == 0;
        var text = finished
            ? CompleteTexts[scenario.Random.Next(CompleteTexts.Length)]
            : UnfinishedTexts[scenario.Random.Next(UnfinishedTexts.Length)];
        scenario.Log.Add($"type '{text}'");
        Act(scenario.Host, () => scenario.Host.Find("input.lyra-text-box").Input(text));
        scenario.Typed = finished ? null : text;
    }

    /// <summary>Changes one of the settings shown: a number, one in range or not, a weekday or a gap in hours.</summary>
    private void EditSetting(IRenderedComponent<SavingHost> host, Random random, List<string> log)
    {
        var settings = host.FindAll("input[type=number], button[aria-pressed], .lyra-cron__fields button[role=radio]");
        if (settings.Count == 0)
        {
            return;
        }

        var setting = settings[random.Next(settings.Count)];
        var number = random.Next(-1, 62).ToString(CultureInfo.InvariantCulture);
        log.Add($"edit {setting.GetAttribute("aria-label") ?? setting.TextContent} {number}");
        Act(host, () =>
        {
            if (setting.GetAttribute("type") == "number")
            {
                setting.Change(number);
            }
            else
            {
                setting.Click();
            }
        });
    }

    /// <summary>
    /// What differs between the parts of the editor and the value of its host, null when they all agree: the choice, the
    /// settings, the expression, the meaning, the next runs and what the form submits. A text that is not an expression
    /// (<paramref name="unfinished"/>) is shown alone and holds the form.
    /// </summary>
    private string? Contradiction(IRenderedComponent<SavingHost> host, string? unfinished)
    {
        var value = host.Instance.Value ?? string.Empty;
        var choice = host.FindAll("button[role=radio]").Take(5).ToList().FindIndex(option => option.GetAttribute("aria-checked") == "true");
        var text = host.FindAll("input.lyra-text-box").SingleOrDefault()?.GetAttribute("value");
        var summary = Summary(host);
        var shown = $"value '{value}', choice {choice}, text '{text}', {summary}";
        var submitted = host.Instance.Submitted.Count;
        host.Find("form").Submit();
        if (unfinished is not null && unfinished != value)
        {
            var whole = choice == 4 && text == unfinished;
            return OfAnUnfinishedText(unfinished, whole, summary, host.Instance.Submitted.Count == submitted, shown);
        }

        if (host.Instance.Submitted.Count != submitted + 1)
        {
            return "the form is held: " + shown;
        }

        if ((text is null) == (choice == 4))
        {
            return "the choice is not the one of the fields: " + shown;
        }

        // A new editor of the same value is the reference: it has no history.
        if (!_references.TryGetValue(value, out var reference))
        {
            _references[value] = reference = Summary(RenderEditor(host.Instance.Value));
        }

        var expected = choice is >= 0 and < 4 ? $"expression {value}, " : "expression , ";
        if (summary != expected + reference[reference.IndexOf("meaning", StringComparison.Ordinal)..])
        {
            return "the summary is not the one of the value: " + shown;
        }

        return OfTheChoice(host, choice, text, value, shown);
    }

    // A text that is no expression stays whole in the raw field, means nothing and holds the form.
    private static string? OfAnUnfinishedText(string unfinished, bool whole, string summary, bool held, string shown) =>
        !whole ? $"the text '{unfinished}' is cut: {shown}"
        : summary != "expression , meaning , runs " ? "a text that is no expression has a meaning: " + shown
        : !held ? "the form is not held: " + shown
        : null;

    // What the choice shows is the value: the raw text, nothing when no choice is made, or what the settings write.
    private static string? OfTheChoice(IRenderedComponent<SavingHost> host, int choice, string? text, string value, string shown) =>
        choice switch
        {
            4 => text!.Trim() == value ? null : "the text is not the value: " + shown,
            < 0 => value.Length == 0 ? null : "no choice is shown: " + shown,
            _ => SameSchedule(SettingsShown(host, choice), value) ? null : $"the settings write '{SettingsShown(host, choice)}': {shown}"
        };

    private static string Summary<TComponent>(IRenderedComponent<TComponent> host)
        where TComponent : IComponent =>
        $"expression {host.FindAll(".lyra-cron__expression code").SingleOrDefault()?.TextContent}, "
        + $"meaning {host.FindAll(".lyra-cron__description").SingleOrDefault()?.TextContent}, "
        + $"runs {string.Join(' ', host.FindAll(".lyra-cron__next time").Select(run => run.GetAttribute("datetime")))}";

    /// <summary>The expression that the fields on screen describe, written from the markup alone.</summary>
    private static string SettingsShown(IRenderedComponent<SavingHost> host, int choice)
    {
        var numbers = host.FindAll("input[type=number]").Select(field => field.GetAttribute("value")).ToArray();
        var days = host.FindAll("button[aria-pressed]").Select((day, index) => (Index: index, On: day.GetAttribute("aria-pressed") == "true"));
        return choice switch
        {
            0 => $"{numbers[1]} {numbers[0]} * * *",
            1 => $"{numbers[1]} {numbers[0]} * * {string.Join(',', days.Where(day => day.On).Select(day => day.Index))}",
            2 => $"{numbers[0]} */{host.Find(".lyra-cron__fields button[role=radio][aria-checked=true]").TextContent} * * *",
            _ => $"{numbers[2]} {numbers[1]} {numbers[0]} * *"
        };
    }

    private static bool SameSchedule(string first, string second) =>
        CronSchedule.TryParse(first, false, out var one, out _)
        && CronSchedule.TryParse(second, false, out var other, out _)
        && Enum.GetValues<CronField>().All(field => one!.Values(field).SequenceEqual(other!.Values(field)));

    private IRenderedComponent<SavingHost> RenderSavingHost(string? initial, HostAnswer answer)
    {
        var host = Render<SavingHost>(parameters => parameters.Add(component => component.Initial, initial));
        host.Instance.Answer = answer;
        return host;
    }

    /// <summary>Does something that can make the host fail, and keeps what then reaches the renderer in <see cref="_failures"/>.</summary>
    private void Act(IRenderedComponent<SavingHost> host, Action action)
    {
        // bUnit throws what reached the renderer from the action itself or from the next render.
        foreach (var step in new[] { action, () => host.Render() })
        {
            if (Record.Exception(step) is { } failure)
            {
                _failures.Add(failure.Message);
            }
        }
    }

    [Theory]
    [InlineData(HostAnswer.ThrowsAtOnce)]
    [InlineData(HostAnswer.ThrowsLate)]
    public void A_failure_of_the_host_reaches_its_error_boundary(HostAnswer answer)
    {
        using var _ = English();
        var caught = new List<string>();
        var host = Render<SavingHost>(parameters => parameters
            .Add(component => component.Initial, "0 3 * * *")
            .Add(component => component.Caught, error => caught.Add(error.Message)));
        host.Instance.Answer = answer;

        Act(host, () => host.FindAll("button[role=radio]")[1].Click());
        Act(host, () => host.InvokeAsync(() => host.Instance.Finish(0)));

        Assert.Equal(["not saved: 0 3 * * 1"], caught);
        Assert.Empty(_failures);
        Assert.Equal("Host failed.", host.Find("p.failed").TextContent);
    }

    private IRenderedComponent<EditForm> RenderForm(Model model, Action submitted, bool readOnly = false) =>
        Render<EditForm>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.OnValidSubmit, EventCallback.Factory.Create<EditContext>(this, _ => submitted()))
            .Add(component => component.ChildContent, (EditContext _) => (RenderFragment)(builder =>
            {
                if (!model.Shown)
                {
                    return;
                }

                builder.OpenComponent<LyraCronEditor>(0);
                builder.AddAttribute(1, "Value", model.Schedule);
                builder.AddAttribute(2, "ValueChanged", EventCallback.Factory.Create<string>(this, changed => model.Schedule = changed));
                builder.AddAttribute(3, "ValueExpression", (Expression<Func<string>>)(() => model.Schedule!));
                builder.AddAttribute(4, "ReadOnly", readOnly);
                builder.CloseComponent();
            })));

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
                foreach (var expression in new[] { "30 1 * * 1,5", "30 1 * * *", "0 */6 * * *", "30 4 15 * *", "*/5 8 * * *", "61 * * * *", "* * *", "0 0 L * *", "0 0 13 * 5" })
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

    /// <summary>One random scenario: its host, what was done to it, the saves still running and the text left unfinished.</summary>
    private sealed class Scenario(int seed, HostAnswer answer, Random random, IRenderedComponent<SavingHost> host)
    {
        public int Seed => seed;

        public HostAnswer Answer => answer;

        public Random Random => random;

        public IRenderedComponent<SavingHost> Host => host;

        public List<string> Log { get; } = [$"seed {seed}, {answer}, save {host.Instance.FailingSave} fails"];

        public List<int> Pending { get; } = [];

        public bool Locked { get; set; }

        public string? Typed { get; set; }
    }

    private sealed class Model
    {
        public string? Schedule { get; set; }

        public bool Shown { get; set; } = true;
    }

    /// <summary>
    /// A page with the editor in a form field that names it: the label of the field is a cascade that renders the editor
    /// again before the page passes the new value. It can also await a save before it assigns the value, as many hosts do.
    /// </summary>
    private sealed class FieldHost : ComponentBase
    {
        private readonly Queue<TaskCompletionSource> _saves = new();

        [Parameter]
        public string? Initial { get; set; }

        [Parameter]
        public bool SavesBeforeAssigning { get; set; }

        public string? Value { get; private set; }

        public void Set(string? value)
        {
            Value = value;
            StateHasChanged();
        }

        public void FinishSaves()
        {
            while (_saves.TryDequeue(out var save))
            {
                save.SetResult();
            }
        }

        protected override void OnInitialized() => Value = Initial;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<LyraFormField>(0);
            builder.AddAttribute(1, "For", "schedule");
            builder.AddAttribute(2, "Label", "Schedule");
            builder.AddAttribute(3, "ChildContent", (RenderFragment)(content =>
            {
                content.OpenComponent<LyraCronEditor>(0);
                content.AddAttribute(1, "Id", "schedule");
                content.AddAttribute(2, "Format", LyraCronFormat.WithSeconds);
                content.AddAttribute(3, "Value", Value);
                content.AddAttribute(4, "ValueChanged", EventCallback.Factory.Create<string>(this, Assign));
                content.AddAttribute(5, "ValueExpression", (Expression<Func<string>>)(() => Value!));
                content.CloseComponent();
            }));
            builder.CloseComponent();
        }

        private async Task Assign(string value)
        {
            if (SavesBeforeAssigning)
            {
                var save = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _saves.Enqueue(save);
                await save.Task;
            }

            Value = value;
        }
    }

    /// <summary>What a <see cref="SavingHost"/> does with the value it is handed, at once or when the test ends the save.</summary>
    public enum HostAnswer
    {
        Keeps,
        KeepsLate,
        RefusesAtOnce,
        RefusesLate,
        ThrowsAtOnce,
        ThrowsLate,
        NormalisesAtOnce,
        NormalisesLate,

        /// <summary>Assigns at once, saves, and puts the last saved value back when the save fails.</summary>
        OptimisticLate,

        /// <summary>Saves then assigns, like <see cref="KeepsLate"/>, without returning its task.</summary>
        KeepsLateWithoutTask
    }

    /// <summary>
    /// A page with the editor in a form and a form field: the host keeps, refuses, normalises or fails to save each
    /// value, at once or late.
    /// </summary>
    private sealed class SavingHost : ComponentBase
    {
        private readonly List<TaskCompletionSource> _saves = [];
        private EditContext _form = default!;
        private int _key;
        private bool _removed;
        private bool _locked;
        private string? _saved;

        [Parameter]
        public string? Initial { get; set; }

        /// <summary>Given, the editor is inside an error boundary that hands it what it catches.</summary>
        [Parameter]
        public Action<Exception>? Caught { get; set; }

        public HostAnswer Answer { get; set; }

        public string? Value { get; private set; }

        /// <summary>The index of the one late save that fails whatever the answer; none when null.</summary>
        public int? FailingSave { get; set; }

        public bool MarksUnmodified { get; set; }

        public int SaveCount => _saves.Count;

        public bool IsModified => _form.IsModified();

        public List<string?> Submitted { get; } = [];

        /// <summary>Ends a save; nothing when the host answers at once.</summary>
        public void Finish(int save)
        {
            if (save < _saves.Count)
            {
                _saves[save].SetResult();
            }
        }

        /// <summary>Takes a value from elsewhere than the editor.</summary>
        public void Set(string? value)
        {
            Value = value;
            StateHasChanged();
        }

        public void FailsOnFieldChanged() =>
            _form.OnFieldChanged += (_, _) => throw new InvalidOperationException("not followed");

        public void Lock(bool locked = true)
        {
            _locked = locked;
            StateHasChanged();
        }

        public void Reset(string? value)
        {
            Value = value;
            _form.MarkAsUnmodified();
            StateHasChanged();
        }

        public void Recreate()
        {
            _key++;
            StateHasChanged();
        }

        public void Remove()
        {
            _removed = true;
            StateHasChanged();
        }

        protected override void OnInitialized()
        {
            Value = Initial;
            _saved = Initial;
            _form = new EditContext(this);
        }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<EditForm>(0);
            builder.AddAttribute(1, "EditContext", _form);
            builder.AddAttribute(2, "OnValidSubmit", EventCallback.Factory.Create<EditContext>(this, _ => Submitted.Add(Value)));
            builder.AddAttribute(3, "ChildContent", (RenderFragment<EditContext>)(_ => RenderField));
            builder.CloseComponent();
        }

        private void RenderField(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            if (_removed)
            {
                return;
            }

            if (Caught is null)
            {
                RenderEditorField(builder);
                return;
            }

            builder.OpenComponent<RecordingBoundary>(0);
            builder.AddAttribute(1, "Caught", Caught);
            builder.AddAttribute(2, "ChildContent", (RenderFragment)RenderEditorField);
            builder.CloseComponent();
        }

        private void RenderEditorField(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<LyraFormField>(10);
            builder.AddAttribute(11, "For", "schedule");
            builder.AddAttribute(12, "Label", "Schedule");
            builder.AddAttribute(13, "ChildContent", (RenderFragment)(content =>
            {
                content.OpenComponent<LyraCronEditor>(0);
                content.SetKey(_key);
                content.AddAttribute(1, "Id", "schedule");
                content.AddAttribute(2, "Value", Value);
                content.AddAttribute(3, "ValueChanged", EventCallback.Factory.Create<string>(this, Save));
                content.AddAttribute(4, "ValueExpression", (Expression<Func<string>>)(() => Value!));
                content.AddAttribute(5, "Disabled", _locked);
                content.CloseComponent();
            }));
            builder.CloseComponent();
        }

        private Task Save(string value)
        {
            if (Answer == HostAnswer.ThrowsAtOnce)
            {
                throw new InvalidOperationException("not saved: " + value);
            }

            var save = SaveAsync(value);
            if (Answer != HostAnswer.KeepsLateWithoutTask)
            {
                return save;
            }

            _ = RenderAfterAsync(save);
            return Task.CompletedTask;
        }

        private async Task RenderAfterAsync(Task save)
        {
            await save;
            StateHasChanged();
        }

        private async Task SaveAsync(string value)
        {
            var index = _saves.Count;
            if (Answer == HostAnswer.OptimisticLate)
            {
                Value = value;
            }

            if (Answer is HostAnswer.KeepsLate or HostAnswer.RefusesLate or HostAnswer.ThrowsLate or HostAnswer.NormalisesLate
                or HostAnswer.OptimisticLate or HostAnswer.KeepsLateWithoutTask)
            {
                var save = new TaskCompletionSource();
                _saves.Add(save);
                await save.Task;
            }

            if (Answer == HostAnswer.OptimisticLate && FailingSave == index)
            {
                Value = _saved;
                return;
            }

            if (Answer == HostAnswer.ThrowsLate || FailingSave == index)
            {
                throw new InvalidOperationException("not saved: " + value);
            }

            if (Answer is not (HostAnswer.RefusesAtOnce or HostAnswer.RefusesLate))
            {
                Value = Answer is HostAnswer.NormalisesAtOnce or HostAnswer.NormalisesLate ? value.ToUpperInvariant() : value;
                _saved = Value;
            }

            if (MarksUnmodified)
            {
                _form.MarkAsUnmodified();
            }
        }
    }

    /// <summary>An error boundary that hands what it catches to the test.</summary>
    private sealed class RecordingBoundary : ErrorBoundaryBase
    {
        [Parameter]
        public Action<Exception> Caught { get; set; } = default!;

        protected override Task OnErrorAsync(Exception exception)
        {
            Caught(exception);
            return Task.CompletedTask;
        }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            if (CurrentException is null)
            {
                builder.AddContent(0, ChildContent);
                return;
            }

            builder.AddMarkupContent(1, "<p class=\"failed\">Host failed.</p>");
        }
    }
}
