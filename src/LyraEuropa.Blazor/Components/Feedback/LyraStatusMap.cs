using System.Collections;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The one table an application keeps for a status type: which badge colour, label, icon and
/// explanation each value gets. Built once and shared by every <see cref="LyraStatusBadge{TValue}"/>
/// of that type, so the same value never reads healthy on one page and alarming on another.
/// </summary>
/// <typeparam name="TValue">The status type, usually an enumeration of the host.</typeparam>
/// <remarks>
/// A collection initializer fills it:
/// <code>
/// new LyraStatusMap&lt;RunState&gt;
/// {
///     { RunState.Succeeded, LyraTone.Success, "Succeeded", LyraIconName.CheckCircle },
///     { RunState.Failed, LyraTone.Danger, "Failed", LyraIconName.Error }
/// };
/// </code>
/// A value absent from the map is drawn with <see cref="Fallback"/>, or as a neutral badge carrying
/// the value's own text; a null value is drawn with <see cref="Empty"/>, or as a neutral dash.
/// </remarks>
public sealed class LyraStatusMap<TValue> : IEnumerable<KeyValuePair<TValue, LyraStatus>>
{
    private readonly List<KeyValuePair<TValue, LyraStatus>> _entries = [];
    private readonly IEqualityComparer<TValue> _comparer;

    /// <summary>Creates an empty map comparing values with <paramref name="comparer"/>, or the default comparer.</summary>
    public LyraStatusMap(IEqualityComparer<TValue>? comparer = null)
    {
        _comparer = comparer ?? EqualityComparer<TValue>.Default;
    }

    /// <summary>
    /// Resolves <see cref="LyraStatus.Text"/> and <see cref="LyraStatus.Description"/> as resource keys
    /// of the host when set; null uses them as written.
    /// </summary>
    public IStringLocalizer? Localizer { get; init; }

    /// <summary>How a value absent from the map is drawn. Null draws it neutral, with the value's own text.</summary>
    public LyraStatus? Fallback { get; init; }

    /// <summary>How a null value is drawn. Null draws a neutral dash.</summary>
    public LyraStatus? Empty { get; init; }

    /// <summary>The number of mapped values.</summary>
    public int Count => _entries.Count;

    /// <summary>Maps <paramref name="value"/> to <paramref name="status"/>, replacing an earlier mapping of the same value.</summary>
    public LyraStatusMap<TValue> Add(TValue value, LyraStatus status)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(status);
        var index = _entries.FindIndex(entry => _comparer.Equals(entry.Key, value));
        if (index >= 0)
        {
            _entries[index] = new KeyValuePair<TValue, LyraStatus>(value, status);
        }
        else
        {
            _entries.Add(new KeyValuePair<TValue, LyraStatus>(value, status));
        }

        return this;
    }

    /// <summary>Maps <paramref name="value"/> to a badge of <paramref name="tone"/> labelled <paramref name="text"/>.</summary>
    public LyraStatusMap<TValue> Add(TValue value, LyraTone tone, string text, LyraIconName? icon = null) =>
        Add(value, new LyraStatus(tone, text) { Icon = icon });

    /// <summary>The status mapped to <paramref name="value"/>, without falling back.</summary>
    public bool TryGet(TValue value, out LyraStatus status)
    {
        if (value is not null)
        {
            foreach (var entry in _entries)
            {
                if (_comparer.Equals(entry.Key, value))
                {
                    status = entry.Value;
                    return true;
                }
            }
        }

        status = null!;
        return false;
    }

    /// <summary>
    /// The status drawn for <paramref name="value"/>: its mapping, else <see cref="Fallback"/>, else a
    /// neutral badge with the value's text; <see cref="Empty"/> or a neutral dash for null.
    /// </summary>
    public LyraStatus Resolve(TValue? value)
    {
        if (value is null)
        {
            return Empty ?? new LyraStatus(LyraTone.Neutral, "-");
        }

        if (TryGet(value, out var status))
        {
            return status;
        }

        return Fallback ?? new LyraStatus(LyraTone.Neutral, value.ToString() ?? string.Empty);
    }

    /// <summary>A text of a status as it is shown: through <see cref="Localizer"/> when the map has one.</summary>
    public string Localize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return Localizer is null ? text : Localizer[text].Value;
    }

    /// <inheritdoc />
    public IEnumerator<KeyValuePair<TValue, LyraStatus>> GetEnumerator() => _entries.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
