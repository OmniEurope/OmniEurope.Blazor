using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Shell;

/// <summary>The Workflows page: a wizard, a wizard in a dialog, a sign-in page and the lost-connection overlay.</summary>
public partial class WorkflowsPage
{
    [Inject]
    private IStringLocalizer<ShellStrings> Text { get; set; } = default!;

    private LyraConnectionState Connection { get; set; } = LyraConnectionState.Connected;

    private bool ShowSignUp { get; set; } = true;

    private IReadOnlyList<LyraOption<LyraConnectionState>> ConnectionOptions =>
    [
        new(LyraConnectionState.Connected, Text["WorkflowsConnected"]),
        new(LyraConnectionState.Reconnecting, Text["WorkflowsReconnecting"]),
        new(LyraConnectionState.Failed, Text["WorkflowsFailed"]),
        new(LyraConnectionState.Rejected, Text["WorkflowsRejected"])
    ];
}
