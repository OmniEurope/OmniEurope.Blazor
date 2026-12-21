using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Showcase.Theming;

namespace LyraEuropa.Blazor.Tests;

/// <summary>The showcase theme state over the package appearance state, with its browser played by test doubles.</summary>
internal static class ShowcaseThemeStateSetup
{
    /// <summary>The showcase state over a package appearance state whose preference lives in <paramref name="browser"/>.</summary>
    public static (ThemeState State, LyraAppearanceState Appearance) Create(ShowcaseThemeJs js, string css, PreferenceBrowser? browser = null)
    {
        var preferences = new LyraPreferences(
            browser ?? new PreferenceBrowser(),
            null,
            new LyraPreferencesOptions { SyncInterval = Timeout.InfiniteTimeSpan },
            NullLogger<LyraPreferences>.Instance,
            TimeProvider.System);
        var appearance = new LyraAppearanceState(preferences, js, NullLogger<LyraAppearanceState>.Instance);
        var http = new HttpClient(new StylesheetResponder(css)) { BaseAddress = new Uri("https://localhost/") };
        return (new ThemeState(new ThemeTokenReader(http), js, appearance, NullLogger<ThemeState>.Instance), appearance);
    }
}

/// <summary>The showcase theme script: records every call and answers the kept look to <c>lyraShowcaseTheme.load</c>.</summary>
internal sealed class ShowcaseThemeJs : ForwardingJSRuntime
{
    public string? Stored { get; set; }

    public List<(string Identifier, object?[] Arguments)> Calls { get; } = [];

    public override ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        Calls.Add((identifier, args ?? []));
        return identifier is "lyraShowcaseTheme.load" && Stored is TValue stored
            ? ValueTask.FromResult(stored)
            : ValueTask.FromResult<TValue>(default!);
    }
}
