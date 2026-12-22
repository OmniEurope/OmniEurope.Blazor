using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// <see cref="LyraCronEditor"/> told of an edit its fields no longer offer, as by an event already on its way when the
/// host locks the editor or changes its value: the callback of the inner field is called directly, since the field
/// itself refuses the reader by then. The bound value never moves. Also what a component derived from the editor calls.
/// </summary>
public sealed class CronEditorLateEventTests : LyraBunitContext
{
    private readonly List<string> _raised = [];

    public CronEditorLateEventTests() =>
        Services.AddSingleton<TimeProvider>(new ManualTimeProvider(new DateTimeOffset(2026, 1, 4, 0, 0, 0, TimeSpan.Zero)));

    private IRenderedComponent<LyraCronEditor> RenderEditor(string value, bool readOnly = false) =>
        Render<LyraCronEditor>(parameters => parameters
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value)
            .Add(component => component.ReadOnly, readOnly)
            .Add(component => component.ValueChanged, EventCallback.Factory.Create<string>(this, _raised.Add)));

    private static EventCallback<CronPreset?> Kinds(IRenderedComponent<LyraCronEditor> editor) =>
        editor.FindComponent<LyraSelectBar<CronPreset?>>().Instance.ValueChanged;

    [Fact]
    public async Task A_kind_chosen_once_the_editor_is_locked_changes_nothing()
    {
        var editor = RenderEditor("30 1 * * 1", readOnly: true);

        await editor.InvokeAsync(() => Kinds(editor).InvokeAsync(CronPreset.Daily));

        Assert.Empty(_raised);
        Assert.Equal(CronPreset.Weekly, editor.FindComponent<LyraSelectBar<CronPreset?>>().Instance.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Weekly")]
    public async Task No_kind_or_the_one_already_shown_changes_nothing(string? kind)
    {
        var editor = RenderEditor("30 1 * * 1");

        await editor.InvokeAsync(() => Kinds(editor).InvokeAsync(kind is null ? null : Enum.Parse<CronPreset>(kind)));

        Assert.Empty(_raised);
        Assert.Equal(CronPreset.Weekly, editor.FindComponent<LyraSelectBar<CronPreset?>>().Instance.Value);
    }

    [Fact]
    public async Task A_day_pressed_once_the_editor_is_locked_changes_nothing()
    {
        var editor = RenderEditor("30 1 * * 1", readOnly: true);
        var released = editor.FindComponents<LyraToggleButton>().First(day => !day.Instance.Value).Instance;

        await editor.InvokeAsync(() => released.ValueChanged.InvokeAsync(true));

        Assert.Empty(_raised);
        Assert.Single(editor.FindComponents<LyraToggleButton>(), day => day.Instance.Value);
    }

    [Fact]
    public async Task A_gap_chosen_once_the_editor_is_locked_changes_nothing()
    {
        var editor = RenderEditor("0 */6 * * *", readOnly: true);

        await editor.InvokeAsync(() => editor.FindComponent<LyraSelectBar<int>>().Instance.ValueChanged.InvokeAsync(4));

        Assert.Empty(_raised);
        Assert.Equal(6, editor.FindComponent<LyraSelectBar<int>>().Instance.Value);
    }

    [Theory]
    [InlineData("*/5 * * * *", "Custom")]
    [InlineData("", null)]
    public async Task A_setting_of_a_kind_no_longer_shown_changes_nothing(string next, string? shown)
    {
        var editor = RenderEditor("0 */6 * * *");
        var gap = editor.FindComponent<LyraSelectBar<int>>().Instance.ValueChanged;
        editor.Render(parameters => parameters.Add(component => component.Value, next));

        await editor.InvokeAsync(() => gap.InvokeAsync(4));

        Assert.Empty(_raised);
        Assert.Equal(shown, editor.FindComponent<LyraSelectBar<CronPreset?>>().Instance.Value?.ToString());
    }

    [Fact]
    public async Task A_text_handed_as_null_is_an_empty_one_and_raises_nothing()
    {
        var editor = RenderEditor("*/5 * * * *");

        await editor.InvokeAsync(() => editor.FindComponent<LyraTextBox>().Instance.ValueChanged.InvokeAsync(null));

        Assert.Empty(_raised);
        Assert.Equal(string.Empty, editor.FindComponent<LyraTextBox>().Instance.Value);
        Assert.Single(editor.FindAll("[role=alert]"));
    }

    [Theory]
    [InlineData("0 3 * * *", "0 3 * * *")]
    [InlineData("not a schedule", "not a schedule")]
    [InlineData(null, "")]
    public void The_text_of_the_input_is_taken_as_it_is(string? text, string expected)
    {
        var editor = Render<DerivedEditor>(parameters => parameters.Add(component => component.ValueExpression, () => expected));

        var (taken, result, message) = editor.Instance.Parse(text);

        Assert.True(taken);
        Assert.Equal(expected, result);
        Assert.Empty(message);
    }

    [Fact]
    public async Task Only_a_disposal_that_is_not_a_finalisation_touches_the_form()
    {
        var value = "61 * * * *";
        var form = new EditContext(this);
        var editor = Render<DerivedEditor>(parameters => parameters
            .AddCascadingValue(form)
            .Add(component => component.Value, value)
            .Add(component => component.ValueExpression, () => value));
        Assert.Single(form.GetValidationMessages());

        await editor.InvokeAsync(() => editor.Instance.Release(disposing: false));
        Assert.Single(form.GetValidationMessages());

        await editor.InvokeAsync(() => editor.Instance.Release(disposing: true));
        Assert.Empty(form.GetValidationMessages());
    }

    /// <summary>What a component derived from the editor reaches: the reading of the text and the disposal.</summary>
    private sealed class DerivedEditor : LyraCronEditor
    {
        public (bool Taken, string Result, string Message) Parse(string? text)
        {
            var taken = TryParseValueFromString(text, out var result, out var message);
            return (taken, result, message);
        }

        public void Release(bool disposing) => Dispose(disposing);
    }
}
