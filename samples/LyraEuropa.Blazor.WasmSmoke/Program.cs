using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using LyraEuropa.Blazor.WasmSmoke;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddLyraEuropaBlazor();
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

await builder.Build().RunAsync();
