using LyraEuropa.Blazor.Components;
using LyraEuropa.Blazor.Components.Journal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>An application around the journal page: the host of the dialogs stays, the page comes, goes and changes source.</summary>
internal sealed class JournalStage : ComponentBase
{
    [Inject]
    private LyraOverlayService Overlays { get; set; } = default!;

    [Parameter, EditorRequired]
    public ILyraJournalSource Source { get; set; } = default!;

    /// <summary>False once the reader went to another page.</summary>
    [Parameter]
    public bool Shown { get; set; } = true;

    /// <summary>The other parameters of the page.</summary>
    [Parameter]
    public Dictionary<string, object> More { get; set; } = [];

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<LyraComponentsHost>(0);
        builder.AddComponentParameter(1, nameof(LyraComponentsHost.OverlayService), Overlays);
        builder.AddComponentParameter(2, nameof(LyraComponentsHost.ChildContent), (RenderFragment)(page =>
        {
            if (Shown)
            {
                page.OpenComponent<LyraSystemJournalPage>(0);
                page.AddComponentParameter(1, nameof(LyraSystemJournalPage.Source), Source);
                page.AddComponentParameter(2, nameof(LyraSystemJournalPage.TimeZone), TimeZoneInfo.Utc);
                page.AddMultipleAttributes(3, More);
                page.CloseComponent();
            }
        }));
        builder.CloseComponent();
    }
}
