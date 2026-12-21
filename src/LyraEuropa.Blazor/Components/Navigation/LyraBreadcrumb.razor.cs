namespace LyraEuropa.Blazor.Components;

/// <summary>A breadcrumb trail: a navigation landmark holding the <see cref="LyraBreadcrumbItem"/> of the path to the current page.</summary>
public partial class LyraBreadcrumb
{
    /// <summary>Accessible name of the navigation landmark. Null, the default, is the localized "Breadcrumb".</summary>
    [Parameter]
    public string? Label { get; set; }

    private string EffectiveLabel => LocalizeOr(Label, "BreadcrumbLabel");

    /// <summary>The steps of the path, <see cref="LyraBreadcrumbItem"/> from the root to the current page.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
