namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A package component that takes a preset: <see cref="Components.LyraComponentBase"/> and
/// <see cref="Components.LyraInputBase{TValue}"/>. The preset registry recognises a package component
/// through it without naming either base.
/// </summary>
internal interface ILyraPresetTarget
{
    /// <summary>The preset the component takes; the one parameter a preset can never set.</summary>
    string? PresetName { get; }
}
