using System.Globalization;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The cron reader and its next occurrences: the syntax it accepts, what it refuses and why, and the instants it
/// gives, in UTC and across the daylight saving changes of Europe/Paris.
/// </summary>
public sealed class CronScheduleTests
{
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    private static CronSchedule Parse(string text, bool withSeconds = false)
    {
        Assert.True(CronSchedule.TryParse(text, withSeconds, out var schedule, out var error), $"{text}: {error}");
        return schedule!;
    }

    private static string[] Next(string text, DateTimeOffset after, TimeZoneInfo zone, int count, bool withSeconds = false) =>
        Parse(text, withSeconds).Occurrences(after, zone).Take(count)
            .Select(instant => instant.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture)).ToArray();

    [Theory]
    [InlineData("", "Empty", false)]
    [InlineData("   ", "Empty", false)]
    [InlineData("* * * *", "FieldCount", false)]
    [InlineData("* * * * * *", "FieldCount", false)]
    [InlineData("* * * * *", "FieldCount", true)]
    public void A_text_that_is_not_an_expression_of_the_format_is_refused_with_its_reason(string text, string kind, bool withSeconds)
    {
        Assert.False(CronSchedule.TryParse(text, withSeconds, out var schedule, out var error));

        Assert.Null(schedule);
        Assert.Equal(Enum.Parse<CronErrorKind>(kind), error.Kind);
    }

    [Theory]
    [InlineData("60 * * * *", "Minute")]
    [InlineData("* 24 * * *", "Hour")]
    [InlineData("* * 0 * *", "DayOfMonth")]
    [InlineData("* * 32 * *", "DayOfMonth")]
    [InlineData("* * * 13 *", "Month")]
    [InlineData("* * * * 8", "DayOfWeek")]
    [InlineData("*/0 * * * *", "Minute")]
    [InlineData("1/ * * * *", "Minute")]
    [InlineData("1,,2 * * * *", "Minute")]
    [InlineData("a * * * *", "Minute")]
    [InlineData("1-2-3 * * * *", "Minute")]
    [InlineData("1/2/3 * * * *", "Minute")]
    [InlineData("*,5 * * * *", "Minute")]
    [InlineData("5,* * * * *", "Minute")]
    [InlineData("0 0 *,1 * 1", "DayOfMonth")]
    [InlineData("0 0 1 * ?,1", "DayOfWeek")]
    [InlineData("*-5 * * * *", "Minute")]
    [InlineData("* * L-31 * *", "DayOfMonth")]
    [InlineData("* * 32W * *", "DayOfMonth")]
    [InlineData("* * L,3 * *", "DayOfMonth")]
    [InlineData("* * * * L", "DayOfWeek")]
    [InlineData("* * * * 5#6", "DayOfWeek")]
    [InlineData("* * * * 9#2", "DayOfWeek")]
    [InlineData("* * * L *", "Month")]
    [InlineData("H * * * *", "Minute")]
    [InlineData("0 24 L * *", "Hour")]
    [InlineData("*/? * * * *", "Minute")]
    [InlineData("123 * * * *", "Minute")]
    public void A_value_out_of_range_or_badly_written_names_its_field(string text, string field)
    {
        Assert.False(CronSchedule.TryParse(text, false, out _, out var error));

        Assert.Equal(CronErrorKind.Field, error.Kind);
        Assert.Equal(Enum.Parse<CronField>(field), error.Field);
    }

    [Fact]
    public void The_fault_of_a_six_field_expression_names_the_right_field()
    {
        Assert.False(CronSchedule.TryParse("0 0 0 * 13 *", true, out _, out var error));

        Assert.Equal(CronField.Month, error.Field);
    }

    [Fact]
    public void Names_ranges_lists_steps_and_sunday_as_seven_are_read()
    {
        var schedule = Parse("0,30 8-10 1,15 jan,MAR-may/2 mon-wed,7");

        Assert.Equal([0, 30], schedule.Values(CronField.Minute));
        Assert.Equal([8, 9, 10], schedule.Values(CronField.Hour));
        Assert.Equal([1, 15], schedule.Values(CronField.DayOfMonth));
        Assert.Equal([1, 3, 5], schedule.Values(CronField.Month));
        Assert.Equal([0, 1, 2, 3], schedule.Values(CronField.DayOfWeek));
        Assert.Equal([0], schedule.Values(CronField.Second));
    }

    [Fact]
    public void A_question_mark_stands_for_a_star_in_the_day_fields()
    {
        var schedule = Parse("0 0 ? * ?");

        Assert.True(schedule.IsFull(CronField.DayOfMonth));
        Assert.True(schedule.IsFull(CronField.DayOfWeek));
    }

    [Fact]
    public void A_single_value_with_a_step_runs_to_the_end_of_the_field()
    {
        Assert.Equal([5, 15, 25, 35, 45, 55], Parse("5/10 * * * *").Values(CronField.Minute));
    }

    [Fact]
    public void Six_fields_start_with_the_seconds_and_five_fields_fire_on_second_zero()
    {
        var after = new DateTimeOffset(2026, 1, 4, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(
            ["2026-01-05 01:30:00 +00:00", "2026-01-09 01:30:00 +00:00", "2026-01-12 01:30:00 +00:00"],
            Next("0 30 1 * * 1,5", after, TimeZoneInfo.Utc, 3, withSeconds: true));
        Assert.Equal(
            ["2026-01-05 01:30:15 +00:00", "2026-01-05 01:30:45 +00:00", "2026-01-09 01:30:15 +00:00"],
            Next("15,45 30 1 * * 1,5", after, TimeZoneInfo.Utc, 3, withSeconds: true));
        Assert.Equal(["2026-01-05 01:30:00 +00:00"], Next("30 1 * * 1", after, TimeZoneInfo.Utc, 1));
    }

    [Fact]
    public void An_occurrence_is_strictly_after_the_instant_given()
    {
        var at = new DateTimeOffset(2026, 1, 5, 1, 30, 0, TimeSpan.Zero);

        Assert.Equal(["2026-01-05 01:31:00 +00:00", "2026-01-05 01:32:00 +00:00"], Next("* * * * *", at, TimeZoneInfo.Utc, 2));
        Assert.Equal(["2026-01-05 01:30:01 +00:00"], Next("* * * * * *", at, TimeZoneInfo.Utc, 1, withSeconds: true));
    }

    [Fact]
    public void An_occurrence_in_the_hour_already_started_is_found_after_the_given_minute()
    {
        var after = new DateTimeOffset(2026, 1, 5, 10, 20, 30, TimeSpan.Zero);

        Assert.Equal(["2026-01-05 10:30:00 +00:00", "2026-01-05 11:30:00 +00:00"], Next("30 * * * *", after, TimeZoneInfo.Utc, 2));
    }

    [Theory]
    [InlineData("0 0 L * *", false)]
    [InlineData("0 0 l-3 * *", false)]
    [InlineData("0 0 LW * *", false)]
    [InlineData("0 0 L-3W * *", false)]
    [InlineData("0 0 15W * *", false)]
    [InlineData("0 0 * * 5L", false)]
    [InlineData("0 0 * * FRI#2", false)]
    [InlineData("0 0 0 L * *", true)]
    [InlineData("@daily", false)]
    [InlineData(" @Hourly ", true)]
    public void An_extension_the_scheduler_reads_and_the_editor_does_not_is_unsupported_not_wrong(string text, bool withSeconds)
    {
        Assert.False(CronSchedule.TryParse(text, withSeconds, out var schedule, out var error));

        Assert.Null(schedule);
        Assert.Equal("Unsupported", error.Kind.ToString());
    }

    [Theory]
    [InlineData("0\u00a01 * * *")]
    [InlineData("0 1 * *\u202f*")]
    [InlineData("0 1 * * *\n")]
    public void Only_spaces_and_tabs_separate_the_fields(string text)
    {
        Assert.False(CronSchedule.TryParse(text, false, out _, out _));
        Assert.True(CronSchedule.TryParse("0\t1 * * *", false, out _, out _));
    }

    [Fact]
    public void A_range_written_backwards_wraps()
    {
        Assert.Equal([0, 1, 2, 22, 23], Parse("0 22-2 * * *").Values(CronField.Hour));
        Assert.Equal([0, 1, 5, 6], Parse("0 0 * * FRI-MON").Values(CronField.DayOfWeek));
        Assert.Equal([1, 2, 11, 12], Parse("0 0 1 NOV-FEB *").Values(CronField.Month));
        Assert.Equal([3, 6, 28, 31], Parse("0 0 28-6/3 * *").Values(CronField.DayOfMonth));
        Assert.Equal([2], Parse("0 0 * * 7-2/2").Values(CronField.DayOfWeek));
        Assert.Equal([0, 5], Parse("0 0 * * 5-1/2").Values(CronField.DayOfWeek));
    }

    /// <summary>
    /// The first five occurrences computed by Cronos 0.13.0, the scheduler of the hosts, over nine years after the
    /// instant given: both day fields must match, a fixed time runs once in the hour Paris repeats on 2026-10-25, an
    /// interval runs in both, and a time skipped on 2026-03-29 runs right after the gap.
    /// </summary>
    [Theory]
    [InlineData("0 0 13 * 5", "UTC", "2026-01-01T00:00:00Z", "2026-02-13 00:00:00 +00:00 | 2026-03-13 00:00:00 +00:00 | 2026-11-13 00:00:00 +00:00 | 2027-08-13 00:00:00 +00:00 | 2028-10-13 00:00:00 +00:00")]
    [InlineData("0 3 1-7 * 0", "UTC", "2026-01-01T00:00:00Z", "2026-01-04 03:00:00 +00:00 | 2026-02-01 03:00:00 +00:00 | 2026-03-01 03:00:00 +00:00 | 2026-04-05 03:00:00 +00:00 | 2026-05-03 03:00:00 +00:00")]
    [InlineData("0 0 1 * 0-6", "UTC", "2026-01-01T00:00:00Z", "2026-02-01 00:00:00 +00:00 | 2026-03-01 00:00:00 +00:00 | 2026-04-01 00:00:00 +00:00 | 2026-05-01 00:00:00 +00:00 | 2026-06-01 00:00:00 +00:00")]
    [InlineData("0 0 1-31 * 1", "UTC", "2026-01-01T00:00:00Z", "2026-01-05 00:00:00 +00:00 | 2026-01-12 00:00:00 +00:00 | 2026-01-19 00:00:00 +00:00 | 2026-01-26 00:00:00 +00:00 | 2026-02-02 00:00:00 +00:00")]
    [InlineData("0 0 */2 * 1", "UTC", "2026-01-01T00:00:00Z", "2026-01-05 00:00:00 +00:00 | 2026-01-19 00:00:00 +00:00 | 2026-02-09 00:00:00 +00:00 | 2026-02-23 00:00:00 +00:00 | 2026-03-09 00:00:00 +00:00")]
    [InlineData("0 0 29 2 *", "UTC", "2026-01-01T00:00:00Z", "2028-02-29 00:00:00 +00:00 | 2032-02-29 00:00:00 +00:00")]
    [InlineData("0 22-2 * * *", "UTC", "2026-01-01T00:00:00Z", "2026-01-01 01:00:00 +00:00 | 2026-01-01 02:00:00 +00:00 | 2026-01-01 22:00:00 +00:00 | 2026-01-01 23:00:00 +00:00 | 2026-01-02 00:00:00 +00:00")]
    [InlineData("0 0 * * FRI-MON", "UTC", "2026-01-01T00:00:00Z", "2026-01-02 00:00:00 +00:00 | 2026-01-03 00:00:00 +00:00 | 2026-01-04 00:00:00 +00:00 | 2026-01-05 00:00:00 +00:00 | 2026-01-09 00:00:00 +00:00")]
    [InlineData("0 0 1 NOV-FEB *", "UTC", "2026-01-01T00:00:00Z", "2026-02-01 00:00:00 +00:00 | 2026-11-01 00:00:00 +00:00 | 2026-12-01 00:00:00 +00:00 | 2027-01-01 00:00:00 +00:00 | 2027-02-01 00:00:00 +00:00")]
    [InlineData("30,45-15/10 1 * * *", "UTC", "2026-01-01T00:00:00Z", "2026-01-01 01:05:00 +00:00 | 2026-01-01 01:15:00 +00:00 | 2026-01-01 01:30:00 +00:00 | 2026-01-01 01:45:00 +00:00 | 2026-01-01 01:55:00 +00:00")]
    [InlineData("0 0 * * 1/2", "UTC", "2026-01-01T00:00:00Z", "2026-01-02 00:00:00 +00:00 | 2026-01-04 00:00:00 +00:00 | 2026-01-05 00:00:00 +00:00 | 2026-01-07 00:00:00 +00:00 | 2026-01-09 00:00:00 +00:00")]
    [InlineData("0 */7 * * *", "UTC", "2026-01-01T00:00:00Z", "2026-01-01 07:00:00 +00:00 | 2026-01-01 14:00:00 +00:00 | 2026-01-01 21:00:00 +00:00 | 2026-01-02 00:00:00 +00:00 | 2026-01-02 07:00:00 +00:00")]
    [InlineData("0 30 1 * * 1,5", "UTC", "2026-01-01T00:00:00Z", "2026-01-02 01:30:00 +00:00 | 2026-01-05 01:30:00 +00:00 | 2026-01-09 01:30:00 +00:00 | 2026-01-12 01:30:00 +00:00 | 2026-01-16 01:30:00 +00:00")]
    [InlineData("*/20 0 0 ? * ?/3", "UTC", "2026-01-01T00:00:00Z", "2026-01-03 00:00:00 +00:00 | 2026-01-03 00:00:20 +00:00 | 2026-01-03 00:00:40 +00:00 | 2026-01-04 00:00:00 +00:00 | 2026-01-04 00:00:20 +00:00")]
    [InlineData("30 2 * * *", "Europe/Paris", "2026-03-28T23:00:00Z", "2026-03-29 03:00:00 +02:00 | 2026-03-30 02:30:00 +02:00 | 2026-03-31 02:30:00 +02:00 | 2026-04-01 02:30:00 +02:00 | 2026-04-02 02:30:00 +02:00")]
    [InlineData("30 * * * *", "Europe/Paris", "2026-03-28T23:00:00Z", "2026-03-29 00:30:00 +01:00 | 2026-03-29 01:30:00 +01:00 | 2026-03-29 03:00:00 +02:00 | 2026-03-29 03:30:00 +02:00 | 2026-03-29 04:30:00 +02:00")]
    [InlineData("0 */2 * * *", "Europe/Paris", "2026-03-28T23:00:00Z", "2026-03-29 03:00:00 +02:00 | 2026-03-29 04:00:00 +02:00 | 2026-03-29 06:00:00 +02:00 | 2026-03-29 08:00:00 +02:00 | 2026-03-29 10:00:00 +02:00")]
    [InlineData("*/30 2 * * *", "Europe/Paris", "2026-03-28T23:00:00Z", "2026-03-29 03:00:00 +02:00 | 2026-03-30 02:00:00 +02:00 | 2026-03-30 02:30:00 +02:00 | 2026-03-31 02:00:00 +02:00 | 2026-03-31 02:30:00 +02:00")]
    [InlineData("0 2,3 * * *", "Europe/Paris", "2026-03-28T23:00:00Z", "2026-03-29 03:00:00 +02:00 | 2026-03-30 02:00:00 +02:00 | 2026-03-30 03:00:00 +02:00 | 2026-03-31 02:00:00 +02:00 | 2026-03-31 03:00:00 +02:00")]
    [InlineData("0 30 1 * * 1,5", "Europe/Paris", "2026-03-28T23:00:00Z", "2026-03-30 01:30:00 +02:00 | 2026-04-03 01:30:00 +02:00 | 2026-04-06 01:30:00 +02:00 | 2026-04-10 01:30:00 +02:00 | 2026-04-13 01:30:00 +02:00")]
    [InlineData("30 2 * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 02:30:00 +02:00 | 2026-10-26 02:30:00 +01:00 | 2026-10-27 02:30:00 +01:00 | 2026-10-28 02:30:00 +01:00 | 2026-10-29 02:30:00 +01:00")]
    [InlineData("30 * * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 00:30:00 +02:00 | 2026-10-25 01:30:00 +02:00 | 2026-10-25 02:30:00 +02:00 | 2026-10-25 02:30:00 +01:00 | 2026-10-25 03:30:00 +01:00")]
    [InlineData("0 */2 * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 02:00:00 +02:00 | 2026-10-25 02:00:00 +01:00 | 2026-10-25 04:00:00 +01:00 | 2026-10-25 06:00:00 +01:00 | 2026-10-25 08:00:00 +01:00")]
    [InlineData("*/30 2 * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 02:00:00 +02:00 | 2026-10-25 02:30:00 +02:00 | 2026-10-25 02:00:00 +01:00 | 2026-10-25 02:30:00 +01:00 | 2026-10-26 02:00:00 +01:00")]
    [InlineData("0,30 2 * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 02:00:00 +02:00 | 2026-10-25 02:30:00 +02:00 | 2026-10-26 02:00:00 +01:00 | 2026-10-26 02:30:00 +01:00 | 2026-10-27 02:00:00 +01:00")]
    [InlineData("0 1-3 * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 01:00:00 +02:00 | 2026-10-25 02:00:00 +02:00 | 2026-10-25 02:00:00 +01:00 | 2026-10-25 03:00:00 +01:00 | 2026-10-26 01:00:00 +01:00")]
    [InlineData("0 1,2,3 * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 01:00:00 +02:00 | 2026-10-25 02:00:00 +02:00 | 2026-10-25 03:00:00 +01:00 | 2026-10-26 01:00:00 +01:00 | 2026-10-26 02:00:00 +01:00")]
    [InlineData("0 2 25 * 0", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 02:00:00 +02:00 | 2027-04-25 02:00:00 +02:00 | 2027-07-25 02:00:00 +02:00 | 2028-06-25 02:00:00 +02:00 | 2029-02-25 02:00:00 +01:00")]
    [InlineData("*/30 0 2 * * *", "Europe/Paris", "2026-10-24T22:00:00Z", "2026-10-25 02:00:00 +02:00 | 2026-10-25 02:00:30 +02:00 | 2026-10-25 02:00:00 +01:00 | 2026-10-25 02:00:30 +01:00 | 2026-10-26 02:00:00 +01:00")]
    [InlineData("*/20 * * * *", "Europe/Paris", "2026-10-25T00:40:00Z", "2026-10-25 02:00:00 +01:00 | 2026-10-25 02:20:00 +01:00 | 2026-10-25 02:40:00 +01:00 | 2026-10-25 03:00:00 +01:00 | 2026-10-25 03:20:00 +01:00")]
    [InlineData("0,20,40 2 * * *", "Europe/Paris", "2026-10-25T00:40:00Z", "2026-10-26 02:00:00 +01:00 | 2026-10-26 02:20:00 +01:00 | 2026-10-26 02:40:00 +01:00 | 2026-10-27 02:00:00 +01:00 | 2026-10-27 02:20:00 +01:00")]
    [InlineData("*/20 * * * *", "Europe/Paris", "2026-10-25T01:10:00Z", "2026-10-25 02:20:00 +01:00 | 2026-10-25 02:40:00 +01:00 | 2026-10-25 03:00:00 +01:00 | 2026-10-25 03:20:00 +01:00 | 2026-10-25 03:40:00 +01:00")]
    [InlineData("0,20,40 2 * * *", "Europe/Paris", "2026-10-25T01:10:00Z", "2026-10-26 02:00:00 +01:00 | 2026-10-26 02:20:00 +01:00 | 2026-10-26 02:40:00 +01:00 | 2026-10-27 02:00:00 +01:00 | 2026-10-27 02:20:00 +01:00")]
    [InlineData("30 2 * * *", "Europe/Paris", "2026-10-25T01:10:00Z", "2026-10-26 02:30:00 +01:00 | 2026-10-27 02:30:00 +01:00 | 2026-10-28 02:30:00 +01:00 | 2026-10-29 02:30:00 +01:00 | 2026-10-30 02:30:00 +01:00")]
    public void The_next_occurrences_are_those_of_Cronos(string expression, string zone, string after, string expected)
    {
        var next = Next(
            expression,
            DateTimeOffset.Parse(after, CultureInfo.InvariantCulture),
            TimeZoneInfo.FindSystemTimeZoneById(zone),
            5,
            withSeconds: expression.Split(' ').Length == 6);

        Assert.Equal(expected, string.Join(" | ", next));
    }

    [Fact]
    public void A_star_in_one_day_field_leaves_the_other_alone()
    {
        var after = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(
            ["2026-01-05", "2026-01-12"],
            Next("0 0 * * 1", after, TimeZoneInfo.Utc, 2).Select(text => text[..10]).ToArray());
        Assert.Equal(
            ["2026-01-15", "2026-02-15"],
            Next("0 0 15 * *", after, TimeZoneInfo.Utc, 2).Select(text => text[..10]).ToArray());
    }

    [Fact]
    public void The_twenty_ninth_of_February_waits_for_the_next_leap_year()
    {
        var after = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.Equal(["2028-02-29 00:00:00 +00:00", "2032-02-29 00:00:00 +00:00"], Next("0 0 29 2 *", after, TimeZoneInfo.Utc, 2));
    }

    [Fact]
    public void A_date_that_never_exists_gives_no_occurrence()
    {
        var after = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.Empty(Next("0 0 31 2 *", after, TimeZoneInfo.Utc, 3));
    }

    [Fact]
    public void A_fixed_time_keeps_its_wall_clock_across_the_clock_changes_of_Paris()
    {
        var after = new DateTimeOffset(2026, 3, 27, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(
            ["2026-03-28 12:00:00 +01:00", "2026-03-29 12:00:00 +02:00", "2026-03-30 12:00:00 +02:00"],
            Next("0 12 * * *", after, Paris, 3));
        Assert.Equal(
            ["2026-10-24 12:00:00 +02:00", "2026-10-25 12:00:00 +01:00"],
            Next("0 12 * * *", new DateTimeOffset(2026, 10, 23, 12, 0, 0, TimeSpan.Zero), Paris, 2));
    }

    [Fact]
    public void A_time_skipped_when_the_clocks_go_forward_happens_right_after_the_gap_once()
    {
        // On 2026-03-29 the clocks of Paris go from 02:00 to 03:00: 02:30 does not exist.
        var after = new DateTimeOffset(2026, 3, 27, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(
            ["2026-03-28 02:30:00 +01:00", "2026-03-29 03:00:00 +02:00", "2026-03-30 02:30:00 +02:00"],
            Next("30 2 * * *", after, Paris, 3));
        // 03:00 itself is one instant, not two.
        Assert.Equal(
            ["2026-03-29 03:00:00 +02:00", "2026-03-29 03:30:00 +02:00"],
            Next("0,30 2,3 * * *", new DateTimeOffset(2026, 3, 29, 0, 0, 0, TimeSpan.Zero), Paris, 2));
    }

    [Fact]
    public void A_fixed_time_repeated_when_the_clocks_go_back_happens_once_at_its_first_instant()
    {
        // On 2026-10-25 the clocks of Paris go from 03:00 back to 02:00: 02:30 exists twice.
        var after = new DateTimeOffset(2026, 10, 23, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(
            ["2026-10-24 02:30:00 +02:00", "2026-10-25 02:30:00 +02:00", "2026-10-26 02:30:00 +01:00"],
            Next("30 2 * * *", after, Paris, 3));
    }

    [Fact]
    public void A_lone_run_in_the_repeated_hour_comes_back_in_its_second_pass()
    {
        var after = new DateTimeOffset(2026, 10, 25, 0, 45, 0, TimeSpan.Zero);

        Assert.Equal(
            ["2026-10-25 02:50:00 +02:00", "2026-10-25 02:50:00 +01:00", "2027-10-25 02:50:00 +02:00"],
            Next("50 2-2 25 10 *", after, Paris, 3));
    }

    [Theory]
    [InlineData(3, 28)]
    [InlineData(10, 24)]
    public void Occurrences_stay_in_order_over_the_hours_around_a_change(int month, int day)
    {
        var after = new DateTimeOffset(2026, month, day, 22, 0, 0, TimeSpan.Zero);

        var instants = Parse("*/15 * * * *").Occurrences(after, Paris).Take(40).ToArray();

        Assert.Equal(instants.OrderBy(instant => instant).Distinct().ToArray(), instants);
    }

    [Fact]
    public void A_repeated_hour_on_the_last_day_read_still_gives_its_second_pass()
    {
        // The clocks of Paris go back on 2035-10-28; the enumeration reads 9 x 366 days, the last of which is that one.
        var after = new DateTimeOffset(2035, 10, 28, 12, 0, 0, TimeSpan.Zero).AddDays(-((366 * 9) - 1));

        var last = Parse("*/30 2 28 10 *").Occurrences(after, Paris).TakeLast(4)
            .Select(instant => instant.ToString("yyyy-MM-dd HH:mm zzz", CultureInfo.InvariantCulture));

        Assert.Equal(["2035-10-28 02:00 +02:00", "2035-10-28 02:30 +02:00", "2035-10-28 02:00 +01:00", "2035-10-28 02:30 +01:00"], last);
    }

    [Fact]
    public void The_enumeration_is_lazy_and_ends_after_about_nine_years()
    {
        var after = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        // 0 0 1 1 *: each first of January, nine of them within the horizon, never an endless loop.
        Assert.InRange(Parse("0 0 1 1 *").Occurrences(after, TimeZoneInfo.Utc).Count(), 8, 10);
    }
}
