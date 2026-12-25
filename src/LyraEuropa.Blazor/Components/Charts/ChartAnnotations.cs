namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What stands around the plot of a chart besides its axes and legend: the axis titles, and the slice labels a pie
/// cannot write beside its disc, which the chart lists under the drawing.
/// </summary>
internal sealed class ChartAnnotations
{
    private readonly Dictionary<object, bool> _axisTitles = [];
    private readonly Dictionary<object, (IReadOnlyList<string> Texts, bool NamesOnly)> _sliceLabels = [];

    /// <summary>Whether a title stands on the left of the plot (<paramref name="vertical"/>) or under it.</summary>
    internal bool HasAxisTitle(bool vertical) => _axisTitles.ContainsValue(vertical);

    /// <summary>Records an axis title; false when it was known as it is.</summary>
    internal bool SetAxisTitle(object owner, bool vertical)
    {
        if (_axisTitles.TryGetValue(owner, out var current) && current == vertical)
        {
            return false;
        }

        _axisTitles[owner] = vertical;
        return true;
    }

    /// <summary>Forgets an axis title; false when it was not there.</summary>
    internal bool RemoveAxisTitle(object owner) => _axisTitles.Remove(owner);

    /// <summary>
    /// Records the labels of <paramref name="pie"/> to list under the drawing (<paramref name="texts"/>, one per
    /// slice), or forgets them when null; false when nothing changed.
    /// </summary>
    internal bool SetSliceLabels(object pie, IReadOnlyList<string>? texts, bool namesOnly)
    {
        if (texts is null)
        {
            return _sliceLabels.Remove(pie);
        }

        if (_sliceLabels.TryGetValue(pie, out var current) && current.NamesOnly == namesOnly && current.Texts.SequenceEqual(texts))
        {
            return false;
        }

        _sliceLabels[pie] = (texts, namesOnly);
        return true;
    }

    /// <summary>The slice labels listed under the drawing; names alone are left to a legend, when the chart has one.</summary>
    internal IEnumerable<IReadOnlyList<string>> SliceLabelLists(bool hasLegend) =>
        _sliceLabels.Values.Where(item => !item.NamesOnly || !hasLegend).Select(item => item.Texts);
}
