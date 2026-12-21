using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>Wiring shared by the preference tests: the doubles in the container and the record of the changes raised.</summary>
internal static class PreferenceTestSetup
{
    /// <summary>Registers the browser, the clock, the logger and (when given) the store the preferences resolve.</summary>
    public static IServiceCollection AddPreferenceDoubles(
        this IServiceCollection services, IJSRuntime browser, TimeProvider time, ILogger<LyraPreferences> logger, ILyraPreferenceStore? store)
    {
        services.AddSingleton(browser);
        services.AddSingleton(time);
        services.AddSingleton(logger);
        if (store is not null)
        {
            services.AddSingleton(store);
        }

        return services;
    }

    /// <summary>Adds every change the preferences raise to <paramref name="changes"/>, under its lock.</summary>
    public static LyraPreferences RecordChangesInto(this LyraPreferences preferences, List<LyraPreferenceChangedEventArgs> changes)
    {
        preferences.Changed += change =>
        {
            lock (changes)
            {
                changes.Add(change);
            }

            return Task.CompletedTask;
        };
        return preferences;
    }
}
