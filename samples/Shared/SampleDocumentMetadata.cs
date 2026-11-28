using System.Globalization;
using Microsoft.JSInterop;

namespace OmniEurope.Blazor.Samples;

/// <summary>
/// The document language and title the WebAssembly and MAUI Hybrid smoke hosts set after their first render
/// (linked into both projects), through the package's <c>setDocumentMetadata</c>.
/// </summary>
internal static class SampleDocumentMetadata
{
    /// <summary>Sets the document language to the current UI culture and its title to <paramref name="title"/>.</summary>
    /// <param name="javaScript">The host's JavaScript runtime.</param>
    /// <param name="title">The localized document title.</param>
    /// <returns>A task that completes when the script call is done.</returns>
    internal static async Task ApplyAsync(IJSRuntime javaScript, string title)
    {
        await using var module = await javaScript.InvokeAsync<IJSObjectReference>("import", "./_content/OmniEurope.Blazor/omniInterop.js");
        await module.InvokeVoidAsync(
            "setDocumentMetadata",
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            title);
    }
}
