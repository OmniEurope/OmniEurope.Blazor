using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using LyraEuropa.Blazor.AutoSmoke.Client.Resources;

namespace LyraEuropa.Blazor.AutoSmoke.Client;

public partial class AutoProbe
{
    [Inject]
    private IStringLocalizer<AutoSmokeStrings> Text { get; set; } = default!;

    private int Count { get; set; }

    private Task IncrementAsync()
    {
        Count++;
        return Task.CompletedTask;
    }
}
