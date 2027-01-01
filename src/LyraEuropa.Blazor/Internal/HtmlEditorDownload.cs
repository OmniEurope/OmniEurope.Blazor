namespace LyraEuropa.Blazor.Components;

/// <summary>The downloads of a <see cref="LyraHtmlEditor"/>: its script, imported at the first one, and the name of the file.</summary>
internal sealed class HtmlEditorDownload(IJSRuntime javaScript, Func<bool> isDisposed) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    /// <summary>Has the browser save the content; nothing once the editor is removed.</summary>
    /// <param name="fileName">The name of the file without its extension; "document" when blank.</param>
    /// <param name="extension">The extension, with its dot.</param>
    /// <param name="mimeType">The type of the content.</param>
    /// <param name="content">The content.</param>
    internal async Task RunAsync(string? fileName, string extension, string mimeType, string content)
    {
        _module ??= await LyraScriptModule.ImportAsync(javaScript, LyraModules.DocumentEditor, isDisposed);
        if (_module is null)
        {
            return;
        }

        var name = string.IsNullOrWhiteSpace(fileName) ? "document" : fileName.Trim();
        await _module.InvokeVoidAsync("download", name + extension, mimeType, content);
    }

    /// <summary>Releases the script; a lost circuit is ignored: the module went with it.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_module is { } module)
        {
            _ = await ScriptCall.ReleaseAsync(() => module.DisposeAsync().AsTask());
        }
    }
}
