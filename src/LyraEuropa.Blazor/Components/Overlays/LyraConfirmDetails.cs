namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What the host asks of the user under the question of a confirmation (<see cref="LyraConfirmRequest.Details"/>):
/// drawn in a block of its own, and drawn again when the request is refreshed. Internal and built in code,
/// like <see cref="LyraConfirmFooter"/>. It reads nothing of the content it holds.
/// </summary>
internal sealed class LyraConfirmDetails : LyraComponentBase, IDisposable
{
    private readonly ConfirmRequestRedraw _redraw;

    public LyraConfirmDetails()
    {
        _redraw = new ConfirmRequestRedraw(Redraw);
    }

    [Parameter, EditorRequired]
    public LyraConfirmRequest Request { get; set; } = default!;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        _redraw.Follow(Request);
    }

    public void Dispose() => _redraw.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "lyra-confirm__details");
        builder.AddContent(2, Request.Details);
        builder.CloseElement();
    }

    private void Redraw() => _ = InvokeAsync(StateHasChanged);
}
