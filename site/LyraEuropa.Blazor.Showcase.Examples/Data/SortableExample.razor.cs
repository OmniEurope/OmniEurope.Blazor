using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>Nine pictures put in order by mouse, finger, pen or keyboard, several at once, or dropped on an album or the archive.</summary>
public partial class SortableExample
{
    private static readonly Picture[] All =
    [
        new(1, "Sunrise", LyraIconName.CloudSun),
        new(2, "Lake", LyraIconName.Drop),
        new(3, "Forest", LyraIconName.Leaf),
        new(4, "Snow", LyraIconName.Snowflake),
        new(5, "Storm", LyraIconName.CloudLightning),
        new(6, "Night", LyraIconName.MoonStars),
        new(7, "Rain", LyraIconName.CloudRain),
        new(8, "Wind", LyraIconName.Wind),
        new(9, "Fog", LyraIconName.CloudFog)
    ];

    /// <summary>Tiles in a grid (the default here), or one under the other.</summary>
    [Parameter]
    public bool Grid { get; set; } = true;

    private LyraSortableLayout Layout => Grid ? LyraSortableLayout.Grid : LyraSortableLayout.List;

    private IReadOnlyList<Picture> Pictures { get; set; } = All;

    private IReadOnlyList<Picture> Selected { get; set; } = [];

    private List<Picture> Album { get; } = [];

    private List<Picture> Archive { get; } = [];

    private static object KeyOf(Picture picture) => picture.Id;

    private static string LabelOf(Picture picture) => picture.Name;

    private void Move(LyraSortableMove<Picture> move) => Pictures = move.ApplyTo(Pictures);

    private void Drop(LyraSortableDrop<Picture> drop)
    {
        (drop.Zone == "album" ? Album : Archive).AddRange(drop.Items);
        Pictures = [.. Pictures.Except(drop.Items)];
        Selected = [];
    }

    private void Reset()
    {
        Pictures = All;
        Selected = [];
        Album.Clear();
        Archive.Clear();
    }

    /// <summary>A picture of the example: its identity, its name and the icon that stands for it.</summary>
    private sealed record Picture(int Id, string Name, LyraIconName Icon);
}
