using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Overlays;

/// <summary>Dialogs opened from code: two confirmations awaited as booleans, a sticky dialog and a blocking one.</summary>
public partial class ServiceDialogsExample : IDisposable
{
    private LyraOverlayService Overlays { get; } = new();

    private string? LastOutcome { get; set; }

    /// <summary>A destructive confirmation: the action in the danger variant, Cancel after it.</summary>
    private async Task ConfirmDeletionAsync()
    {
        var confirmed = await Overlays.ConfirmAsync(new LyraConfirmRequest(
            "Delete the file",
            "The file will be removed from the list. This is only a demonstration: nothing is deleted.")
        {
            ConfirmText = "Delete",
            ConfirmVariant = LyraButtonVariant.Danger,
            ConfirmIcon = LyraIconName.Delete
        });

        LastOutcome = confirmed ? "Deletion confirmed" : "Deletion refused";
    }

    /// <summary>A plain confirmation: the package draws the footer by its own button convention.</summary>
    private async Task ConfirmArchiveAsync()
    {
        var confirmed = await Overlays.ConfirmAsync(new LyraConfirmRequest(
            "Archive the file",
            "The file leaves the list and stays readable in the archive.")
        {
            ConfirmText = "Archive",
            ConfirmIcon = LyraIconName.Archive
        });

        LastOutcome = confirmed ? "Archiving confirmed" : "Archiving refused";
    }

    private void OpenStickyDialog() => Overlays.OpenDialog(
        new LyraDialogRequest("Filter in progress", StickyContent())
        {
            CloseOnBackdrop = false
        });

    // The text and a button that opens the blocking dialog over this one: a dialog opened from a dialog
    // gives the focus back to the button that opened it, inside the lower dialog, when it closes.
    private RenderFragment StickyContent() => builder =>
    {
        builder.AddContent(0, Paragraph("A click outside does not close this dialog: the cross and Escape do."));
        builder.OpenComponent<LyraButton>(1);
        builder.AddComponentParameter(2, nameof(LyraButton.Id), "dialog-nested");
        builder.AddComponentParameter(3, nameof(LyraButton.Variant), LyraButtonVariant.Secondary);
        builder.AddComponentParameter(4, nameof(LyraButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, OpenBlockingDialog));
        builder.AddComponentParameter(5, nameof(LyraButton.ChildContent), (RenderFragment)(content => content.AddContent(0, "Dialog with an enforced close")));
        builder.CloseComponent();
    };

    private void OpenBlockingDialog() => Overlays.OpenDialog(
        new LyraDialogRequest("Migration in progress", Paragraph("Neither the cross, nor Escape, nor the backdrop: only the dialog's own button closes it."))
        {
            Dismissible = false,
            FooterContent = builder =>
            {
                builder.OpenComponent<LyraButton>(0);
                builder.AddComponentParameter(1, nameof(LyraButton.Id), "dialog-blocking-done");
                builder.AddComponentParameter(2, nameof(LyraButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, CloseBlockingDialog));
                builder.AddComponentParameter(3, nameof(LyraButton.ChildContent), (RenderFragment)(content =>
                {
                    content.OpenComponent<LyraIcon>(0);
                    content.AddComponentParameter(1, nameof(LyraIcon.Name), LyraIconName.Check);
                    content.CloseComponent();
                    content.OpenElement(2, "span");
                    content.AddContent(3, "Finish");
                    content.CloseElement();
                }));
                builder.CloseComponent();
            }
        });

    private void CloseBlockingDialog()
    {
        Overlays.CloseDialog();
        LastOutcome = "Migration finished";
    }

    private static RenderFragment Paragraph(string text) => builder =>
    {
        builder.OpenElement(0, "p");
        builder.AddContent(1, text);
        builder.CloseElement();
    };

    /// <inheritdoc />
    public void Dispose()
    {
        Overlays.Dispose();
        GC.SuppressFinalize(this);
    }
}
