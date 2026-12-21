using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The <c>SelectOnFocus</c> state of a single-input text-entry field (<c>LyraNumeric</c>, <c>LyraTextArea</c>,
/// <c>LyraPassword</c>): the input element, captured by the field's <c>@ref</c>, and the
/// <see cref="LyraSelectOnFocus"/> script that follows it, created the first time the parameter is on.
/// </summary>
internal sealed class LyraSelectOnFocusField
{
    private LyraSelectOnFocus? _script;

    /// <summary>The input element, assigned by the field's <c>@ref</c>.</summary>
    internal ElementReference Element { get; set; }

    /// <summary>What the field's <c>OnAfterRenderAsync</c> does: see <see cref="LyraSelectOnFocus.FollowAsync"/>.</summary>
    internal Task FollowAsync(IJSRuntime javaScript, bool enabled) =>
        LyraSelectOnFocus.FollowAsync(ref _script, javaScript, enabled, Element);

    /// <summary>What the field's <c>DisposeAsync</c> does: see <see cref="LyraSelectOnFocus.DisposeWithInputAsync"/>.</summary>
    internal ValueTask DisposeWithInputAsync(IDisposable input) =>
        LyraSelectOnFocus.DisposeWithInputAsync(input, _script);
}
