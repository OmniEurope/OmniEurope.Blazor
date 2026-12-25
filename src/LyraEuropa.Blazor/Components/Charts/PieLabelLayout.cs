namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The outside labels of a pie: the disc shrinks to leave room for the longest label on each side, every
/// label sits on its side of the disc, joined to the middle of its slice by a leader line, and the labels
/// of one side are stacked so that none overlaps the next. All in chart units (the drawing is 100 high,
/// centred on 50, 50).
/// </summary>
internal static class PieLabelLayout
{
    /// <summary>The radius of a pie drawn without outside labels.</summary>
    internal const double FullRadius = 42;

    // Smallest disc kept beside long labels; a label that still does not fit is shortened.
    private const double MinimumRadius = 16;
    // Smallest disc of a measured drawing: under it, the labels are read better in a list under a full disc.
    private const double SmallestFittedRadius = 20;
    // Labels are broken into more lines only for a disc smaller than the first of these, and never to make it larger
    // than the second: past it, room is better spent on whole lines.
    private const double GoodRadius = 28;
    private const double LargestWrappedRadius = 32;
    private const int MostLines = 3;
    private const double Elbow = 4;
    private const double Run = 4;
    private const double TextGap = 1;

    // The heights the middle of the first and last lines may take, for a text `size` high: the line whole in the drawing.
    private static double Top(double size) => Math.Max(3, size * 0.7);
    private static double Bottom(double size) => Math.Min(99, 100 - (size * 0.7));

    // From the middle of the first line of a label to the middle of its last one.
    private static double Block(int lines, double size) => (lines - 1) * size * 1.15;

    // From the middle of the last line of a label to the middle of the first line of the next: wider around a label
    // of several lines, so that its lines are seen to belong together.
    private static double Pitch(int lines, int next, double size) => size * (lines > 1 || next > 1 ? 1.6 : 1.25);

    /// <summary>One label: its leader line, where each of its lines starts, its anchor and its whole text.</summary>
    internal sealed class Label(string points, double x, string? anchor, IReadOnlyList<Line> lines, string fullText)
    {
        public string Points { get; } = points;
        public double X { get; } = x;
        public string? Anchor { get; } = anchor;
        public IReadOnlyList<Line> Lines { get; } = lines;
        public string FullText { get; } = fullText;

        /// <summary>Whether the label was shortened: its whole text is then only in its hover text.</summary>
        public bool IsCut => Lines.Count == 1 && Lines[0].Text != FullText;
    }

    /// <summary>One line of a label and the height of its middle.</summary>
    internal readonly record struct Line(double Y, string Text);

    /// <summary>A disc and the labels written whole beside it.</summary>
    internal sealed record Layout(double Radius, IReadOnlyList<Label> Labels);

    /// <summary>The radius that leaves room on each side for the longest of <paramref name="texts"/>.</summary>
    /// <param name="texts">The labels.</param>
    /// <param name="halfWidth">Half the width of the drawing, 50 plus the spread of a wide chart.</param>
    /// <param name="size">The size of the text.</param>
    internal static double Radius(IReadOnlyList<string> texts, double halfWidth, double size = LyraChartContext.FontSize)
    {
        var longest = texts.Count == 0 ? 0 : texts.Max(text => ChartTextWidth.Of(text, size));
        return Math.Clamp(Room(halfWidth, longest), MinimumRadius, FullRadius);
    }

    /// <summary>
    /// The largest disc with every label written whole beside it, a label broken at its spaces into the fewest lines
    /// that leave a disc of a good size; null when even the smallest disc leaves too little room.
    /// </summary>
    internal static Layout? Fit(IReadOnlyList<string> texts, IReadOnlyList<double> middles, double halfWidth, double size)
    {
        (double Radius, IReadOnlyList<string>[] Lines)? best = null;
        for (var most = 1; most <= MostLines && !(best?.Radius >= GoodRadius); most++)
        {
            if (LargestDisc(texts, middles, halfWidth, size, most) is { } found && !(found.Radius <= best?.Radius))
            {
                best = found;
            }
        }

        return best is { } layout
            ? new Layout(layout.Radius, Place(texts, layout.Lines, middles, layout.Radius, size))
            : null;
    }

    private static (double Radius, IReadOnlyList<string>[] Lines)? LargestDisc(IReadOnlyList<string> texts, IReadOnlyList<double> middles, double halfWidth, double size, int most)
    {
        for (var radius = most == 1 ? FullRadius : LargestWrappedRadius; radius >= SmallestFittedRadius; radius--)
        {
            var wrapped = texts.Select(text => ChartLabelRow.Wrap(text, Room(halfWidth, radius), size, most)).OfType<IReadOnlyList<string>>().ToArray();
            if (wrapped.Length == texts.Count && SideFits(wrapped, middles, right: true, size) && SideFits(wrapped, middles, right: false, size))
            {
                return (radius, wrapped);
            }
        }

        return null;
    }

    private static bool SideFits(IReadOnlyList<string>[] lines, IReadOnlyList<double> middles, bool right, double size)
    {
        var counts = Enumerable.Range(0, lines.Length).Where(index => RightSide(middles[index]) == right).Select(index => lines[index].Count).ToArray();
        return counts.Length == 0 || Offsets(counts, size)[^1] + Block(counts[^1], size) <= Bottom(size) - Top(size);
    }

    // What the leader lines leave of half a drawing beside something `taken` wide: the room of the text beside a disc,
    // or the radius of the disc beside a text.
    private static double Room(double halfWidth, double taken) => halfWidth - Elbow - Run - TextGap - taken - 1;

    private static bool RightSide(double middle) => Math.Sin(Radians(middle)) >= 0;

    /// <summary>
    /// Lays out one label per slice, its middle angle in <paramref name="middles"/> (degrees, clockwise from the top),
    /// on one line, shortened when it is too long.
    /// </summary>
    internal static IReadOnlyList<Label> Place(IReadOnlyList<string> texts, IReadOnlyList<double> middles, double radius, double halfWidth, double size = LyraChartContext.FontSize)
    {
        var room = Math.Max(LyraChartContext.CharacterWidthAt(size), Room(halfWidth, radius));
        return Place(texts, [.. texts.Select(text => (IReadOnlyList<string>)[ChartLabelRow.Cut(text, room, size)])], middles, radius, size);
    }

    private static Label[] Place(IReadOnlyList<string> texts, IReadOnlyList<string>[] lines, IReadOnlyList<double> middles, double radius, double size)
    {
        var labels = new Label[texts.Count];
        foreach (var right in new[] { true, false })
        {
            // The slices of one side, from top to bottom, each wanting the height of its middle.
            var side = Enumerable.Range(0, texts.Count)
                .Where(index => RightSide(middles[index]) == right)
                .Select(index => (Index: index, Wanted: 50 - ((radius + Elbow) * Math.Cos(Radians(middles[index])))))
                .OrderBy(item => item.Wanted)
                .ToList();
            var counts = side.Select(item => lines[item.Index].Count).ToArray();
            var heights = Stack([.. side.Select(item => item.Wanted)], size, counts);
            // Leader lines of one side never cross as long as they are all of one kind.
            var level = side.Zip(heights).All(item => Math.Abs(item.First.Wanted - item.Second) < 0.01);
            for (var position = 0; position < side.Count; position++)
            {
                var index = side[position].Index;
                var (y, first) = (heights[position], heights[position] - (Block(counts[position], size) / 2));
                var step = Block(2, size);
                labels[index] = new Label(
                    string.Join(' ', Leader(middles[index], radius, y, level).Select(point => $"{LyraChartGeometry.Number(point.X)},{LyraChartGeometry.Number(point.Y)}")),
                    right ? 50 + radius + Elbow + Run + TextGap : 50 - radius - Elbow - Run - TextGap,
                    right ? null : "end",
                    [.. lines[index].Select((text, line) => new Line(first + (line * step), text))],
                    texts[index]);
            }
        }

        return labels;
    }

    /// <summary>
    /// The heights of the middles of the labels of one side, each as near as it can be to the one it wants: labels that
    /// would cover each other spread around the middle of the heights they want, inside the drawing.
    /// </summary>
    /// <param name="wanted">The heights wanted, from top to bottom.</param>
    /// <param name="size">The size of the text.</param>
    /// <param name="lines">The number of lines of each label; one each when null.</param>
    internal static double[] Stack(double[] wanted, double size = LyraChartContext.FontSize, IReadOnlyList<int>? lines = null)
    {
        if (wanted.Length == 0)
        {
            return [];
        }

        var counts = lines ?? [.. Enumerable.Repeat(1, wanted.Length)];
        var offsets = Offsets(counts, size);
        // Less its offset in the stack, a label only has to stand no higher than the one before: labels out of order
        // are given their mean, group by group.
        var groups = new Stack<(double Sum, int Count)>();
        for (var index = 0; index < wanted.Length; index++)
        {
            var group = (Sum: wanted[index] - (Block(counts[index], size) / 2) - offsets[index], Count: 1);
            while (groups.TryPeek(out var above) && above.Sum / above.Count > group.Sum / group.Count)
            {
                groups.Pop();
                group = (above.Sum + group.Sum, above.Count + group.Count);
            }

            groups.Push(group);
        }

        var lowest = Bottom(size) - offsets[^1] - Block(counts[^1], size);
        var starts = groups.Reverse().SelectMany(group => Enumerable.Repeat(Math.Max(Top(size), Math.Min(group.Sum / group.Count, lowest)), group.Count));
        return [.. starts.Select((start, index) => start + offsets[index] + (Block(counts[index], size) / 2))];
    }

    // How far the first line of each label stands under the first line of the first one, the labels packed.
    private static double[] Offsets(IReadOnlyList<int> lines, double size)
    {
        var offsets = new double[lines.Count];
        for (var index = 1; index < offsets.Length; index++)
        {
            offsets[index] = offsets[index - 1] + Block(lines[index - 1], size) + Pitch(lines[index - 1], lines[index], size);
        }

        return offsets;
    }

    // From the rim of a slice to its label at height y. Level, the line leaves the disc straight out, then runs to the
    // text. Moved from the height it wants, a label is reached by the shortest way around the disc, never across it.
    private static IEnumerable<(double X, double Y)> Leader(double middle, double radius, double y, bool level)
    {
        var side = RightSide(middle) ? 1 : -1;
        var angle = Math.Acos(Math.Clamp(Math.Cos(Radians(middle)), -1, 1));
        (double X, double Y) At(double distance, double turn) => (50 + (side * distance * Math.Sin(turn)), 50 - (distance * Math.Cos(turn)));

        yield return At(radius, angle);
        if (level)
        {
            yield return (At(radius + Elbow, angle).X, y);
        }
        else
        {
            var around = radius + 1;
            var bend = (X: 50 + (side * (radius + Elbow)), Y: y);
            var towards = Math.Atan2(radius + Elbow, 50 - y);
            yield return At(around, angle);
            // Until the bend is in sight along the circle the lines turn on (short of it by what a step of 4 degrees cuts):
            // lines that all go the shortest way never cross.
            while (Distance(At(around, angle), bend) < around - 0.03)
            {
                angle += Math.Clamp(towards - angle, -Radians(4), Radians(4));
                yield return At(around, angle);
            }

            yield return bend;
        }

        yield return (50 + (side * (radius + Elbow + Run)), y);
    }

    // How near the segment between two points passes to the centre of the disc.
    private static double Distance((double X, double Y) from, (double X, double Y) to)
    {
        var (x, y) = (from.X - 50, from.Y - 50);
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var along = Math.Clamp(-((x * dx) + (y * dy)) / ((dx * dx) + (dy * dy)), 0, 1);
        return Math.Sqrt(Math.Pow(x + (along * dx), 2) + Math.Pow(y + (along * dy), 2));
    }

    private static double Radians(double degrees) => degrees * Math.PI / 180;
}
