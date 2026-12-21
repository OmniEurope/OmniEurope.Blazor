using LyraEuropa.Blazor.Showcase.Resources;

namespace LyraEuropa.Blazor.Showcase.Components.Pages;

public partial class Documentation
{
    private const string InstallSnippet = "dotnet add package LyraEuropa.Blazor";

    private const string RegisterSnippet = """
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.Services.AddLyraEuropaBlazor();
        """;

    private const string StylesheetSnippet =
        """<link rel="stylesheet" href="_content/LyraEuropa.Blazor/lyraeuropa.blazor.css" />""";

    private const string CspSnippet =
        "default-src 'self'; style-src 'self'; script-src 'self' 'wasm-unsafe-eval'";

    private const string ThemeSnippet = """
        /* Load after lyraeuropa.blazor.css: the stylesheet redeclares its tokens on every theme scope. */
        :root,
        [data-lyra-theme] {
            --lyra-color-accent: #6d28d9;
            --lyra-radius: 0.5rem;
        }
        """;

    [Inject]
    private IStringLocalizer<ShowcaseStrings> Text { get; set; } = default!;
}
