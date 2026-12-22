
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The boot copy of what the outermost <see cref="LyraThemeScope"/> painted, kept beside the appearance preference
/// in the browser cache of <see cref="LyraPreferences"/> (the <c>Boot</c> member of its entry, local to this browser)
/// for <c>lyra-boot.js</c> to lay on the document before Blazor starts. Its shape is the snapshot of
/// <see cref="LyraThemeScope.SnapshotKey"/> (version, attributes, both halves of the tokens, the two root levels),
/// plus <see cref="Value"/>, the preference it was drawn for: a copy drawn for another look than the entry holds is
/// left out by the boot script.
/// </summary>
internal sealed class ThemeBootCopy(
    int version,
    string value,
    string appearance,
    string density,
    bool backdropMotion,
    IReadOnlyDictionary<string, string>? light,
    IReadOnlyDictionary<string, string>? dark,
    int textSize,
    int controlSize)
{
    public int Version { get; } = version;
    public string Value { get; } = value;
    public string Appearance { get; } = appearance;
    public string Density { get; } = density;
    public bool BackdropMotion { get; } = backdropMotion;
    public IReadOnlyDictionary<string, string>? Light { get; } = light;
    public IReadOnlyDictionary<string, string>? Dark { get; } = dark;
    public int TextSize { get; } = textSize;
    public int ControlSize { get; } = controlSize;

    /// <summary>The JSON the boot script reads (web defaults: camel case members, token names as they are).</summary>
    internal string ToJson() => PreferenceJson.Serialize(this);
}
