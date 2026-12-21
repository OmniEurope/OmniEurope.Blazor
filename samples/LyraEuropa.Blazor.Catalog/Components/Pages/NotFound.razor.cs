using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using LyraEuropa.Blazor.Catalog.Resources;

namespace LyraEuropa.Blazor.Catalog.Components.Pages;

public partial class NotFound
{
    [Inject]
    private IStringLocalizer<CatalogStrings> Text { get; set; } = default!;

    [Parameter]
    public string? Path { get; set; }
}
