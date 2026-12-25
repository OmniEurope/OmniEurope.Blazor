namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Names written in a row under a drawing (the category axis, the graduations of a range navigator): each
/// centred on its place, or anchored to the edge it would cross, and none over another.
/// </summary>
internal static class ChartLabelRow
{
    /// <summary>
    /// The names of <paramref name="labels"/> (in the order of their places) that fit between
    /// <paramref name="left"/> and <paramref name="right"/> with <paramref name="gap"/> between two, their width
    /// estimated for a text <paramref name="textSize"/> high. The first and the last are always kept, the last
    /// alone when they would meet; one between them that would meet a neighbour is left out.
    /// </summary>
    internal static IReadOnlyList<(double X, double TextX, string? Anchor, string Text)> Fit(
        IReadOnlyList<(double X, string Text)> labels, double left, double right, double textSize, double gap)
    {
        if (labels.Count == 0)
        {
            return [];
        }

        var candidates = labels.Select(label => Place(label.X, label.Text, left, right, textSize)).ToArray();
        var last = candidates[^1];
        var kept = new List<(double, double, string?, string)>(candidates.Length);
        var previousRight = double.NegativeInfinity;
        for (var index = 0; index < candidates.Length - 1; index++)
        {
            var candidate = candidates[index];
            if (candidate.Left >= previousRight + gap && candidate.Right + gap <= last.Left)
            {
                kept.Add(candidate.Label);
                previousRight = candidate.Right;
            }
        }

        kept.Add(last.Label);
        return kept;
    }

    /// <summary>
    /// <paramref name="text"/> when it fits in <paramref name="room"/> units at <paramref name="textSize"/>, else cut
    /// with an ellipsis; the caller keeps the whole text in a hover text.
    /// </summary>
    internal static string Cut(string text, double room, double textSize)
    {
        if (ChartTextWidth.Fits(text, room, textSize))
        {
            return text;
        }

        var cut = "…";
        for (var length = 1; length < text.Length; length++)
        {
            // Never between the two halves of one character.
            if (char.IsHighSurrogate(text[length - 1]))
            {
                continue;
            }

            var longer = string.Concat(text.AsSpan(0, length), "…");
            if (!ChartTextWidth.Fits(longer, room, textSize))
            {
                break;
            }

            cut = longer;
        }

        return cut;
    }

    /// <summary>
    /// <paramref name="text"/> in lines that fit in <paramref name="room"/> units at <paramref name="textSize"/>, broken
    /// at its spaces only; null when that takes more than <paramref name="most"/> lines or a word is longer than one.
    /// </summary>
    internal static IReadOnlyList<string>? Wrap(string text, double room, double textSize, int most)
    {
        if (ChartTextWidth.Fits(text, room, textSize))
        {
            return [text];
        }

        var lines = new List<string>(most);
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (lines.Count > 0 && ChartTextWidth.Fits($"{lines[^1]} {word}", room, textSize))
            {
                lines[^1] = $"{lines[^1]} {word}";
            }
            else if (!ChartTextWidth.Fits(word, room, textSize) || lines.Count == most)
            {
                return null;
            }
            else
            {
                lines.Add(word);
            }
        }

        return lines.Count > 0 ? lines : [string.Empty];
    }

    // One name at x, centred on it or anchored to the edge it would cross, and its estimated extent.
    private static ((double X, double TextX, string? Anchor, string Text) Label, double Left, double Right) Place(
        double x, string text, double left, double right, double textSize)
    {
        var length = ChartTextWidth.Of(text, textSize);
        var half = length / 2;
        var (textX, anchor, start) = x - half < left
            ? (left, (string?)null, left)
            : x + half > right ? (right, "end", right - length) : (x, "middle", x - half);
        return ((x, textX, anchor, text), start, start + length);
    }
}
