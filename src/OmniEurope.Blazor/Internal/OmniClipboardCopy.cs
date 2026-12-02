namespace OmniEurope.Blazor.Components;

/// <summary>
/// The copy button behaviour shared by the code components: puts a text on the clipboard through
/// <c>omniInterop.js</c>, remembers whether it worked for as long as the feedback lasts, then asks
/// its owner to redraw the idle button.
/// </summary>
internal sealed class OmniClipboardCopy(IJSRuntime javaScript, Func<Task> redraw) : IAsyncDisposable
{
    private const string InteropModulePath = OmniModules.Interop;

    private IJSObjectReference? _module;
    private CancellationTokenSource? _feedback;
    private bool _disposed;

    /// <summary>The outcome of the last copy while its feedback lasts; null when idle.</summary>
    internal bool? Result { get; private set; }

    /// <summary>
    /// The resource key of what the copy button says: "copy" while idle, then "copied" or "copy
    /// failed" for as long as the feedback lasts. The same words name the button and fill the live region.
    /// </summary>
    internal static string LabelKey(bool? result) => result switch
    {
        true => "CodeBlockCopied",
        false => "CodeBlockCopyFailed",
        null => "CodeBlockCopy"
    };

    /// <summary>The resource key the live region announces after a copy; null while idle, so it stays silent.</summary>
    internal static string? AnnouncementKey(bool? result) => result is null ? null : LabelKey(result);

    /// <summary>
    /// A component's copy action: copies <paramref name="text"/>, lets the owner re-render with the
    /// feedback, then raises <paramref name="onCopy"/> with the outcome, which it returns.
    /// </summary>
    internal async Task<bool> CopyAndNotifyAsync(string text, TimeSpan feedbackDuration, TimeProvider timeProvider, Action render, EventCallback<bool> onCopy)
    {
        var copied = await CopyAsync(text, feedbackDuration, timeProvider);
        render();
        await onCopy.InvokeAsync(copied);
        return copied;
    }

    /// <summary>Releases <paramref name="clipboard"/> when a copy created it; nothing otherwise.</summary>
    internal static async ValueTask DisposeIfCreatedAsync(OmniClipboardCopy? clipboard)
    {
        if (clipboard is not null)
        {
            await clipboard.DisposeAsync();
        }
    }

    /// <summary>Copies <paramref name="text"/>; true when the clipboard accepted it.</summary>
    internal async Task<bool> CopyAsync(string text, TimeSpan feedbackDuration, TimeProvider timeProvider)
    {
        bool copied;
        try
        {
            if (_module is null)
            {
                var module = await OmniScriptModule.ImportAsync(javaScript, InteropModulePath);
                if (_disposed)
                {
                    // The owner left the page during the import: copy nothing, release the module.
                    await ReleaseAsync(module);
                    return false;
                }

                _module = module;
            }

            copied = await _module.InvokeAsync<bool>("copyText", text);
        }
        catch (JSException)
        {
            copied = false;
        }

        Result = copied;
        _ = ClearLaterAsync(feedbackDuration, timeProvider);
        return copied;
    }

    /// <summary>Goes back to idle once the feedback has been seen; a new copy restarts the wait.</summary>
    private async Task ClearLaterAsync(TimeSpan duration, TimeProvider timeProvider)
    {
        _feedback?.Cancel();
        _feedback?.Dispose();
        _feedback = new CancellationTokenSource();
        var token = _feedback.Token;
        try
        {
            await Task.Delay(duration, timeProvider, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!_disposed)
        {
            Result = null;
            await redraw();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _feedback?.Cancel();
        _feedback?.Dispose();
        if (_module is not null)
        {
            await ReleaseAsync(_module);
        }
    }

    private static async Task ReleaseAsync(IJSObjectReference module)
    {
        // A lost circuit takes the page with it: there is nothing left to do.
        _ = await ScriptCall.ReleaseAsync(async () =>
        {
            await module.DisposeAsync();
        });
    }
}
