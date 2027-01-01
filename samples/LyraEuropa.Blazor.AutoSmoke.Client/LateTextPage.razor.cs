using System.Linq.Expressions;
using LyraEuropa.Blazor.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace LyraEuropa.Blazor.AutoSmoke.Client;

/// <summary>
/// The page eng/Test-LateTextProbe.mjs types in: two records, one editor for the one the address names, and the
/// ways a host binds it. The probe leaves, locks, removes or saves while the last keys are still in the script of the
/// editor, and reads in which record they ended and how many times they were given.
/// </summary>
public partial class LateTextPage
{
    private Entry _first = new("");
    private Entry _second = new("");
    private Frozen _frozen = new("", 0);
    private Valued _valued;
    private string _text = "";
    private string? _shownRun;
    private bool _readOnly;
    private bool _disabled;
    private bool _removed;
    private DynamicComponent? _editor;
    private int _shownId;
    private int _mounts;
    private int _writes;
    private int _repeats;
    private string? _lastWrite;
    private int _beats;
    private string? _saved;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    /// <summary>server or webassembly: read by the application page, which gives this page its render mode.</summary>
    [Parameter]
    public string Host { get; set; } = "";

    /// <summary>visual, source, code, diff or mail.</summary>
    [Parameter]
    public string Editor { get; set; } = "";

    /// <summary>
    /// page (a member of this page), current (<c>Current.Text</c>), captured (<c>edited.Text</c>), throws (the same, with a
    /// callback that refuses the last words), immutable (a record replaced by a copy on each change) or struct (another object
    /// each time it is read; the fields of Blazor refuse one in their expression, so theirs names a copy of it).
    /// </summary>
    [Parameter]
    public string Binding { get; set; } = "";

    [Parameter]
    public int Id { get; set; }

    /// <summary>Starts again with new records and an open editor when it changes.</summary>
    [SupplyParameterFromQuery]
    public string? Run { get; set; }

    /// <summary>Gives both records the same text.</summary>
    [SupplyParameterFromQuery]
    public bool Same { get; set; }

    /// <summary>Shows the record 1 without an editor.</summary>
    [SupplyParameterFromQuery]
    public bool Reading { get; set; }

    /// <summary>Keeps the same editor from one record to the next, without a key.</summary>
    [SupplyParameterFromQuery]
    public bool Kept { get; set; }

    /// <summary>Starts the record 2, in all its forms, with an empty text.</summary>
    [SupplyParameterFromQuery]
    public bool Empty { get; set; }

    /// <summary>
    /// How long the server takes to answer a Ctrl+S, in milliseconds: the page then shows its answer, the same record in a new
    /// object. 0 for a save without an answer.
    /// </summary>
    [SupplyParameterFromQuery]
    public int Answer { get; set; }

    /// <summary>Whether the answer of the server is the text it received with an upper case letter and a final new line.</summary>
    [SupplyParameterFromQuery]
    public bool Corrects { get; set; }

    private string SecondText => Binding switch
    {
        "immutable" => _frozen.Text,
        "struct" => _valued.Text,
        _ => _second.Text
    };

    private Entry ValuedCopy => new(_valued.Text);

    private Entry Current => _shownId == 1 ? _first : _second;

    private bool ShowsEditor => !_removed && !(Reading && _shownId == 1);

    private string Shown => $"{Run}/{Editor}/{Binding}/{Id}";

    private Type EditorType => Editor switch
    {
        "code" => typeof(LyraCodeEditor),
        "diff" => typeof(LyraDiffViewer),
        "mail" => typeof(LyraMailTemplateEditor),
        _ => typeof(LyraHtmlEditor)
    };

    protected override void OnParametersSet()
    {
        if (_shownRun != Run)
        {
            _shownRun = Run;
            (_first, _second) = (new(TextOf(Same ? "two" : "one")), new(Empty ? "" : TextOf("two")));
            _frozen = new(_second.Text, 0);
            _valued = new() { Text = _second.Text };
            (_readOnly, _disabled, _removed) = (false, false, false);
            (_writes, _repeats, _lastWrite, _saved) = (0, 0, null, null);
        }

        Open(Id);
    }

    private void Open(int id)
    {
        _shownId = id;
        _text = Current.Text;
    }

    private string TextOf(string word) => Editor is "code" or "diff" ? word : $"<p>{word}</p>";

    private Dictionary<string, object> ParametersFor(Entry edited)
    {
        (string text, Expression<Func<string>> field, Action<string> write) = Binding switch
        {
            "page" => (_text, () => _text, value => Current.Text = _text = value),
            "current" => (Current.Text, () => Current.Text, value => Current.Text = value),
            "immutable" => (_frozen.Text, () => _frozen.Text, value => _frozen = _frozen with { Text = value }),
            "struct" when Editor is "diff" or "mail" => (_valued.Text, () => _valued.Text, value => _valued.Text = value),
            "struct" => (_valued.Text, () => ValuedCopy.Text, value => _valued.Text = value),
            _ => (edited.Text, (Expression<Func<string>>)(() => edited.Text), (Action<string>)(value => edited.Text = value))
        };
        var name = Editor == "diff" ? "Modified" : "Value";
        var parameters = new Dictionary<string, object>
        {
            [name] = text,
            [name + "Changed"] = EventCallback.Factory.Create<string>(this, value =>
            {
                var last = value.Contains("twoabc", StringComparison.Ordinal);
                if (last && Binding == "throws")
                {
                    throw new InvalidOperationException("the record of the page is gone");
                }

                _writes += last ? 1 : 0;
                _repeats += value == _lastWrite ? 1 : 0;
                _lastWrite = value;
                write(value);
            }),
            [name + "Expression"] = field,
            ["ReadOnly"] = _readOnly,
            ["Disabled"] = _disabled
        };
        if (Editor == "source")
        {
            parameters["Mode"] = LyraHtmlEditorMode.Source;
        }

        return parameters;
    }

    // An input event of a field, raised by the probe: no press nor key of the reader comes with it.
    private async Task ActAsync(ChangeEventArgs args)
    {
        switch (args.Value as string)
        {
            case "read-only":
                _readOnly = true;
                break;
            case "disable":
                _disabled = true;
                break;
            case "remove":
                _removed = true;
                break;
            case "navigate":
                Navigation.NavigateTo(Navigation.Uri.Replace("/2?", "/1?", StringComparison.Ordinal));
                break;
            case "next":
                Open(1);
                break;
            case "mount-again":
                _mounts++;
                break;
            case "commit-mount-again":
                await CommitAsync();
                _mounts++;
                break;
            case "stamp":
                _frozen = _frozen with { Stamp = _frozen.Stamp + 1 };
                break;
            case "beat":
                _beats++;
                break;
            case "lock-remove":
                _readOnly = true;
                await Task.Yield();
                _removed = true;
                break;
        }
    }

    private Task CommitAsync() => _editor?.Instance switch
    {
        LyraHtmlEditor html => html.CommitDomAsync(),
        LyraMailTemplateEditor mail => mail.CommitDomAsync(),
        LyraCodeEditor code => code.CommitDomAsync(),
        LyraDiffViewer diff => diff.CommitDomAsync(),
        _ => Task.CompletedTask
    };

    private async Task SaveOnShortcut(KeyboardEventArgs args)
    {
        if (args is not { CtrlKey: true, Key: "s" })
        {
            return;
        }

        _saved = Current.Text;
        if (Answer > 0)
        {
            var (id, answer) = (_shownId, new Entry(Corrects ? _saved.Replace("two", "Two", StringComparison.Ordinal) + "\n" : new string([.. _saved])));
            await Task.Delay(Answer);
            (_first, _second) = id == 1 ? (answer, _second) : (_first, answer);
            Open(_shownId);
        }
    }

    private sealed record Frozen(string Text, int Stamp);

    private struct Valued
    {
        public string Text { get; set; }
    }

    private sealed class Entry(string text)
    {
        public string Text { get; set; } = text;
    }
}
