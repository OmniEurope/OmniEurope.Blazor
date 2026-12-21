using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Localization;
using LyraEuropa.Blazor.Resources;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers the services of the LyraEuropa.Blazor component library in a host.</summary>
public static class LyraEuropaBlazorServiceCollectionExtensions
{
    /// <summary>
    /// Registers what the components need: localization, and, scoped to each circuit, the overlay service,
    /// the tooltip interop, the loading state, the size and duration formatter (<see cref="LyraValueFormatter"/>), the breadcrumb service, the Markdown table exporter, the user preferences
    /// (<see cref="LyraPreferences"/>, which also keep the data grid layouts) and the user's appearance
    /// (<see cref="LyraAppearanceState"/>). Each service is added only when the host
    /// has not registered its own, so calling it after the host's registrations keeps them.
    /// </summary>
    /// <param name="services">The host's service collection; must not be null.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    public static IServiceCollection AddLyraEuropaBlazor(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLocalization();
        // Registered so the overlay service can be injected anywhere, dialog content included.
        // LyraComponentsHost cascades its own instance to ChildContent only, and the dialog host it
        // renders sits outside that cascade: content opened through OpenDialog cannot receive the
        // service as a cascading parameter, so it had no way to close the dialog it lives in.
        services.TryAddScoped<LyraOverlayService>();
        // File sizes and durations in the unit symbols of the current language; they read the package texts, overrides included.
        services.TryAddScoped<LyraValueFormatter>();
        // Scoped: the tooltip listeners live on the document, and each circuit owns the document it
        // rendered into.
        services.TryAddScoped<LyraTooltipInterop>();
        // Scoped for the same reason: the loading bar reflects one circuit's work, and a singleton
        // would have one user's page load light another user's bar.
        services.TryAddScoped<LyraLoadingState>();
        // Scoped: the trail follows one circuit's navigation. Its route fallback comes from the
        // host's ILyraBreadcrumbResolver when one is registered, and is empty otherwise.
        services.TryAddScoped<LyraBreadcrumbService>();
        // Table exports in every format: Markdown, CSV and Excel from the package, the others from the
        // ILyraTableExportRenderer services the host registers. The Markdown texts are the package
        // resources, the generation time comes from the host's TimeProvider when it registers one, the
        // system clock otherwise.
        services.TryAddScoped(provider => new LyraTableExporter(
            provider.GetRequiredService<IStringLocalizer<AppStrings>>(),
            provider.GetService<TimeProvider>() ?? TimeProvider.System,
            provider.GetServices<ILyraTableExportRenderer>()));
        // The download of a table the host built itself, in any of those formats.
        services.TryAddScoped<LyraTableExportDownloader>();
        // The download of any file the host holds, bytes or stream, which the table downloader builds on.
        services.TryAddScoped<LyraFileDownloader>();
        // The user preferences: the browser cache alone, or in step with the host's
        // ILyraPreferenceStore once AddLyraEuropaPreferences registers one.
        AddPreferences(services);
        // The user's appearance, kept as one of those preferences: the theme scope, the appearance
        // window and settings, the app menu and the main area follow it when the host leaves them unbound.
        services.TryAddScoped(provider => new LyraAppearanceState(
            provider.GetRequiredService<LyraPreferences>(),
            provider.GetRequiredService<IJSRuntime>(),
            provider.GetService<ILogger<LyraAppearanceState>>() ?? NullLogger<LyraAppearanceState>.Instance));
        return services;
    }

    /// <summary>
    /// Keeps the user preferences of <see cref="LyraPreferences"/> in the host's database:
    /// <typeparamref name="TStore"/>, resolved in each user's scope, stores them for the signed-in user,
    /// and the browser cache follows it. Without this call the preferences stay in the browser. Replaces
    /// a store registered before. Registers <see cref="LyraPreferences"/> as well, so it may be called before
    /// or after <see cref="AddLyraEuropaBlazor"/>.
    /// </summary>
    /// <typeparam name="TStore">The host's implementation of <see cref="ILyraPreferenceStore"/>.</typeparam>
    /// <param name="services">The host's service collection; must not be null.</param>
    /// <param name="configure">Adjusts the synchronization (<see cref="LyraPreferencesOptions.SyncInterval"/>, <see cref="LyraPreferencesOptions.MinSyncGap"/>); null keeps the defaults.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    public static IServiceCollection AddLyraEuropaPreferences<TStore>(this IServiceCollection services, Action<LyraPreferencesOptions>? configure = null)
        where TStore : class, ILyraPreferenceStore
    {
        ArgumentNullException.ThrowIfNull(services);
        services.Replace(ServiceDescriptor.Scoped<ILyraPreferenceStore, TStore>());
        AddPreferences(services);
        if (configure is not null)
        {
            services.Configure(configure);
        }

        return services;
    }

    /// <summary>
    /// Registers the application's release notes (<see cref="LyraReleaseNotes"/>, read from
    /// <see cref="LyraReleaseNotesOptions.Url"/>, <c>release-notes.json</c> by default). Once registered, the version of
    /// <see cref="LyraAppMenu"/> opens a dialog listing every entry, and <see cref="LyraNewVersionBanner"/> shows what is
    /// new on the first load of a new version. Replaces options registered before; may be called before or after
    /// <see cref="AddLyraEuropaBlazor"/>.
    /// </summary>
    /// <param name="services">The host's service collection; must not be null.</param>
    /// <param name="configure">Adjusts where the notes are read; null keeps <c>release-notes.json</c>.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    public static IServiceCollection AddLyraEuropaReleaseNotes(this IServiceCollection services, Action<LyraReleaseNotesOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = new LyraReleaseNotesOptions();
        configure?.Invoke(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Url);
        services.Replace(ServiceDescriptor.Singleton(options));
        // Scoped: the notes are read through one circuit's page.
        services.TryAddScoped(provider => new LyraReleaseNotes(
            provider.GetRequiredService<IJSRuntime>(),
            provider.GetRequiredService<LyraReleaseNotesOptions>(),
            provider.GetService<ILogger<LyraReleaseNotes>>() ?? NullLogger<LyraReleaseNotes>.Instance));
        return services;
    }

    private static void AddPreferences(IServiceCollection services)
    {
        services.AddOptions<LyraPreferencesOptions>();
        // Scoped: the cache and the synchronization belong to one circuit's browser and one user. The
        // dates come from the host's TimeProvider when it registers one, the system clock otherwise.
        services.TryAddScoped(provider => new LyraPreferences(
            provider.GetRequiredService<IJSRuntime>(),
            provider.GetService<ILyraPreferenceStore>(),
            provider.GetRequiredService<IOptions<LyraPreferencesOptions>>().Value,
            provider.GetService<ILogger<LyraPreferences>>() ?? NullLogger<LyraPreferences>.Instance,
            provider.GetService<TimeProvider>() ?? TimeProvider.System));
    }

    /// <summary>
    /// Lets the host replace any package text from its own resources: a key named
    /// <paramref name="prefix"/> plus the package key (<c>Lyra_ConnectionReconnectNow</c>) wins over the
    /// package text, in every culture the host translates; a key the host does not define keeps the
    /// package text. Call after <see cref="AddLyraEuropaBlazor"/>.
    /// </summary>
    /// <typeparam name="THostResource">The marker type of the host's resources that hold the overrides.</typeparam>
    /// <param name="services">The host's service collection; must not be null.</param>
    /// <param name="prefix">The prefix of an overriding key; <c>Lyra_</c> by default, must not be null or empty.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    public static IServiceCollection AddLyraEuropaTextOverrides<THostResource>(this IServiceCollection services, string prefix = "Lyra_")
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(prefix);
        services.AddLocalization();
        // A closed registration wins over the open IStringLocalizer<> one, so every package component
        // that injects IStringLocalizer<AppStrings> reads through the override.
        services.Replace(ServiceDescriptor.Transient<IStringLocalizer<AppStrings>>(provider =>
        {
            var factory = provider.GetRequiredService<IStringLocalizerFactory>();
            return new LyraTextOverrideLocalizer(
                factory.Create(typeof(AppStrings)),
                provider.GetRequiredService<IStringLocalizer<THostResource>>(),
                prefix);
        }));
        return services;
    }

    /// <summary>
    /// Registers a preset: <paramref name="values"/> (parameter name to value) applied to every
    /// <paramref name="componentType"/> that asks for <paramref name="name"/> through <c>PresetName</c>,
    /// or to all of them when <paramref name="isDefault"/>. A generic component is registered by its
    /// definition (<c>typeof(LyraDataGrid&lt;&gt;)</c>). Explicit parameters always win. An unknown
    /// parameter, a wrongly typed value or a duplicate name or default throws here, at startup.
    /// </summary>
    /// <param name="services">The host's service collection; must not be null.</param>
    /// <param name="componentType">The component the preset applies to, or its generic definition.</param>
    /// <param name="name">The name a component asks for through <c>PresetName</c>.</param>
    /// <param name="values">The parameter values of the preset, by parameter name.</param>
    /// <param name="isDefault">Whether the preset also applies to every instance that names no preset.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    public static IServiceCollection AddLyraEuropaPreset(this IServiceCollection services, Type componentType, string name,
        IReadOnlyDictionary<string, object?> values, bool isDefault = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        var registry = services.FirstOrDefault(d => d.ServiceType == typeof(LyraPresetRegistry))?.ImplementationInstance as LyraPresetRegistry;
        if (registry is null)
        {
            registry = new LyraPresetRegistry();
            services.AddSingleton(registry);
        }
        registry.Add(componentType, name, values, isDefault);
        return services;
    }
}
