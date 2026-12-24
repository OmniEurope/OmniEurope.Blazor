using System.Reflection;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What a delegate runs and what it runs on, noted when it is received, to tell whether another delegate would do
/// the same thing. A lambda that captures a local is a new object at each render of its host, so the delegates
/// themselves always differ: what counts is the method and the captured variables. Two objects are the same only
/// when they are one object, whatever their <c>Equals</c> says: a node rebuilt under the same id is another node.
/// Texts, numbers and structures are compared by content.
/// </summary>
/// <remarks>
/// In doubt the answer is "different". A closure whose fields the runtime does not describe (metadata removed by an
/// ahead-of-time compiler) stands for itself, and so differs from the closure of the next render. The trimmer
/// is no such case: it keeps every field the code uses, and a lambda uses the variables it captures.
/// </remarks>
internal sealed class DelegateCaptures
{
    // Lambdas that wrap one another can chain without end; beyond this depth nothing is compared any more.
    private const int MaximumDepth = 16;

    private readonly List<object?> _parts = [];

    internal DelegateCaptures(Delegate source) => Add(source, 0, new(ReferenceEqualityComparer.Instance));

    /// <summary>Whether both delegates run the same code on the same captured variables.</summary>
    internal bool Matches(DelegateCaptures other) =>
        _parts.Count == other._parts.Count && _parts.Zip(other._parts).All(pair => IsSame(pair.First, pair.Second));

    private static bool IsSame(object? first, object? second) =>
        ReferenceEquals(first, second)
        || (first is string or MemberInfo or Delegate || first?.GetType().IsPrimitive == true) && first.Equals(second);

    private void Add(object? value, int depth, Dictionary<object, int> visited)
    {
        if (value is Delegate { HasSingleTarget: true } single)
        {
            _parts.Add(single.Method);
            Add(single.Target, depth, visited);
            return;
        }

        var fields = value is null ? [] : ComparedFields(value.GetType());
        if (fields.Length == 0)
        {
            _parts.Add(value);
        }
        else if (visited.TryGetValue(value!, out var order))
        {
            // A closure met again (one that captures itself): its place says which one.
            _parts.Add(order);
        }
        else if (depth == MaximumDepth)
        {
            _parts.Add(new object());
        }
        else
        {
            visited.Add(value!, visited.Count);
            _parts.Add(value!.GetType());
            foreach (var field in fields)
            {
                Add(field.GetValue(value), depth + 1, visited);
            }
        }
    }

    /// <summary>
    /// The fields to compare one by one: those of a structure and of a class the C# compiler writes for captured
    /// variables or an anonymous type, whose name starts with <c>&lt;&gt;</c>. None for any other object.
    /// </summary>
    private static FieldInfo[] ComparedFields(Type type) =>
        (type.IsValueType && !type.IsPrimitive) || type.Name.StartsWith("<>", StringComparison.Ordinal)
            ? type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            : [];
}
