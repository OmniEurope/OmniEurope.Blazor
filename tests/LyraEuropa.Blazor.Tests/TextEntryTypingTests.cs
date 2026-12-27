using System.Reflection;
using Bunit;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components.RenderTree;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// What a reader types faster than the circuit answers stays in the field: each text field tells the renderer that its
/// input event already wrote the <c>value</c> of the element, so the render answering an earlier keystroke does not
/// write that older text back.
/// </summary>
public sealed class TextEntryTypingTests : LyraBunitContext
{
    private readonly string _text = string.Empty;

    [Fact]
    public void TextBox_DoesNotWriteBackWhatWasTyped() => AssertInputOwnsTheValue<LyraTextBox>(
        Render<LyraTextBox>(parameters => parameters.Add(field => field.ValueExpression, () => _text)).ComponentId);

    [Fact]
    public void TextArea_DoesNotWriteBackWhatWasTyped() => AssertInputOwnsTheValue<LyraTextArea>(
        Render<LyraTextArea>(parameters => parameters.Add(field => field.ValueExpression, () => _text)).ComponentId);

    [Fact]
    public void Password_DoesNotWriteBackWhatWasTyped() => AssertInputOwnsTheValue<LyraPassword>(
        Render<LyraPassword>(parameters => parameters.Add(field => field.ValueExpression, () => _text)).ComponentId);

    [Fact]
    public void DebouncedTextBox_ShowsTheTypedTextDuringTheDelay()
    {
        var box = Render<LyraTextBox>(parameters => parameters
            .Add(field => field.ValueExpression, () => _text)
            .Add(field => field.Debounce, TimeSpan.FromMinutes(5)));

        box.Find("input").Input("typed");

        Assert.Equal("typed", box.Find("input").GetAttribute("value"));
    }

    // The frames are read by reflection: the render tree types are not meant to be referenced outside the framework.
    private void AssertInputOwnsTheValue<TField>(int componentId)
    {
        var read = typeof(Renderer).GetMethod("GetCurrentRenderTreeFrames", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var range = read.Invoke(Renderer, [componentId])!;
        var frames = (Array)range.GetType().GetField("Array")!.GetValue(range)!;

        var handler = Assert.Single(frames.Cast<object>(), frame =>
            Property(frame, "FrameType")?.ToString() == "Attribute" && Property(frame, "AttributeName") is "oninput");

        Assert.True(Property(handler, "AttributeEventUpdatesAttributeName") is "value", typeof(TField).Name);
    }

    private static object? Property(object frame, string name) => frame.GetType().GetProperty(name)!.GetValue(frame);
}
