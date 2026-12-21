using LyraEuropa.Blazor.AutoSmoke.Client;
using LyraEuropa.Blazor.AutoSmoke.Components;
using LyraEuropa.Blazor.Samples;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddLyraEuropaBlazor();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();
builder.Services.AddSampleLocalization();

var app = builder.Build();
app.UseSampleSecurity(
    "default-src 'self'; base-uri 'self'; object-src 'none'; frame-ancestors 'none'; " +
    "style-src 'self'; script-src 'self' 'wasm-unsafe-eval'; img-src 'self' data:; font-src 'self'; " +
    "connect-src 'self'; form-action 'self'");
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(AutoProbe).Assembly);

app.Run();
