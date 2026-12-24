using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>Two delegates do the same thing when they run one method over the same captured objects.</summary>
public sealed class DelegateCapturesTests
{
    private static bool Same(Delegate first, Delegate second) => new DelegateCaptures(first).Matches(new DelegateCaptures(second));

    private static Func<object?> Over<T>(T captured) => () => captured;

    [Fact]
    public void TextsNumbersAndStructures_AreComparedByContent()
    {
        var node = new object();
        var day = new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc);

        Assert.True(Same(Over(new string('a', 3)), Over("aaa")));
        Assert.True(Same(Over(4), Over(4)));
        Assert.True(Same(Over<int?>(null), Over<int?>(null)));
        Assert.True(Same(Over(DayOfWeek.Friday), Over(DayOfWeek.Friday)));
        Assert.True(Same(Over(day), Over(day)));
        Assert.True(Same(Over(KeyValuePair.Create("a", node)), Over(KeyValuePair.Create("a", node))));
        Assert.True(Same(Over(new { Node = node, Depth = 1 }), Over(new { Node = node, Depth = 1 })));

        Assert.False(Same(Over("a"), Over("b")));
        Assert.False(Same(Over(4), Over(5)));
        Assert.False(Same(Over<int?>(null), Over<int?>(0)));
        Assert.False(Same(Over(day), Over(day.AddTicks(1))));
        Assert.False(Same(Over(KeyValuePair.Create("a", node)), Over(KeyValuePair.Create("a", new object()))));
        Assert.False(Same(Over(new { Node = node, Depth = 1 }), Over(new { Node = node, Depth = 2 })));
        Assert.False(Same(Over<object>(1), Over<object>("1")));
    }

    [Fact]
    public void ObjectsEqualByTheirOwnRule_AreOtherObjects()
    {
        var path = new Uri("https://example.test/a");

        Assert.True(Same(Over(path), Over(path)));
        Assert.False(Same(Over(path), Over(new Uri("https://example.test/a"))));
        Assert.False(Same(Over((path, 1)), Over((new Uri("https://example.test/a"), 1))));
    }

    [Fact]
    public void NestedClosuresAndCapturedDelegates_AreFollowed()
    {
        object node = new(), other = new();

        Assert.True(Same(Nested(node, 1), Nested(node, 1)));
        Assert.False(Same(Nested(node, 1), Nested(other, 1)));
        Assert.False(Same(Nested(node, 1), Nested(node, 2)));
        Assert.True(Same(Over(Over(node)), Over(Over(node))));
        Assert.False(Same(Over(Over(node)), Over(Over(other))));
        Assert.False(Same(Over<Func<int>>(static () => 1), Over<Func<int>>(static () => 1)), "two lambdas are two methods");
        Assert.True(Same(Over(Constant()), Over(Constant())));

        // The inner lambda reads variables of two blocks: its closure points to the one of the outer block.
        static Func<object?> Nested(object outer, int count)
        {
            Func<object?>? last = null;
            for (var index = 0; index < 1; index++)
            {
                var inner = count + index;
                last = () => inner > 0 ? outer : null;
            }

            return last!;
        }

        static Func<int> Constant() => static () => 1;
    }

    [Fact]
    public void AVariableTheDelegateChangesLater_IsComparedAsItWasReceived()
    {
        var first = Counter();
        var received = new DelegateCaptures(first);
        first();

        Assert.True(new DelegateCaptures(Counter()).Matches(received));

        static Func<int> Counter()
        {
            var calls = 0;
            return () => ++calls;
        }
    }

    [Fact]
    public void ALambdaThatCapturesItself_EndsAndIsRecognised()
    {
        object node = new();

        Assert.True(Same(Recursive(node), Recursive(node)));
        Assert.False(Same(Recursive(node), Recursive(new object())));

        static Func<int, object?> Recursive(object captured)
        {
            Func<int, object?>? self = null;
            self = depth => depth == 0 ? captured : self!(depth - 1);
            return self;
        }
    }

    [Fact]
    public void AChainTooLongToFollow_AndSeveralTargets_CountAsDifferent()
    {
        object node = new();

        Assert.True(Same(Chain(5), Chain(5)));
        Assert.False(Same(Chain(100_000), Chain(100_000)));

        Func<object?> twice = Over(node);
        twice += Over(node);
        Func<object?> again = Over(node);
        again += Over(node);
        Assert.False(Same(twice, again));
        Assert.True(Same(twice, twice));

        Func<object?> Chain(int length)
        {
            var link = Over(node);
            for (var index = 0; index < length; index++)
            {
                var previous = link;
                link = () => previous();
            }

            return link;
        }
    }
}
