
namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The visual face of a <see cref="LyraHtmlEditor"/> as <c>lyra-html-editor.js</c> drives it: the module
/// and the script's reference to the editor, the mounting of the surface and the options pushed to it,
/// and every read or change made through the script. What the surface gives back is sanitised and
/// committed through the editor, so the history and <c>ValueChanged</c> stay the editor's.
/// </summary>
internal sealed class HtmlEditorVisualSurface(IHtmlEditorHost owner, IJSRuntime javaScript) : IAsyncDisposable
{
    private const string VisualModulePath = LyraModules.HtmlEditor;

    private IJSObjectReference? _module;
    private DotNetObjectReference<HtmlEditorInteropBridge>? _bridge;
    private string? _value;
    private int _rows;
    private bool _tracking;
    private HtmlEditorExtensionSet? _set;
    private bool _locked;
    private bool _readerEdit;

    /// <summary>
    /// Whether the script has mounted the surface: until then the surface is not editable, so nothing typed
    /// before the script took it over is overwritten by the mount and lost.
    /// </summary>
    internal bool SurfaceReady { get; private set; }

    /// <summary>Whether the surface is mounted, or being mounted.</summary>
    internal bool Mounted { get; private set; }

    private bool Ready => Mounted && _module is not null;

    private bool Visual => owner.CurrentMode == LyraHtmlEditorMode.Visual;

    /// <summary>Whether the surface is mounted, shown and open to changes.</summary>
    private bool Editable => !owner.IsLocked && Visual && Ready;

    /// <summary>
    /// What the surface script needs besides the rows: the classes it keeps while tidying (null
    /// for any), and whether a policy is in force, in which case a span carrying an allowed
    /// attribute is kept rather than unwrapped.
    /// </summary>
    private Dictionary<string, object?> Options
    {
        get
        {
            var set = owner.ExtensionSet;
            var options = new Dictionary<string, object?>(StringComparer.Ordinal) { ["rows"] = owner.Rows };
            if (set.Policy is not null)
            {
                options["policy"] = true;
                options["classes"] = LyraHtmlSanitizer.ClassesOf(set.Policy);
            }

            if (set.ShortcutKeys.Count > 0)
            {
                options["shortcuts"] = set.ShortcutKeys;
            }

            if (set.InlineElements.Count > 0)
            {
                options["inline"] = set.InlineElements.Select(element => element.Selector).ToArray();
            }

            if (set.ContextMenu.Count > 0)
            {
                options["menu"] = true;
            }

            if (set.Source.Any(extension => extension.SuggestsText))
            {
                options["suggest"] = true;
            }

            if (set.Proofreaders.Count > 0)
            {
                options["proofread"] = true;
            }

            if (owner.TracksSelection)
            {
                options["selection"] = true;
            }

            return options;
        }
    }

    /// <summary>
    /// Mounts the surface with the sanitised value, or pushes to it a value or options that changed
    /// since, and asks the proofreading again when the editor was just unlocked. Called after each
    /// render of the visual face.
    /// </summary>
    internal async Task SyncAsync()
    {
        if (!Mounted)
        {
            // Claimed before the first await: a render arriving while the module loads must not
            // mount the surface a second time.
            Mounted = true;
            _rows = owner.Rows;
            if (_module is null)
            {
                // An editor disposed while the import was pending releases the module on arrival and mounts nothing.
                _module = await LyraScriptModule.ImportAsync(javaScript, VisualModulePath, () => owner.IsDisposed);
                if (_module is null)
                {
                    Mounted = false;
                    return;
                }
            }

            _bridge ??= DotNetObjectReference.Create(new HtmlEditorInteropBridge(owner));
            _value = owner.EditorValue;
            _tracking = owner.TracksSelection;
            _set = owner.ExtensionSet;
            _locked = owner.IsLocked;
            await owner.Late.ShowAsync(async _ =>
                await _module.InvokeVoidAsync("mount", owner.SurfaceElement, _bridge, owner.Clean(owner.EditorValue), Options, !owner.IsLocked, owner.SurfaceElement.Id));
            // The script opened the surface and set data-lyra-ready at the end of its mount; the next render
            // writes the same attributes, so Blazor and the script agree without a render of its own.
            SurfaceReady = Mounted;
        }
        else if (_module is not null)
        {
            // A value that changed and came back is shown again too: the surface may hold what was typed over it meanwhile.
            if (owner.Late.ToShow || !LateInput.SameText(owner.EditorValue, _value))
            {
                _value = owner.EditorValue;
                var clean = owner.Clean(owner.EditorValue);
                var readerEdit = _readerEdit;
                _readerEdit = false;
                await owner.Late.ShowAsync(async answered => await (answered is not null
                    // An older text is told by being the value itself: sanitised as it is.
                    ? _module.InvokeVoidAsync("setHtml", owner.SurfaceElement, clean, readerEdit, LateInput.SameText(answered, _value) ? clean : answered)
                    : readerEdit
                        ? _module.InvokeVoidAsync("setHtml", owner.SurfaceElement, clean, true)
                        : _module.InvokeVoidAsync("setHtml", owner.SurfaceElement, clean)));
            }

            // The policy belongs to the extension set: the same set is the same policy.
            if (_rows != owner.Rows || _tracking != owner.TracksSelection || !ReferenceEquals(_set, owner.ExtensionSet))
            {
                _rows = owner.Rows;
                _tracking = owner.TracksSelection;
                _set = owner.ExtensionSet;
                await _module.InvokeVoidAsync("configure", owner.SurfaceElement, Options);
            }

            // A locked editor answers the proofreading script "nothing checked", which it keeps no answer
            // for: once unlocked, its blocks are asked again now rather than at the next keystroke.
            if (_locked != owner.IsLocked)
            {
                _locked = owner.IsLocked;
                if (!_locked)
                {
                    await _module.InvokeVoidAsync("proofreadRecheck", owner.SurfaceElement);
                }
            }
        }
    }

    /// <summary>What the surface reported was typed, pasted or dropped; ignored in the source face, and once a lock is complete.</summary>
    internal Task TakeInputAsync(string html)
    {
        if (!owner.TakesInput || !Visual)
        {
            return Task.CompletedTask;
        }

        return CommitResultAsync(html);
    }

    /// <summary>Runs an action of the surface script and commits the document it returns, if any.</summary>
    internal async Task ExecuteAsync(string action, string? argument)
    {
        if (!Ready)
        {
            return;
        }

        var html = await _module!.InvokeAsync<string?>("exec", owner.SurfaceElement, action, argument);
        if (html is not null)
        {
            await CommitResultAsync(html);
        }
    }

    /// <summary>The next value pushed to the surface comes from the reader (undo, redo, a command of the host).</summary>
    internal void MarkReaderEdit() => _readerEdit = true;

    /// <summary>
    /// Takes in what was typed in the visual surface and not yet reported, so a command, the history
    /// or a mode switch never acts on a value a quarter of a second old.
    /// </summary>
    internal async Task CaptureAsync()
    {
        if (!Visual || !Ready)
        {
            return;
        }

        var html = await _module!.InvokeAsync<string?>("read", owner.SurfaceElement);
        if (html is not null)
        {
            await CommitResultAsync(html);
        }
    }

    /// <summary>
    /// Takes in a surface the host changed through its own script: read, sanitised, committed, and
    /// redrawn after the next render when the sanitiser removed something.
    /// </summary>
    internal async Task CommitSurfaceAsync()
    {
        if (!owner.TakesInput || !Visual || !Ready)
        {
            return;
        }

        var html = await _module!.InvokeAsync<string?>("read", owner.SurfaceElement);
        if (html is null)
        {
            return;
        }

        var clean = owner.Clean(html);
        // A surface that differs from its sanitised value is redrawn after the next render.
        if (!owner.Late.Replacing)
        {
            _value = html;
        }

        await owner.CommitAsync(clean, html);
        if (!string.Equals(clean, html, StringComparison.Ordinal))
        {
            owner.Rerender();
        }
    }

    /// <summary>Replaces the closest element matching the selector around the caret; false when there is none.</summary>
    internal async Task<bool> ReplaceClosestAsync(string selector, string html)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(selector);
        if (!Editable)
        {
            return false;
        }

        await CaptureAsync();
        var result = await _module!.InvokeAsync<string?>("replaceClosest", owner.SurfaceElement, selector, owner.Clean(html));
        if (result is null)
        {
            return false;
        }

        await CommitResultAsync(result);
        return true;
    }

    /// <summary>Replaces the inline element last activated by a click.</summary>
    internal Task ReplaceActivatedAsync(string html) => ChangeActivatedAsync("replaceActivated", () => owner.Clean(html));

    /// <summary>Sets the text of the inline element last activated by a click.</summary>
    internal Task SetActivatedTextAsync(string text) => ChangeActivatedAsync("setActivatedText", () => text ?? string.Empty);

    private async Task ChangeActivatedAsync(string function, Func<string> argument)
    {
        if (!Editable)
        {
            return;
        }

        await CaptureAsync();
        var result = await _module!.InvokeAsync<string?>(function, owner.SurfaceElement, argument());
        if (result is not null)
        {
            await CommitResultAsync(result);
        }
    }

    /// <summary>The sanitised document before and after the caret; the whole value before it outside the visual face.</summary>
    internal async Task<LyraHtmlCaretSplit> GetHtmlAroundCaretAsync()
    {
        if (!Visual || !Ready)
        {
            return new(owner.CurrentHtml, string.Empty);
        }

        var json = await _module!.InvokeAsync<string?>("aroundCaret", owner.SurfaceElement);
        if (string.IsNullOrEmpty(json))
        {
            return new(owner.CurrentHtml, string.Empty);
        }

        using var parts = System.Text.Json.JsonDocument.Parse(json);
        return new(owner.Clean(parts.RootElement.GetProperty("before").GetString()), owner.Clean(parts.RootElement.GetProperty("after").GetString()));
    }

    /// <summary>The text selected in the surface; empty outside the visual face.</summary>
    internal async Task<string> GetSelectedTextAsync() =>
        Visual && Ready
            ? await _module!.InvokeAsync<string?>("selectedText", owner.SurfaceElement) ?? string.Empty
            : string.Empty;

    /// <summary>Inserts text at the caret; nothing outside the visual face.</summary>
    internal Task InsertTextAsync(string text) =>
        string.IsNullOrEmpty(text) || !Visual
            ? Task.CompletedTask
            : ExecuteAsync("inserttext", text);

    /// <summary>A correction replaces the flagged passage the context menu was opened on.</summary>
    internal async Task ProofreadReplaceAsync(string text)
    {
        if (Editable)
        {
            await _module!.InvokeVoidAsync("proofreadReplace", owner.SurfaceElement, text);
        }
    }

    /// <summary>The flagged passage the context menu was opened on is no longer underlined.</summary>
    internal async Task ProofreadIgnoreAsync()
    {
        if (Ready)
        {
            await _module!.InvokeVoidAsync("proofreadIgnore", owner.SurfaceElement);
        }
    }

    /// <summary>Every block is checked again (a proofreader's word lists changed).</summary>
    internal async Task ProofreadRecheckAsync()
    {
        if (Ready)
        {
            await _module!.InvokeVoidAsync("proofreadRecheck", owner.SurfaceElement);
        }
    }

    /// <summary>Puts back the selection the context menu was opened on.</summary>
    internal async Task RestoreMenuSelectionAsync()
    {
        if (Ready)
        {
            await _module!.InvokeVoidAsync("restoreMenuSelection", owner.SurfaceElement);
        }
    }

    /// <summary>Releases the surface when the editor leaves the visual face, and takes in what was typed since the last report.</summary>
    internal async Task UnmountAsync()
    {
        if (Ready)
        {
            Mounted = false;
            if (await ReleaseSurfaceAsync() is { } pending)
            {
                await TakeInputAsync(pending);
            }
        }

        SurfaceReady = false;
        Mounted = false;
    }

    /// <summary>
    /// Disposes the surface, hands what was typed in it and not reported yet to the editor, then releases the
    /// module and the script's reference to the editor. A lost circuit is ignored: the text went with the page. The
    /// disposal of the editor sets the limit: a text given later is still taken.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            string? pending = null;
            if (Ready)
            {
                // A lost circuit ends the call here: the circuit is already gone, and the listeners with it.
                _ = await ScriptCall.ReleaseToEndAsync(async () => pending = await ReleaseSurfaceAsync());
            }

            // Outside the release, which ignores the end of the page: a failure of the host's own callback is not one.
            if (pending is not null)
            {
                await LateInput.GuardAsync(owner.Logger, () => owner.HandleVisualInputAsync(pending));
            }
        }
        finally
        {
            if (_module is not null)
            {
                _ = await ScriptCall.ReleaseToEndAsync(() => _module.DisposeAsync().AsTask());
            }

            _bridge?.Dispose();
        }
    }

    // The key is the id Blazor gave the element at its render: it still names the surface once it left the page.
    private async Task<string?> ReleaseSurfaceAsync() =>
        await _module!.InvokeAsync<string?>("dispose", owner.SurfaceElement, owner.SurfaceElement.Id);

    private Task CommitResultAsync(string html)
    {
        var clean = owner.Clean(html);
        // A text typed over a value the page changed since is not taken: the surface shows the new one.
        if (!owner.Late.Replacing)
        {
            _value = clean;
        }

        return owner.CommitAsync(clean, html);
    }
}
