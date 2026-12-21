namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What a backdrop of the catalogue decides: the field drawn behind the page of a theme scope, as the
/// tokens it lays over a theme. A backdrop writes no colour of its own: its stops are drawn from the
/// colour tokens of the palette in force, so it follows any palette.
/// </summary>
/// <param name="Name">The backdrop name, as theme names are: French, never translated, and the key the preference keeps.</param>
/// <param name="DescriptionKey">The resource key of the one line describing the backdrop (<c>AppStrings</c>, every language).</param>
/// <param name="Shape">
/// The tokens laid over both modes: <c>--lyra-backdrop</c> (the CSS field, pinned to the viewport by the
/// scope), its <c>--lyra-backdrop-*</c> stops, <c>--lyra-scope-motion</c> when it moves and
/// <c>--lyra-scope-canvas</c> when a script draws it on a canvas.
/// </param>
/// <param name="DarkShape">The tokens laid over the dark mode only, after <paramref name="Shape"/>.</param>
/// <param name="CanvasScript">
/// The module that draws the field on the scope's canvas (<see cref="LyraModules"/>), for the canvas
/// kinds the backdrop names in <c>--lyra-scope-canvas</c>; null for a field drawn in CSS alone.
/// </param>
internal sealed record BackdropDefinition(
    string Name,
    string DescriptionKey,
    IReadOnlyDictionary<string, string> Shape,
    IReadOnlyDictionary<string, string> DarkShape,
    string? CanvasScript = null)
{
    /// <summary>The token dictionary of a backdrop, compared by name.</summary>
    internal static Dictionary<string, string> Tokens(params (string Name, string Value)[] tokens) =>
        tokens.ToDictionary(token => token.Name, token => token.Value, StringComparer.Ordinal);
}
