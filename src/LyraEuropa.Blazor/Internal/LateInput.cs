using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The text typed just before the page removed an editor or showed another value in it, which reaches .NET once that is
/// done. By then the page may show another record: the text is handed over only when it is proved to belong to the record
/// it was typed in, and dropped with one warning otherwise. Losing a quarter of a second of typing is accepted, writing it
/// elsewhere is not.
/// </summary>
/// <remarks>
/// While the editor is there, what arrives between the change of the value and the answer of the script that shows it was
/// typed over the former value (<see cref="Replacing"/>). Once it is removed, the proof is the bound member (<c>edited.Text</c>): it is still read from the same object, that object is a record and
/// not a component, it still holds the very string the editor knew, and no other editor took it over. The member of a
/// component proves nothing: a page keeps its own field while its record changes, with the same text at times (two empty
/// records), or before the text of the next one is loaded.
/// </remarks>
internal sealed class LateInput
{
    // The last editor bound to each member of a record. The values never reference the editor nor its page: a record that
    // outlives them would keep them in memory.
    private static readonly ConditionalWeakTable<object, ConcurrentDictionary<string, object>> Bound = [];

    private readonly object _editor = new();
    private MemberExpression? _field;
    private object? _owner;
    private object? _value;
    private string? _written;
    private bool _warned;
    // The changes of the value asked by the host, the last one given to the script and the last one it answered it shows.
    private int _asked;
    private int _given;
    private int _shown;

    /// <summary>Whether the page changed the value and the script did not answer yet that it shows it: a text that arrives was typed over the former one.</summary>
    internal bool Replacing => _asked != _shown;

    /// <summary>
    /// Whether a change of the page is still to be given to the script. Not the same as <see cref="Replacing"/>: what the
    /// script reports as it shows a value renders the editor again before its answer, and that render gives nothing twice.
    /// </summary>
    internal bool ToShow => _asked != _given;

    /// <summary>
    /// Notes what <paramref name="field"/> is read from and holds; called each time the editor receives its parameters.
    /// Returns whether it is now read from another record: another object, with another text than the last one exchanged with
    /// the host. With that text, it is the same record: the answer to a save, a copy of an immutable record or a structure,
    /// which is another object each time it is read. What is being typed then goes on to it. Two records with the same text
    /// look just like that, and only a <c>@key</c> tells them apart.
    /// </summary>
    /// <param name="field">The expression of the bound value; null when the host gave none.</param>
    internal bool Follow(LambdaExpression? field)
    {
        _field = field is null ? null : WithoutConversion(field.Body) as MemberExpression;
        var (owner, value, _) = Read(_field);
        var another = _owner is not null && IsRecord(_owner) && !ReferenceEquals(owner, _owner)
            && !SameText(value as string, _value as string) && !(_written is not null && SameText(value as string, _written));
        if (another)
        {
            _written = null;
        }

        Belongs(owner, value);
        return another;
    }

    /// <summary>Whether two texts are the same one for an editor, which shows null as an empty text.</summary>
    internal static bool SameText(string? one, string? other) => string.Equals(one ?? string.Empty, other ?? string.Empty, StringComparison.Ordinal);

    /// <summary>Notes that the page changed the value of the editor on screen: <see cref="ShowAsync"/> comes next.</summary>
    internal void Replace()
    {
        _asked++;
        _warned = false;
    }

    /// <summary>Runs the call that has the script show the value; the text the script reports ahead of its answer is refused.</summary>
    internal async Task ShowAsync(Func<Task> show)
    {
        if (!ToShow)
        {
            Replace();
        }

        var asked = _given = _asked;
        try
        {
            await show();
        }
        finally
        {
            _shown = Math.Max(_shown, asked);
        }
    }

    /// <summary>
    /// Whether a text of the page is handed to the host: while the editor is there, unless it was typed over a value the
    /// page has changed since and, once it is <paramref name="removed"/>, only with the proof that it belongs to its record.
    /// A refusal is logged once per change or removal, without the text.
    /// </summary>
    /// <param name="removed">Whether the editor is disposed.</param>
    /// <param name="name">The name of the value of the editor, for the log when the bound member is not known.</param>
    /// <param name="logger">The logger of the editor.</param>
    internal bool Takes(bool removed, string name, ILogger logger)
    {
        if (Replacing)
        {
            Refuse(name, logger);
            return false;
        }

        if (!removed)
        {
            return true;
        }

        var (owner, value, failure) = Read(_field);
        if (Doubt(owner, value) is not { } doubt)
        {
            return true;
        }

        if (!_warned)
        {
            _warned = true;
            logger.LogWarning(failure, "The text typed just before the editor was removed was dropped, since it may belong to another record: {Field} {Doubt}.", _field?.Member.Name ?? name, doubt);
        }

        return false;
    }

    /// <summary>Logs, once per change, that a text typed over the former value was dropped.</summary>
    internal void Refuse(string name, ILogger logger)
    {
        if (!_warned)
        {
            _warned = true;
            logger.LogWarning("The text typed just before the page changed the value was dropped, since it may belong to another record: {Field}.", _field?.Member.Name ?? name);
        }
    }

    /// <summary>
    /// Gives <paramref name="text"/> to the host by <paramref name="raise"/>, whose task it returns. The text is noted first:
    /// the page may render the editor again before that call returns. A host that replaced an immutable record by a copy
    /// holding it is followed to that copy: a text that comes next belongs to it.
    /// </summary>
    internal Task GiveAsync(string text, Func<Task> raise)
    {
        _written = text;
        var change = raise();
        var (owner, value, _) = Read(_field);
        if (text.Length > 0 && ReferenceEquals(value, text))
        {
            Belongs(owner, value);
        }

        return change;
    }

    /// <summary>The same for a value the editor sets itself, whose handler it does not wait for.</summary>
    internal void Give(string text, Action set) => _ = GiveAsync(text, () =>
    {
        set();
        return Task.CompletedTask;
    });

    /// <summary>
    /// Hands <paramref name="text"/> to the host once the editor is removed, and waits for its handler: <paramref name="raise"/>
    /// sets the value and returns what the handler comes to. An exception of the host is logged (<see cref="GuardAsync"/>).
    /// </summary>
    internal Task HandOverAsync(ILogger logger, string text, Func<Task> raise) => GuardAsync(logger, () => GiveAsync(text, raise));

    /// <summary>
    /// Runs what gives a late text to the host. An exception is logged as an error and goes no further: thrown from a
    /// disposal, it would end the circuit and skip what is still to release.
    /// </summary>
    internal static async Task GuardAsync(ILogger logger, Func<Task> handOver)
    {
        try
        {
            await handOver();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The host failed to take the text typed just before the editor was removed.");
        }
    }

    private void Belongs(object? owner, object? value)
    {
        _owner = owner;
        _value = value;
        if (owner is not null && IsRecord(owner))
        {
            Bound.GetValue(owner, _ => new(StringComparer.Ordinal))[_field!.Member.Name] = _editor;
        }
    }

    // Why the text may belong to another record, or null once it is proved to belong to its own. The strings are compared by
    // reference: two records with the same text hold two strings, unless they share one (an empty text, a constant).
    private string? Doubt(object? owner, object? value)
    {
        if (_owner is null)
        {
            return "is not known to be read from a record";
        }

        if (!IsRecord(_owner))
        {
            return "belongs to a component, which may show another record by now";
        }

        if (!ReferenceEquals(owner, _owner))
        {
            return owner is null ? "is no longer read from any record" : "is now read from another record";
        }

        if (!ReferenceEquals(value, _value) && !ReferenceEquals(value, _written))
        {
            return "was changed since by something else";
        }

        return Bound.TryGetValue(owner, out var editors) && editors.TryGetValue(_field!.Member.Name, out var editor) && ReferenceEquals(editor, _editor)
            ? null
            : "is now bound to another editor";
    }

    // Not a component, nor the class the compiler writes for the captured variables of a lambda.
    private static bool IsRecord(object owner) => owner is not IComponent && !owner.GetType().Name.StartsWith('<');

    // The object the member is read from and what it holds; nulls, with the failure if any, when the way to it is broken (an
    // object on the way is null, an index left its list). The chain of members of an ordinary binding is walked rather than
    // compiled: this runs each time the editor receives its parameters.
    private static (object? Owner, object? Value, Exception? Failure) Read(MemberExpression? field)
    {
        try
        {
            return field?.Expression is { } source && Walk(source) is { } owner ? (owner, ValueOf(field.Member, owner), null) : default;
        }
        catch (Exception exception)
        {
            return (null, null, exception);
        }
    }

    private static object? Walk(Expression expression) => WithoutConversion(expression) switch
    {
        ConstantExpression constant => constant.Value,
        MemberExpression { Expression: null } shared => ValueOf(shared.Member, null),
        MemberExpression { Expression: { } source } member => Walk(source) is { } owner ? ValueOf(member.Member, owner) : null,
        var other => Expression.Lambda<Func<object?>>(Expression.Convert(other, typeof(object))).Compile(preferInterpretation: true)()
    };

    private static object? ValueOf(MemberInfo member, object? owner) =>
        member is FieldInfo field ? field.GetValue(owner) : ((PropertyInfo)member).GetValue(owner);

    private static Expression WithoutConversion(Expression expression) =>
        expression is UnaryExpression { NodeType: ExpressionType.Convert, Method: null } conversion ? WithoutConversion(conversion.Operand) : expression;
}
