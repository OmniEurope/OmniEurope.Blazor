using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace OmniEurope.Blazor.Samples;

/// <summary>
/// The server set-up the Catalog and Interactive Auto samples share (linked into both projects): French and
/// English request cultures, HSTS outside development, and the strict security headers with the host's own CSP.
/// </summary>
internal static class SampleServerHost
{
    /// <summary>Offers French (the default) and English as request cultures.</summary>
    /// <param name="services">The host's services.</param>
    internal static void AddSampleLocalization(this IServiceCollection services) =>
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var supportedCultures = new[] { new CultureInfo("fr"), new CultureInfo("en") };
            options.DefaultRequestCulture = new RequestCulture("fr");
            options.SupportedCultures = supportedCultures;
            options.SupportedUICultures = supportedCultures;
        });

    /// <summary>
    /// Turns HSTS on outside development, applies the request culture, then sends the security headers and
    /// <paramref name="contentSecurityPolicy"/> on every response.
    /// </summary>
    /// <param name="app">The host.</param>
    /// <param name="contentSecurityPolicy">The host's Content-Security-Policy.</param>
    internal static void UseSampleSecurity(this WebApplication app, string contentSecurityPolicy)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }
        app.UseRequestLocalization();
        app.Use(async (context, next) =>
        {
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["Permissions-Policy"] = "camera=(), geolocation=(), microphone=()";
            context.Response.Headers.ContentSecurityPolicy = contentSecurityPolicy;
            await next();
        });
    }
}
