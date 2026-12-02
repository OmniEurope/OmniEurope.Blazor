namespace OmniEurope.Blazor.Components;

/// <summary>
/// A segmented choice: the options side by side as a radio group of buttons, the selected one
/// highlighted. Too wide for its place, the bar scrolls sideways under a chevron on each side.
/// </summary>
/// <typeparam name="TValue">The type of the value.</typeparam>
public partial class OmniSelectBar<TValue>
{
    private ElementReference _strip;
    private IJSObjectReference? _module;
    private bool _disposed;

    /// <summary>The options, in order; a disabled option is shown but cannot be picked.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<OmniOption<TValue>> Options { get; set; } = Array.Empty<OmniOption<TValue>>();

    /// <summary>
    /// Accessible name of the radio group (<c>aria-label</c>). Null names it by the label of an enclosing
    /// <see cref="OmniFormField"/> whose <c>For</c> is <see cref="OmniInputBase{TValue}.Id"/>
    /// (<c>aria-labelledby</c>), else leaves it unnamed.
    /// </summary>
    [Parameter]
    public string? Label { get; set; }

    /// <summary>Whether every option is disabled. Off by default.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Whether the choice can be read and the bar focused but not changed: a click or a key leaves the
    /// value as it is, and the bar is not dimmed. Off by default.
    /// </summary>
    [Parameter]
    public bool ReadOnly { get; set; }

    /// <summary>The icon before an option's text (a sun, a moon, a screen), usually an <see cref="OmniIcon"/> for the option's value; none when null.</summary>
    [Parameter]
    public RenderFragment<TValue>? IconTemplate { get; set; }

    private bool IsSelected(TValue value) => EqualityComparer<TValue>.Default.Equals(CurrentValue, value);

    private bool CanPick(OmniOption<TValue> option) => !Disabled && !option.Disabled;

    /// <summary>The one option Tab reaches: the chosen one when it can be picked, else the first that can.</summary>
    private OmniOption<TValue>? TabStop =>
        Options.FirstOrDefault(option => CanPick(option) && IsSelected(option.Value)) ?? Options.FirstOrDefault(CanPick);

    private void SelectOption(OmniOption<TValue> option)
    {
        if (CanPick(option) && !ReadOnly)
        {
            CurrentValue = option.Value;
        }
    }

    /// <summary>Never parses: the bar sets its value from the option picked, never from text.</summary>
    /// <param name="value">The text, ignored.</param>
    /// <param name="result">Always the default value.</param>
    /// <param name="validationErrorMessage">The localized "invalid selection" message.</param>
    /// <returns>Always false.</returns>
    protected override bool TryParseValueFromString(string? value, out TValue result, out string validationErrorMessage)
    {
        result = default!;
        validationErrorMessage = Localize("SelectBarInvalid");
        return false;
    }

    /// <summary>
    /// The chevrons follow the scroll position, which only the browser knows: the shared overflow
    /// script owns them, as it does a tab strip's; the arrows of the radio group are the page keys the
    /// same module turns on when it loads. A lost circuit is ignored.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.RunAsync(async () =>
            {
                // Removed while the script loaded: DisposeAsync had no module to release yet, so the loader
                // released it on arrival, and no strip is configured once the bar has left the page.
                var module = await OmniScriptModule.ImportAsync(JavaScript, OmniModules.Focus, () => _disposed);
                if (module is null)
                {
                    return;
                }

                _module = module;
                await _module.InvokeVoidAsync("configureSelectBarOverflow", _strip);
            });
        }
    }

    /// <summary>Releases the form subscription, detaches the overflow script and releases its module; a lost circuit is ignored.</summary>
    /// <returns>A task that completes once the script is released.</returns>
    public async ValueTask DisposeAsync()
    {
        // Blazor calls only DisposeAsync on a component that has both: the form subscription of
        // InputBase is released through its own Dispose.
        ((IDisposable)this).Dispose();
        _disposed = true;
        if (_module is not null)
        {
            // A lost circuit takes the page with it: there is nothing left to do.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _module.InvokeVoidAsync("disposeTabsOverflow", _strip);
                await _module.DisposeAsync();
            });
        }

        GC.SuppressFinalize(this);
    }
}
