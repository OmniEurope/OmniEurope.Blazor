namespace OmniEurope.Blazor.Components;

/// <summary>
/// A form over a model or an edit context: validation, focus on the first invalid field after an invalid
/// submit and, on request, a guard against leaving with unsaved changes. The <c>form</c> element carries
/// <see cref="OmniComponentBase.Id"/>, <see cref="OmniComponentBase.Class"/> and the additional
/// attributes.
/// </summary>
/// <typeparam name="TModel">The type of the edited model.</typeparam>
public partial class OmniTemplateForm<TModel>
where TModel : class
{
    private EditContext? _resolvedEditContext;
    private EditContext? _trackedEditContext;
    private readonly FormSnapshot _snapshot = new();
    private bool _snapshotTaken;
    private bool _submitting;
    private TModel? _lastModel;
    private ElementReference _formRoot;
    private IJSObjectReference? _module;
    private bool _disposed;

    /// <summary>The edited model; give it or <see cref="EditContext"/>, not both.</summary>
    [Parameter]
    public TModel? Model { get; set; }

    /// <summary>The edit context of the form; give it or <see cref="Model"/>, not both.</summary>
    [Parameter]
    public EditContext? EditContext { get; set; }

    /// <summary>The fields, given the edit context.</summary>
    [Parameter, EditorRequired]
    public RenderFragment<EditContext> ChildContent { get; set; } = default!;

    /// <summary>Raised by a submit that passes validation.</summary>
    [Parameter]
    public EventCallback<EditContext> OnValidSubmit { get; set; }

    /// <summary>Raised by a submit that fails validation, before the focus moves to the first invalid field.</summary>
    [Parameter]
    public EventCallback<EditContext> OnInvalidSubmit { get; set; }

    /// <summary>The name of the form for static server rendering (<see cref="EditForm.FormName"/>).</summary>
    [Parameter]
    public string? FormName { get; set; }

    /// <summary>Moves the focus to the first invalid field after an invalid submit; on by default.</summary>
    [Parameter]
    public bool FocusOnFirstInvalid { get; set; } = true;

    /// <summary>
    /// Whether leaving the page once a field has changed asks first (<see cref="OmniUnsavedChangesGuard"/>):
    /// a navigation inside the application waits for a confirmation, and closing or reloading the tab
    /// raises the browser's question. Off by default, opt-in: a page that already guards its changes
    /// would otherwise ask twice. A valid submit counts as saved: the question stops until a field
    /// changes again, and a navigation the submit handler starts is never held. A field brought back to
    /// the value it had when the form started (or was last saved) no longer counts: typing then erasing
    /// leaves the form unmodified. A form kept in a hidden tab panel (<see cref="OmniTabsItem"/> keeps a
    /// visited panel) still guards its changes, which are still unsaved.
    /// </summary>
    [Parameter]
    public bool GuardUnsavedChanges { get; set; }

    /// <summary>Refuses zero or two sources, and starts tracking the changes of a new edit context.</summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if ((Model is null) == (EditContext is null))
        {
            throw new InvalidOperationException("OmniTemplateForm requires exactly one of Model or EditContext.");
        }

        if (EditContext is not null)
        {
            _resolvedEditContext = EditContext;
            _lastModel = null;
        }
        else if (!ReferenceEquals(Model, _lastModel))
        {
            _lastModel = Model;
            _resolvedEditContext = new EditContext(Model!);
        }

        Track(_resolvedEditContext);
        SyncSnapshot();
    }

    // The values of the model are read (by reflection) only for a form that guards its changes: a form that
    // does not never pays for it. The record starts when the guard is turned on, and ends when it is turned off.
    private void SyncSnapshot()
    {
        if (GuardUnsavedChanges && !_snapshotTaken && _trackedEditContext is not null)
        {
            _snapshot.Take(_trackedEditContext.Model);
            _snapshotTaken = true;
        }
        else if (!GuardUnsavedChanges && _snapshotTaken)
        {
            _snapshot.Take(null);
            _snapshotTaken = false;
        }
    }

    // A new edit context is a new form: it starts clean, and only its own changes count, measured against
    // the values its model holds now.
    private void Track(EditContext? context)
    {
        if (ReferenceEquals(context, _trackedEditContext))
        {
            return;
        }

        if (_trackedEditContext is not null)
        {
            _trackedEditContext.OnFieldChanged -= HandleFieldChanged;
        }

        _trackedEditContext = context;
        _snapshot.Take(null);
        _snapshotTaken = false;
        if (context is not null)
        {
            context.OnFieldChanged += HandleFieldChanged;
        }
    }

    private void HandleFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        if (_snapshotTaken && _snapshot.Update(args.FieldIdentifier))
        {
            StateHasChanged();
        }
    }

    private async Task HandleValidSubmitAsync(EditContext context)
    {
        // The guard reads what it was last rendered with: render it released before the handler runs,
        // so a save that navigates away is never held by its own form. The EventCallback of this component
        // renders it at the first await, which the yield makes certain to be reached before the handler.
        _submitting = true;
        await Task.Yield();
        try
        {
            await OnValidSubmit.InvokeAsync(context);
            if (_snapshotTaken)
            {
                _snapshot.Take(context.Model);
            }
        }
        finally
        {
            _submitting = false;
        }
    }

    private async Task HandleInvalidSubmitAsync(EditContext context)
    {
        await OnInvalidSubmit.InvokeAsync(context);
        // A statically rendered form (a sign-in page posted without a circuit) has no script to call:
        // the interop would throw and turn a validation message into a server error.
        if (FocusOnFirstInvalid && RendererInfo.IsInteractive)
        {
            try
            {
                var outcome = await ScriptCall.RunAsync(async () =>
                {
                    // Removed while the script loaded: the loader released it on arrival, nothing is focused.
                    _module ??= await OmniScriptModule.ImportAsync(JavaScript, OmniModules.Interop, () => _disposed);
                    if (_module is null)
                    {
                        return;
                    }

                    await _module.InvokeVoidAsync("focusFirstInvalid", _formRoot);
                });
                if (outcome == ScriptCallOutcome.PageGone)
                {
                    Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(Logger, "Unable to focus the first invalid form control: the circuit is gone.");
                }
            }
            catch (Exception exception) when (exception is JSException or TaskCanceledException)
            {
                Microsoft.Extensions.Logging.LoggerExtensions.LogDebug(Logger, exception, "Unable to focus the first invalid form control.");
            }
        }
    }

    /// <summary>Stops tracking the edit context and releases the focus script.</summary>
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        Track(null);
        if (_module is { } module)
        {
            // A lost circuit already took the module with it: nothing is left to release.
            _ = await ScriptCall.ReleaseAsync(() => module.DisposeAsync().AsTask());
        }
    }
}
