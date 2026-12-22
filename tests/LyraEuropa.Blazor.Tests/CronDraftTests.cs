using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="CronDraft"/>: each simple kind writes its expression, and an expression written by hand or by another
/// tool is recognised as the kind it is equivalent to.
/// </summary>
public sealed class CronDraftTests
{
    private static CronDraft From(string text)
    {
        Assert.True(CronSchedule.TryParse(text, false, out var schedule, out _));
        return CronDraft.From(schedule!);
    }

    [Fact]
    public void Each_kind_writes_its_expression_with_or_without_the_seconds()
    {
        var draft = new CronDraft { Hour = 1, Minute = 30, DayOfMonth = 15, EveryHours = 4 };
        draft.Weekdays[5] = true;

        Assert.Equal("30 1 * * *", draft.Build(CronPreset.Daily, false));
        Assert.Equal("0 30 1 * * *", draft.Build(CronPreset.Daily, true));
        Assert.Equal("30 1 * * 1,5", draft.Build(CronPreset.Weekly, false));
        Assert.Equal("0 30 1 * * 1,5", draft.Build(CronPreset.Weekly, true));
        Assert.Equal("30 */4 * * *", draft.Build(CronPreset.EveryHours, false));
        draft.EveryHours = 1;
        Assert.Equal("30 * * * *", draft.Build(CronPreset.EveryHours, false));
        Assert.Equal("30 1 15 * *", draft.Build(CronPreset.Monthly, false));
        Assert.Equal(string.Empty, draft.Build(CronPreset.Custom, true));
    }

    [Theory]
    [InlineData("30 1 * * *", "Daily")]
    [InlineData("30 1 * * 0-6", "Daily")]
    [InlineData("30 1 * * 1,5", "Weekly")]
    [InlineData("30 1 * * MON-FRI", "Weekly")]
    [InlineData("0 */6 * * *", "EveryHours")]
    [InlineData("0 0,6,12,18 * * *", "EveryHours")]
    [InlineData("15 * * * *", "EveryHours")]
    [InlineData("30 4 15 * *", "Monthly")]
    [InlineData("30 1 * 6 *", "Custom")]
    [InlineData("*/5 * * * *", "Custom")]
    [InlineData("0,30 1 * * *", "Custom")]
    [InlineData("0 0,7 * * *", "Custom")]
    [InlineData("0 0,6,12 * * *", "Custom")]
    [InlineData("0 */12 * * *", "EveryHours")]
    [InlineData("0 */7 * * *", "Custom")]
    [InlineData("0 */5 * * *", "Custom")]
    [InlineData("0 */23 * * *", "Custom")]
    [InlineData("0 1 15 * 1", "Custom")]
    [InlineData("0 0 1 * 0-6", "Monthly")]
    [InlineData("0 1 1,15 * *", "Custom")]
    [InlineData("0 */12 1 * *", "Custom")]
    [InlineData("0 */12 * * 1", "Custom")]
    public void An_expression_is_recognised_as_the_kind_it_is_equivalent_to(string expression, string expected)
    {
        Assert.Equal(Enum.Parse<CronPreset>(expected), From(expression).Preset);
    }

    [Fact]
    public void Recognising_a_kind_reads_its_settings()
    {
        var weekly = From("30 1 * * 1,5");
        Assert.Equal((1, 30), (weekly.Hour, weekly.Minute));
        Assert.Equal([false, true, false, false, false, true, false], weekly.Weekdays);

        Assert.Equal(6, From("0 */6 * * *").EveryHours);
        Assert.Equal(15, From("30 4 15 * *").DayOfMonth);
        Assert.Equal(1, From("15 * * * *").EveryHours);
        Assert.Equal(15, From("15 * * * *").Minute);
    }

    [Fact]
    public void An_expression_no_kind_describes_still_gives_the_settings_its_fields_hold()
    {
        var draft = From("30 5 13 * 5");

        Assert.Equal(CronPreset.Custom, draft.Preset);
        Assert.Equal((5, 30, 13), (draft.Hour, draft.Minute, draft.DayOfMonth));
        Assert.Equal([false, false, false, false, false, true, false], draft.Weekdays);
    }

    [Fact]
    public void An_expression_whose_weekdays_hold_no_day_is_not_a_weekly_one()
    {
        // From Sunday as 7, a step of five days passes the end of the range at once: no day is left.
        var draft = From("30 1 * * 7-1/5");

        Assert.Equal(CronPreset.Custom, draft.Preset);
        Assert.Equal(new CronDraft().Weekdays, draft.Weekdays);
        Assert.Equal((1, 30), (draft.Hour, draft.Minute));
    }

    [Fact]
    public void Seconds_other_than_zero_are_not_a_simple_kind()
    {
        Assert.True(CronSchedule.TryParse("15 30 1 * * *", true, out var schedule, out _));

        Assert.Equal(CronPreset.Custom, CronDraft.From(schedule!).Preset);
    }
}
