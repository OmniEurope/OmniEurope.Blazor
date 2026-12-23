namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The footer of a confirmation: the action, then cancelling in <see cref="LyraConfirmRequest.CancelVariant"/>,
/// each with an icon and a label. Internal and built in code, so the convention ships with the
/// service rather than as one more public component to place by hand. The action is disabled while the
/// request's <see cref="LyraConfirmRequest.CanConfirm"/> says no (or only told as unavailable, see
/// <see cref="LyraConfirmRequest.KeepsConfirmFocusable"/>), and the footer redraws when the request is refreshed.
/// </summary>
internal sealed class LyraConfirmFooter : LyraComponentBase, IDisposable
{
    private readonly ConfirmRequestRedraw _redraw;

    public LyraConfirmFooter()
    {
        _redraw = new ConfirmRequestRedraw(Redraw);
    }

    [Parameter, EditorRequired]
    public LyraConfirmRequest Request { get; set; } = default!;

    [Parameter, EditorRequired]
    public Action<bool> Close { get; set; } = default!;

    private string ConfirmText => string.IsNullOrWhiteSpace(Request.ConfirmText) ? Localize("ConfirmAction") : Request.ConfirmText;

    private string CancelText => string.IsNullOrWhiteSpace(Request.CancelText) ? Localize("Cancel") : Request.CancelText;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        _redraw.Follow(Request);
    }

    public void Dispose() => _redraw.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        Button(builder, 0, Request.ConfirmVariant, Request.ConfirmIcon, ConfirmText, "lyra-confirm__action", confirmed: true, Request.ConfirmIconContent);
        Button(builder, 10, Request.CancelVariant, LyraIconName.Close, CancelText, "lyra-confirm__cancel", confirmed: false);
    }

    private void Redraw() => _ = InvokeAsync(StateHasChanged);

    // The action is checked again when it is chosen, not only when it is drawn: a click that reaches the
    // button between a change of the host and the redraw must not answer true on a request that no longer allows it.
    private void Answer(bool confirmed)
    {
        if (confirmed && !Request.IsConfirmAllowed)
        {
            return;
        }

        Close(confirmed);
    }

    private void Button(RenderTreeBuilder builder, int sequence, LyraButtonVariant variant, LyraIconName icon, string text, string cssClass, bool confirmed, RenderFragment? iconContent = null)
    {
        builder.OpenComponent<LyraButton>(sequence);
        builder.AddComponentParameter(sequence + 1, nameof(LyraButton.Variant), variant);
        builder.AddComponentParameter(sequence + 2, nameof(LyraButton.Class), cssClass);
        builder.AddComponentParameter(sequence + 3, nameof(LyraButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(this, () => Answer(confirmed)));
        builder.AddComponentParameter(sequence + 4, nameof(LyraButton.Icon), (RenderFragment)(iconBuilder =>
        {
            if (iconContent is not null)
            {
                iconBuilder.AddContent(0, iconContent);
            }
            else
            {
                iconBuilder.OpenComponent<LyraIcon>(1);
                iconBuilder.AddComponentParameter(2, nameof(LyraIcon.Name), icon);
                iconBuilder.CloseComponent();
            }
        }));
        builder.AddComponentParameter(sequence + 5, nameof(LyraButton.ChildContent), (RenderFragment)(content =>
        {
            content.OpenElement(0, "span");
            content.AddContent(1, text);
            content.CloseElement();
        }));
        if (confirmed && Request.KeepsConfirmFocusable)
        {
            builder.AddComponentParameter(sequence + 7, "aria-disabled", Request.IsConfirmAllowed ? null : "true");
        }
        else if (confirmed)
        {
            builder.AddComponentParameter(sequence + 6, nameof(LyraButton.Disabled), !Request.IsConfirmAllowed);
        }

        builder.CloseComponent();
    }
}
