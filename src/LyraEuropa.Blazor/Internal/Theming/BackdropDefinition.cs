namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What a backdrop of the catalogue decides: the field drawn behind the page of a theme scope, as the
/// tokens it lays over a theme. A backdrop writes no colour of its own: its stops are drawn from the
/// colour tokens of the palette in force, so it follows any palette.
/// </summary>
/// <param name="name">The backdrop name, as theme names are: French, never translated, and the key the preference keeps.</param>
/// <param name="descriptionKey">The resource key of the one line describing the backdrop (<c>AppStrings</c>, every language).</param>
/// <param name="shape">
/// The tokens laid over both modes: <c>--lyra-backdrop</c> (the CSS field, pinned to the viewport by the
/// scope), its <c>--lyra-backdrop-*</c> stops, <c>--lyra-scope-motion</c> when it moves and
/// <c>--lyra-scope-canvas</c> when a script draws it on a canvas.
/// </param>
/// <param name="darkShape">The tokens laid over the dark mode only, after <paramref name="shape"/>.</param>
/// <param name="canvasScript">
/// The module that draws the field on the scope's canvas (<see cref="LyraModules"/>), for the canvas
/// kinds the backdrop names in <c>--lyra-scope-canvas</c>; null for a field drawn in CSS alone.
/// </param>
internal sealed class BackdropDefinition(
    string name,
    string descriptionKey,
    IReadOnlyDictionary<string, string> shape,
    IReadOnlyDictionary<string, string> darkShape,
    string? canvasScript = null)
{
    public string Name { get; } = name;
    public string DescriptionKey { get; } = descriptionKey;
    public IReadOnlyDictionary<string, string> Shape { get; } = shape;
    public IReadOnlyDictionary<string, string> DarkShape { get; } = darkShape;
    public string? CanvasScript { get; } = canvasScript;

    /// <summary>The token dictionary of a backdrop, compared by name.</summary>
    internal static Dictionary<string, string> Tokens(params (string Name, string Value)[] tokens) =>
        tokens.ToDictionary(token => token.Name, token => token.Value, StringComparer.Ordinal);
}
