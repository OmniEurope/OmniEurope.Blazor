using Microsoft.AspNetCore.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Feedback;

/// <summary>A page that runs an older version than the one deployed, and the banner that offers the newer one.</summary>
public partial class NewVersionExample
{
    /// <summary>True when the page already runs the deployed version: the banner then shows nothing.</summary>
    [Parameter]
    public bool UpToDate { get; set; }

    /// <summary>True to replace the localized texts of the banner with the page's own.</summary>
    [Parameter]
    public bool CustomTexts { get; set; }

    private string VersionUrl => UpToDate ? "showcase-version.json" : "showcase-next-version.json";

    private string? Deployed { get; set; }

    private void Found(string version) => Deployed = version;
}
