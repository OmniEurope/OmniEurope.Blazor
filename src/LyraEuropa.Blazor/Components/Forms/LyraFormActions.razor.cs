namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The row of a form's actions, placed inside the form so its submit button submits it: aligned to the
/// end like a dialog footer, the main action first and the dismiss after it, as in every dialog footer and
/// in <see cref="LyraOverlayService.ConfirmAsync"/>, wrapping under a narrow width. In an
/// <see cref="LyraLoginShell"/>, the sign-in button goes here, at the end of the host's form.
/// </summary>
public partial class LyraFormActions
{
    /// <summary>The buttons, the main action first, then the dismiss (Annuler). Required.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }
}
