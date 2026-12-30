using System.Reflection;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The text typed just before an editor was removed, which reaches the bound value once the editor is gone. By then the
/// host may have moved on: the field it bound (<c>current.Text</c>) can name another record, or none, and its callback
/// can throw. This keeps the record the field named at the last parameters, and hands the text over without letting a
/// failure of the host end its page.
/// </summary>
internal sealed class LateInput
{
    private Expression? _source;
    private object? _model;

    /// <summary>Notes the object <paramref name="field"/> is read from now; called each time the editor receives its parameters.</summary>
    internal void Follow(LambdaExpression? field)
    {
        _source = field is null ? null : (WithoutConversion(field.Body) as MemberExpression)?.Expression;
        _model = Read(_source, out _);
    }

    /// <summary>
    /// Writes a text in the bound value: at once while the editor is there, and, once it is <paramref name="removed"/>,
    /// only if the field still names the record the text was typed in.
    /// </summary>
    /// <param name="removed">Whether the editor is disposed.</param>
    /// <param name="field">The value expression of the editor.</param>
    /// <param name="fieldName">The name of the bound member, for the log.</param>
    /// <param name="logger">The logger of the editor.</param>
    /// <param name="write">Sets the value.</param>
    internal void Write(bool removed, LambdaExpression? field, string fieldName, ILogger logger, Action write)
    {
        if (!removed)
        {
            write();
        }
        else if (StillReachesItsModel(logger, fieldName))
        {
            write();
            // A host that replaces an immutable record in its callback: a text that follows belongs to the new one.
            Follow(field);
        }
    }

    /// <summary>
    /// Whether the field is still read from the object it was at the last <see cref="Follow"/>. Otherwise a warning says
    /// that the text was dropped, without the text. A field that is no member of an object cannot be checked: true.
    /// </summary>
    private bool StillReachesItsModel(ILogger logger, string fieldName)
    {
        if (_source is null)
        {
            return true;
        }

        var model = Read(_source, out var failure);
        if (model is not null && ReferenceEquals(model, _model))
        {
            return true;
        }

        logger.LogWarning(
            failure,
            "The text typed just before the editor was removed was dropped: {Field} is no longer read from the object it was bound to ({State}).",
            fieldName,
            model is null ? "there is none any more" : "another one took its place");
        return false;
    }

    /// <summary>
    /// Hands the text to the host during the disposal of the editor. An exception of the host is logged as an error and
    /// goes no further: thrown from a disposal, it would end the circuit and skip what is still to release.
    /// </summary>
    internal static async Task HandOverAsync(ILogger logger, Func<Task> handOver)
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

    // What the expression reads now; null, with the failure if any, when the way to it is broken (an object on the way is
    // null, an index left its list). The chain of members of an ordinary binding is walked rather than compiled: this runs
    // each time the editor receives its parameters.
    private static object? Read(Expression? expression, out Exception? failure)
    {
        failure = null;
        try
        {
            return expression is null ? null : Walk(expression);
        }
        catch (Exception exception)
        {
            failure = exception;
            return null;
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
