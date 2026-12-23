namespace LyraEuropa.Blazor.Components.Journal;

/// <summary>
/// What the page shows in the dialog of its rules: the content of the host, then the rules of the source on screen.
/// A dialog keeps the parameters it was opened with; this one follows the page, whose source the host may change from
/// its own content.
/// </summary>
internal sealed class JournalRulesDialog : LyraComponentBase, IDisposable
{
    /// <summary>The page the dialog belongs to.</summary>
    [Parameter, EditorRequired]
    public LyraSystemJournalPage Page { get; set; } = default!;

    /// <summary>The text the form opens with; null for none.</summary>
    [Parameter]
    public string? InitialPattern { get; set; }

    public void Dispose() => Page.RulesChanged -= Redraw;

    protected override void OnInitialized() => Page.RulesChanged += Redraw;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "lyra-journal-rules");
        builder.AddContent(2, Page.RulesContent);
        if (Page.Capabilities is { Rules: false })
        {
            builder.OpenComponent<LyraAlert>(3);
            builder.AddComponentParameter(4, nameof(LyraAlert.ChildContent), (RenderFragment)(content =>
                content.AddContent(0, Localize(JournalWords.FailureKey(new LyraJournalException(LyraJournalError.Unsupported))))));
            builder.CloseComponent();
        }
        else if (Page.Capabilities is { } capabilities)
        {
            var source = Page.Source;
            builder.OpenComponent<LyraJournalRules>(5);
            builder.AddComponentParameter(6, nameof(LyraJournalRules.Source), source);
            builder.AddComponentParameter(7, nameof(LyraJournalRules.Capabilities), capabilities);
            builder.AddComponentParameter(8, nameof(LyraJournalRules.InitialPattern), InitialPattern);
            builder.AddComponentParameter(9, nameof(LyraJournalRules.OnChanged), EventCallback.Factory.Create(Page, () => Page.RereadAsync(source)));
            builder.CloseComponent();
        }

        builder.CloseElement();
    }

    private void Redraw() => _ = InvokeAsync(StateHasChanged);
}
